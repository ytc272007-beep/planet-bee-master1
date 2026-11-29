using System;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Collections;
using Unity.Transforms;
using Unity.Burst;
using PlanetBee.ECS.Combat;

namespace PlanetBee.ECS.Combat
{
    [BurstCompile]
    public partial struct CombatResolutionSystem : ISystem
    {
        private EntityQuery _combatUnitQuery;
        private EntityQuery _combatSquadQuery;

        public void OnCreate(ref SystemState state)
        {
            _combatUnitQuery = SystemAPI.QueryBuilder().WithAll<CombatUnit, CombatTag>().Build();
            _combatSquadQuery = SystemAPI.QueryBuilder().WithAll<CombatSquad, CombatTag>().Build();
            state.RequireForUpdate(_combatUnitQuery);
        }

        public void OnUpdate(ref SystemState state)
        {
            var units = _combatUnitQuery.ToEntityArray(Allocator.TempJob);
            var squads = _combatSquadQuery.ToComponentDataArray<CombatSquad>(Allocator.TempJob);
            var squadEntities = _combatSquadQuery.ToEntityArray(Allocator.TempJob);

            if (units.Length == 0 || squads.Length == 0)
            {
                units.Dispose();
                squads.Dispose();
                squadEntities.Dispose();
                return;
            }

            // Process squad vs squad combat
            for (int i = 0; i < squads.Length; i++)
            {
                var squad = squads[i];
                var squadEntity = squadEntities[i];

                if (!squad.IsAttacking || squad.TargetEntity == Entity.Null)
                    continue;

                // Find target squad
                int targetIndex = -1;
                for (int j = 0; j < squads.Length; j++)
                {
                    if (squadEntities[j] == squad.TargetEntity)
                    {
                        targetIndex = j;
                        break;
                    }
                }

                if (targetIndex == -1)
                    continue;

                var targetSquad = squads[targetIndex];
                var result = ResolveSquadCombat(squad, targetSquad);

                // Apply results
                ApplyCombatResult(ref state, squadEntity, targetIndex, result, squads, squadEntities);

                // Mark as resolved
                var resultComponent = new CombatResult
                {
                    Outcome = result.Outcome,
                    AttackerCasualties = result.AttackerCasualties,
                    DefenderCasualties = result.DefenderCasualties,
                    DamageDealt = result.DamageDealt,
                    DamageReceived = result.DamageReceived,
                    IsResolved = true
                };

                state.EntityManager.AddComponentData(squadEntity, resultComponent);
            }

            // Update ability timers
            UpdateAbilityTimers(ref state);

            units.Dispose();
            squads.Dispose();
            squadEntities.Dispose();
        }

        private CombatResult ResolveSquadCombat(CombatSquad attacker, CombatSquad defender)
        {
            float attackerEffectiveness = CombatArchetypes.GetTypeEffectiveness(attacker.UnitType, defender.UnitType);
            float defenderEffectiveness = CombatArchetypes.GetTypeEffectiveness(defender.UnitType, attacker.UnitType);

            // Get unit stats for calculation
            var attackerStats = GetUnitStats(attacker.UnitType);
            var defenderStats = GetUnitStats(defender.UnitType);

            // Calculate effective power
            float attackerPower = attacker.UnitCount * attackerStats.Damage * attackerEffectiveness * (1f - defenderStats.Armor * 0.05f);
            float defenderPower = defender.UnitCount * defenderStats.Damage * defenderEffectiveness * (1f - attackerStats.Armor * 0.05f);

            // Apply formation modifiers
            attackerPower *= GetFormationModifier(attacker.Formation, true);
            defenderPower *= GetFormationModifier(defender.Formation, false);

            // Apply ability modifiers
            attackerPower *= GetAbilityModifier(attacker.UnitType, true, attacker.UnitCount);
            defenderPower *= GetAbilityModifier(defender.UnitType, false, defender.UnitCount);

            // Calculate casualties
            int attackerCasualties = math.max(0, (int)(defenderPower / math.max(1f, attackerStats.MaxHp)));
            int defenderCasualties = math.max(0, (int)(attackerPower / math.max(1f, defenderStats.MaxHp)));

            // Cap casualties at unit counts
            attackerCasualties = math.min(attackerCasualties, attacker.UnitCount);
            defenderCasualties = math.min(defenderCasualties, defender.UnitCount);

            var outcome = CombatOutcome.Draw;
            if (attackerCasualties < defenderCasualties && defender.UnitCount - defenderCasualties <= 0)
                outcome = CombatOutcome.AttackerWins;
            else if (defenderCasualties < attackerCasualties && attacker.UnitCount - attackerCasualties <= 0)
                outcome = CombatOutcome.DefenderWins;
            else if (attackerCasualties > defenderCasualties)
                outcome = CombatOutcome.AttackerWins;
            else if (defenderCasualties > attackerCasualties)
                outcome = CombatOutcome.DefenderWins;

            float damageDealt = defenderCasualties * defenderStats.MaxHp;
            float damageReceived = attackerCasualties * attackerStats.MaxHp;

            return new CombatResult
            {
                Outcome = outcome,
                AttackerCasualties = attackerCasualties,
                DefenderCasualties = defenderCasualties,
                DamageDealt = damageDealt,
                DamageReceived = damageReceived,
                IsResolved = true
            };
        }

        private float GetAbilityModifier(UnitType unitType, bool isAttacking, int unitCount)
        {
            switch (unitType)
            {
                case UnitType.Worker:
                    // HoneyDrop: Heals allies, SwarmTactics: Bonus when outnumbering
                    if (!isAttacking) return 1.05f; // Slight defensive bonus from healing
                    if (unitCount > 10) return 1.15f; // Swarm tactics when many workers
                    return 1.0f;
                case UnitType.Stinger:
                    // DiveBomb: First strike advantage
                    if (isAttacking) return 1.25f;
                    // VenomSting: Damage over time weakens enemy
                    return 1.1f;
                case UnitType.Guard:
                    // Taunt: Forces enemy to attack guards (better armor utilization)
                    // ShieldWall: Formation defense bonus
                    return isAttacking ? 0.95f : 1.2f;
                case UnitType.QueenGuard:
                    // RoyalDecree: Buffs all allies
                    // QueenPresence: Prevents retreat
                    return 1.2f;
                default:
                    return 1.0f;
            }
        }

        private void ApplyCombatResult(ref SystemState state, Entity attackerEntity, int defenderIndex, CombatResult result,
            NativeArray<CombatSquad> squads, NativeArray<Entity> squadEntities)
        {
            var attackerSquad = state.EntityManager.GetComponentData<CombatSquad>(attackerEntity);
            attackerSquad.UnitCount -= result.AttackerCasualties;
            attackerSquad.IsAttacking = false;
            attackerSquad.TargetEntity = Entity.Null;
            state.EntityManager.SetComponentData(attackerEntity, attackerSquad);

            if (defenderIndex >= 0 && defenderIndex < squadEntities.Length)
            {
                var defenderEntity = squadEntities[defenderIndex];
                var defenderSquad = state.EntityManager.GetComponentData<CombatSquad>(defenderEntity);
                defenderSquad.UnitCount -= result.DefenderCasualties;

                if (defenderSquad.UnitCount <= 0)
                {
                    state.EntityManager.DestroyEntity(defenderEntity);
                }
                else
                {
                    state.EntityManager.SetComponentData(defenderEntity, defenderSquad);
                }
            }

            // Destroy attacker if no units left
            if (attackerSquad.UnitCount <= 0)
            {
                state.EntityManager.DestroyEntity(attackerEntity);
            }
        }

        private void UpdateAbilityTimers(ref SystemState state)
        {
            var query = SystemAPI.QueryBuilder().WithAll<CombatUnit, CombatTag>().Build();
            var units = query.ToEntityArray(Allocator.TempJob);
            var unitData = query.ToComponentDataArray<CombatUnit>(Allocator.TempJob);
            var dt = SystemAPI.Time.DeltaTime;

            for (int i = 0; i < units.Length; i++)
            {
                var unit = unitData[i];
                if (unit.AbilityTimer > 0)
                {
                    unit.AbilityTimer = math.max(0, unit.AbilityTimer - dt);
                }
                if (unit.AbilityUsedThisCombat && unit.AbilityTimer <= 0)
                {
                    unit.AbilityUsedThisCombat = false;
                }
                state.EntityManager.SetComponentData(units[i], unit);
            }

            units.Dispose();
            unitData.Dispose();
        }

        private CombatStats GetUnitStats(UnitType type)
        {
            return type switch
            {
                UnitType.Worker => new CombatStats { BaseHp = 50f, BaseDamage = 5f, BaseArmor = 2f, BaseSpeed = 3f, BaseRange = 1.5f, BaseAttackCooldown = 1.5f },
                UnitType.Stinger => new CombatStats { BaseHp = 80f, BaseDamage = 15f, BaseArmor = 5f, BaseSpeed = 4f, BaseRange = 2f, BaseAttackCooldown = 1.2f },
                UnitType.Guard => new CombatStats { BaseHp = 120f, BaseDamage = 10f, BaseArmor = 10f, BaseSpeed = 2f, BaseRange = 1f, BaseAttackCooldown = 2f },
                UnitType.QueenGuard => new CombatStats { BaseHp = 200f, BaseDamage = 25f, BaseArmor = 15f, BaseSpeed = 1.5f, BaseRange = 2.5f, BaseAttackCooldown = 1.8f },
                _ => new CombatStats { BaseHp = 50f, BaseDamage = 5f, BaseArmor = 2f, BaseSpeed = 3f, BaseRange = 1.5f, BaseAttackCooldown = 1.5f }
            };
        }

        private float GetFormationModifier(Formation formation, bool isAttacking)
        {
            return formation switch
            {
                Formation.Line => isAttacking ? 1.1f : 1.0f,
                Formation.Wedge => isAttacking ? 1.2f : 0.9f,
                Formation.Circle => isAttacking ? 0.9f : 1.2f,
                Formation.Scatter => isAttacking ? 0.8f : 1.1f,
                _ => 1.0f
            };
        }
    }

    [BurstCompile]
    public partial struct CombatMovementSystem : ISystem
    {
        private EntityQuery _squadQuery;

        public void OnCreate(ref SystemState state)
        {
            _squadQuery = SystemAPI.QueryBuilder().WithAll<CombatSquad, CombatTag>().Build();
            state.RequireForUpdate(_squadQuery);
        }

        public void OnUpdate(ref SystemState state)
        {
            var dt = SystemAPI.Time.DeltaTime;
            var squads = _squadQuery.ToEntityArray(Allocator.TempJob);
            var squadData = _squadQuery.ToComponentDataArray<CombatSquad>(Allocator.TempJob);

            for (int i = 0; i < squads.Length; i++)
            {
                var entity = squads[i];
                var squad = squadData[i];

                if (squad.UnitCount <= 0)
                    continue;

                float3 currentPos = squad.Position;
                float3 targetPos = squad.TargetPosition;

                float distance = math.distance(currentPos, targetPos);
                if (distance < 0.1f)
                    continue;

                var stats = GetUnitStats(squad.UnitType);
                float moveSpeed = stats.BaseSpeed * dt;
                float3 direction = math.normalize(targetPos - currentPos);
                float3 newPos = currentPos + direction * math.min(moveSpeed, distance);

                // Grid pathfinding - snap to grid
                newPos.x = math.round(newPos.x);
                newPos.z = math.round(newPos.z);
                newPos.y = 0f;

                squad.Position = newPos;
                state.EntityManager.SetComponentData(entity, squad);

                // Update individual unit positions
                UpdateUnitPositions(ref state, squad, newPos);
            }

            squads.Dispose();
            squadData.Dispose();
        }

        private void UpdateUnitPositions(ref SystemState state, CombatSquad squad, float3 squadPosition)
        {
            var unitQuery = SystemAPI.QueryBuilder().WithAll<CombatUnit, GridPosition, CombatTag>().Build();
            var units = unitQuery.ToEntityArray(Allocator.Temp);
            var unitData = unitQuery.ToComponentDataArray<CombatUnit>(Allocator.Temp);
            var gridData = unitQuery.ToComponentDataArray<GridPosition>(Allocator.Temp);

            int unitIndex = 0;
            for (int i = 0; i < units.Length && unitIndex < squad.UnitCount; i++)
            {
                if (unitData[i].Type == squad.UnitType)
                {
                    var gridPos = gridData[i];
                    gridPos.WorldPosition = squadPosition;
                    gridPos.Cell = new int2((int)squadPosition.x + (unitIndex % 5), (int)squadPosition.z + (unitIndex / 5));
                    state.EntityManager.SetComponentData(units[i], gridPos);
                    unitIndex++;
                }
            }

            units.Dispose();
            unitData.Dispose();
            gridData.Dispose();
        }

        private CombatStats GetUnitStats(UnitType type)
        {
            return type switch
            {
                UnitType.Worker => new CombatStats { BaseHp = 50f, BaseDamage = 5f, BaseArmor = 2f, BaseSpeed = 3f, BaseRange = 1.5f, BaseAttackCooldown = 1.5f },
                UnitType.Stinger => new CombatStats { BaseHp = 80f, BaseDamage = 15f, BaseArmor = 5f, BaseSpeed = 4f, BaseRange = 2f, BaseAttackCooldown = 1.2f },
                UnitType.Guard => new CombatStats { BaseHp = 120f, BaseDamage = 10f, BaseArmor = 10f, BaseSpeed = 2f, BaseRange = 1f, BaseAttackCooldown = 2f },
                UnitType.QueenGuard => new CombatStats { BaseHp = 200f, BaseDamage = 25f, BaseArmor = 15f, BaseSpeed = 1.5f, BaseRange = 2.5f, BaseAttackCooldown = 1.8f },
                _ => new CombatStats { BaseHp = 50f, BaseDamage = 5f, BaseArmor = 2f, BaseSpeed = 3f, BaseRange = 1.5f, BaseAttackCooldown = 1.5f }
            };
        }

        // Public static method for pathfinding (can be used by other systems)
        public static NativeList<int2> FindPath(int2 start, int2 target, Allocator allocator)
        {
            var path = new NativeList<int2>(allocator);
            // Simple A* or Bresenham line algorithm
            int2 current = start;
            path.Add(current);

            while (current != target)
            {
                int dx = math.abs(target.x - current.x);
                int dz = math.abs(target.z - current.z);
                int sx = current.x < target.x ? 1 : -1;
                int sz = current.z < target.z ? 1 : -1;
                int err = (dx > dz ? dx : -dz) / 2;

                if (dx > dz)
                {
                    current.x += sx;
                }
                else
                {
                    current.z += sz;
                }
                path.Add(current);
            }

            return path;
        }
    }

    [BurstCompile]
    public partial struct CombatVfxSystem : ISystem
    {
        private EntityQuery _combatResultQuery;

        public void OnCreate(ref SystemState state)
        {
            _combatResultQuery = SystemAPI.QueryBuilder().WithAll<CombatResult, CombatTag>().Build();
            state.RequireForUpdate(_combatResultQuery);
        }

        public void OnUpdate(ref SystemState state)
        {
            var results = _combatResultQuery.ToComponentDataArray<CombatResult>(Allocator.TempJob);
            var entities = _combatResultQuery.ToEntityArray(Allocator.TempJob);

            for (int i = 0; i < results.Length; i++)
            {
                var result = results[i];
                var entity = entities[i];

                if (!result.IsResolved)
                    continue;

                // Trigger particle effects based on combat outcome
                SpawnCombatParticles(ref state, entity, result);

                // Clean up result after processing
                state.EntityManager.RemoveComponent<CombatResult>(entity);
            }

            results.Dispose();
            entities.Dispose();
        }

        private void SpawnCombatParticles(ref SystemState state, Entity entity, CombatResult result)
        {
            // This would integrate with Unity's Particle System
            // For now, just log the effect that would be spawned
            UnityEngine.Debug.Log($"[CombatVfxSystem] Spawning particles for entity {entity.Index}: " +
                $"Outcome={result.Outcome}, AttackerCasualties={result.AttackerCasualties}, " +
                $"DefenderCasualties={result.DefenderCasualties}");

            // Example particle effect types based on outcome:
            // - AttackerWins: Golden honey burst
            // - DefenderWins: Red sting particles
            // - Draw: White pollen dust
            // - High casualties: Large explosion effect
        }
    }

    // Static helper class for server-authoritative auto-resolve
    public static class CombatSystem
    {
        public static CombatOutcome Resolve(Entity attacker, Entity defender, World world)
        {
            var attackerUnit = world.EntityManager.GetComponentData<CombatUnit>(attacker);
            var defenderUnit = world.EntityManager.GetComponentData<CombatUnit>(defender);

            float attackerEffectiveness = CombatArchetypes.GetTypeEffectiveness(attackerUnit.Type, defenderUnit.Type);
            float defenderEffectiveness = CombatArchetypes.GetTypeEffectiveness(defenderUnit.Type, attackerUnit.Type);

            float attackerPower = attackerUnit.Damage * attackerEffectiveness * (1f - defenderUnit.Armor * 0.05f);
            float defenderPower = defenderUnit.Damage * defenderEffectiveness * (1f - attackerUnit.Armor * 0.05f);

            if (attackerPower > defenderPower)
                return CombatOutcome.AttackerWins;
            else if (defenderPower > attackerPower)
                return CombatOutcome.DefenderWins;

            return CombatOutcome.Draw;
        }

        public static CombatResult AutoResolve(Entity attackerSquad, Entity defenderSquad, World world)
        {
            var attacker = world.EntityManager.GetComponentData<CombatSquad>(attackerSquad);
            var defender = world.EntityManager.GetComponentData<CombatSquad>(defenderSquad);

            var resolutionSystem = new CombatResolutionSystem();
            return resolutionSystem.ResolveSquadCombat(attacker, defender);
        }
    }
}
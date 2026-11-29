using Unity.Entities;
using Unity.Mathematics;
using Unity.Collections;
using PlanetBee.ECS.Combat;

namespace PlanetBee.ECS.Combat
{
    public static class CombatArchetypes
    {
        public static Entity CreateWorker(World world, float3 position = default)
        {
            var entity = world.EntityManager.CreateEntity(
                typeof(CombatUnit),
                typeof(CombatStats),
                typeof(GridPosition),
                typeof(CombatTag)
            );

            var stats = new CombatStats
            {
                BaseHp = 50f,
                BaseDamage = 5f,
                BaseArmor = 2f,
                BaseSpeed = 3f,
                BaseRange = 1.5f,
                BaseAttackCooldown = 1.5f
            };

            var unit = new CombatUnit
            {
                Type = UnitType.Worker,
                MaxHp = stats.BaseHp,
                CurrentHp = stats.BaseHp,
                Damage = stats.BaseDamage,
                Armor = stats.BaseArmor,
                Speed = stats.BaseSpeed,
                Range = stats.BaseRange,
                AttackCooldown = stats.BaseAttackCooldown,
                AttackTimer = 0f,
                Ability = UnitAbility.HoneyDrop,
                AbilityCooldown = 10f,
                AbilityTimer = 0f,
                AbilityUsedThisCombat = false
            };

            var gridPos = new GridPosition
            {
                Cell = new int2((int)position.x, (int)position.z),
                WorldPosition = position
            };

            world.EntityManager.SetComponentData(entity, stats);
            world.EntityManager.SetComponentData(entity, unit);
            world.EntityManager.SetComponentData(entity, gridPos);

            return entity;
        }

        public static Entity CreateStinger(World world, float3 position = default)
        {
            var entity = world.EntityManager.CreateEntity(
                typeof(CombatUnit),
                typeof(CombatStats),
                typeof(GridPosition),
                typeof(CombatTag)
            );

            var stats = new CombatStats
            {
                BaseHp = 80f,
                BaseDamage = 15f,
                BaseArmor = 5f,
                BaseSpeed = 4f,
                BaseRange = 2f,
                BaseAttackCooldown = 1.2f
            };

            var unit = new CombatUnit
            {
                Type = UnitType.Stinger,
                MaxHp = stats.BaseHp,
                CurrentHp = stats.BaseHp,
                Damage = stats.BaseDamage,
                Armor = stats.BaseArmor,
                Speed = stats.BaseSpeed,
                Range = stats.BaseRange,
                AttackCooldown = stats.BaseAttackCooldown,
                AttackTimer = 0f,
                Ability = UnitAbility.DiveBomb,
                AbilityCooldown = 8f,
                AbilityTimer = 0f,
                AbilityUsedThisCombat = false
            };

            var gridPos = new GridPosition
            {
                Cell = new int2((int)position.x, (int)position.z),
                WorldPosition = position
            };

            world.EntityManager.SetComponentData(entity, stats);
            world.EntityManager.SetComponentData(entity, unit);
            world.EntityManager.SetComponentData(entity, gridPos);

            return entity;
        }

        public static Entity CreateGuard(World world, float3 position = default)
        {
            var entity = world.EntityManager.CreateEntity(
                typeof(CombatUnit),
                typeof(CombatStats),
                typeof(GridPosition),
                typeof(CombatTag)
            );

            var stats = new CombatStats
            {
                BaseHp = 120f,
                BaseDamage = 10f,
                BaseArmor = 10f,
                BaseSpeed = 2f,
                BaseRange = 1f,
                BaseAttackCooldown = 2f
            };

            var unit = new CombatUnit
            {
                Type = UnitType.Guard,
                MaxHp = stats.BaseHp,
                CurrentHp = stats.BaseHp,
                Damage = stats.BaseDamage,
                Armor = stats.BaseArmor,
                Speed = stats.BaseSpeed,
                Range = stats.BaseRange,
                AttackCooldown = stats.BaseAttackCooldown,
                AttackTimer = 0f,
                Ability = UnitAbility.Taunt,
                AbilityCooldown = 12f,
                AbilityTimer = 0f,
                AbilityUsedThisCombat = false
            };

            var gridPos = new GridPosition
            {
                Cell = new int2((int)position.x, (int)position.z),
                WorldPosition = position
            };

            world.EntityManager.SetComponentData(entity, stats);
            world.EntityManager.SetComponentData(entity, unit);
            world.EntityManager.SetComponentData(entity, gridPos);

            return entity;
        }

        public static Entity CreateQueenGuard(World world, float3 position = default)
        {
            var entity = world.EntityManager.CreateEntity(
                typeof(CombatUnit),
                typeof(CombatStats),
                typeof(GridPosition),
                typeof(CombatTag)
            );

            var stats = new CombatStats
            {
                BaseHp = 200f,
                BaseDamage = 25f,
                BaseArmor = 15f,
                BaseSpeed = 1.5f,
                BaseRange = 2.5f,
                BaseAttackCooldown = 1.8f
            };

            var unit = new CombatUnit
            {
                Type = UnitType.QueenGuard,
                MaxHp = stats.BaseHp,
                CurrentHp = stats.BaseHp,
                Damage = stats.BaseDamage,
                Armor = stats.BaseArmor,
                Speed = stats.BaseSpeed,
                Range = stats.BaseRange,
                AttackCooldown = stats.BaseAttackCooldown,
                AttackTimer = 0f,
                Ability = UnitAbility.RoyalDecree,
                AbilityCooldown = 15f,
                AbilityTimer = 0f,
                AbilityUsedThisCombat = false
            };

            var gridPos = new GridPosition
            {
                Cell = new int2((int)position.x, (int)position.z),
                WorldPosition = position
            };

            world.EntityManager.SetComponentData(entity, stats);
            world.EntityManager.SetComponentData(entity, unit);
            world.EntityManager.SetComponentData(entity, gridPos);

            return entity;
        }

        public static Entity CreateSquad(World world, UnitType unitType, int count, float3 position = default, Formation formation = Formation.Line)
        {
            var squadEntity = world.EntityManager.CreateEntity(typeof(CombatSquad), typeof(CombatTag));

            var squad = new CombatSquad
            {
                SquadEntity = squadEntity,
                UnitType = unitType,
                UnitCount = count,
                Formation = formation,
                Position = position,
                TargetPosition = position,
                IsAttacking = false,
                TargetEntity = Entity.Null
            };

            world.EntityManager.SetComponentData(squadEntity, squad);

            // Create individual units for the squad
            for (int i = 0; i < count; i++)
            {
                float3 unitPos = position;
                unitPos.x += (i % 5) * 1.5f;
                unitPos.z += (i / 5) * 1.5f;

                switch (unitType)
                {
                    case UnitType.Worker:
                        CreateWorker(world, unitPos);
                        break;
                    case UnitType.Stinger:
                        CreateStinger(world, unitPos);
                        break;
                    case UnitType.Guard:
                        CreateGuard(world, unitPos);
                        break;
                    case UnitType.QueenGuard:
                        CreateQueenGuard(world, unitPos);
                        break;
                }
            }

            return squadEntity;
        }

        public static float GetTypeEffectiveness(UnitType attacker, UnitType defender)
        {
            // Rock-Paper-Scissors: Guard > Stinger > Worker > Guard
            // QueenGuard is strong against all
            if (attacker == UnitType.QueenGuard) return 1.5f;

            if (attacker == UnitType.Guard && defender == UnitType.Stinger) return 2.5f;
            if (attacker == UnitType.Stinger && defender == UnitType.Worker) return 2.5f;
            if (attacker == UnitType.Worker && defender == UnitType.Guard) return 2.5f;

            // Disadvantage cases
            if (attacker == UnitType.Stinger && defender == UnitType.Guard) return 0.4f;
            if (attacker == UnitType.Worker && defender == UnitType.Stinger) return 0.4f;
            if (attacker == UnitType.Guard && defender == UnitType.Worker) return 0.4f;

            if (defender == UnitType.QueenGuard) return 0.75f;

            return 1.0f;
        }
    }
}
using NUnit.Framework;
using Unity.Entities;
using Unity.Mathematics;
using PlanetBee.ECS.Combat;

namespace PlanetBee.Tests.ECS.Combat
{
    public class CombatTests
    {
        [Test]
        public void TestGuardBeatsStinger()
        {
            var world = new World("Test");
            var guard = CombatArchetypes.CreateGuard(world);
            var stinger = CombatArchetypes.CreateStinger(world);
            var result = CombatSystem.Resolve(guard, stinger, world);
            Assert.AreEqual(CombatOutcome.AttackerWins, result);
            world.Dispose();
        }

        [Test]
        public void TestStingerBeatsWorker()
        {
            var world = new World("Test");
            var stinger = CombatArchetypes.CreateStinger(world);
            var worker = CombatArchetypes.CreateWorker(world);
            var result = CombatSystem.Resolve(stinger, worker, world);
            Assert.AreEqual(CombatOutcome.AttackerWins, result);
            world.Dispose();
        }

        [Test]
        public void TestWorkerBeatsGuard()
        {
            var world = new World("Test");
            var worker = CombatArchetypes.CreateWorker(world);
            var guard = CombatArchetypes.CreateGuard(world);
            var result = CombatSystem.Resolve(worker, guard, world);
            Assert.AreEqual(CombatOutcome.AttackerWins, result);
            world.Dispose();
        }

        [Test]
        public void TestStingerLosesToGuard()
        {
            var world = new World("Test");
            var stinger = CombatArchetypes.CreateStinger(world);
            var guard = CombatArchetypes.CreateGuard(world);
            var result = CombatSystem.Resolve(stinger, guard, world);
            Assert.AreEqual(CombatOutcome.DefenderWins, result);
            world.Dispose();
        }

        [Test]
        public void TestWorkerLosesToStinger()
        {
            var world = new World("Test");
            var worker = CombatArchetypes.CreateWorker(world);
            var stinger = CombatArchetypes.CreateStinger(world);
            var result = CombatSystem.Resolve(worker, stinger, world);
            Assert.AreEqual(CombatOutcome.DefenderWins, result);
            world.Dispose();
        }

        [Test]
        public void TestGuardLosesToWorker()
        {
            var world = new World("Test");
            var guard = CombatArchetypes.CreateGuard(world);
            var worker = CombatArchetypes.CreateWorker(world);
            var result = CombatSystem.Resolve(guard, worker, world);
            Assert.AreEqual(CombatOutcome.DefenderWins, result);
            world.Dispose();
        }

        [Test]
        public void TestQueenGuardStrongAgainstAll()
        {
            var world = new World("Test");
            var queenGuard = CombatArchetypes.CreateQueenGuard(world);
            var worker = CombatArchetypes.CreateWorker(world);
            var stinger = CombatArchetypes.CreateStinger(world);
            var guard = CombatArchetypes.CreateGuard(world);

            Assert.AreEqual(CombatOutcome.AttackerWins, CombatSystem.Resolve(queenGuard, worker, world));
            Assert.AreEqual(CombatOutcome.AttackerWins, CombatSystem.Resolve(queenGuard, stinger, world));
            Assert.AreEqual(CombatOutcome.AttackerWins, CombatSystem.Resolve(queenGuard, guard, world));

            world.Dispose();
        }

        [Test]
        public void TestSquadAutoResolve()
        {
            var world = new World("Test");
            var attackerSquad = CombatArchetypes.CreateSquad(world, UnitType.Guard, 10);
            var defenderSquad = CombatArchetypes.CreateSquad(world, UnitType.Worker, 15);
            var result = CombatSystem.AutoResolve(attackerSquad, defenderSquad, world);
            Assert.IsTrue(result.AttackerCasualties < result.DefenderCasualties);
            world.Dispose();
        }

        [Test]
        public void TestSquadAutoResolveWorkerVsStinger()
        {
            var world = new World("Test");
            var attackerSquad = CombatArchetypes.CreateSquad(world, UnitType.Worker, 10);
            var defenderSquad = CombatArchetypes.CreateSquad(world, UnitType.Stinger, 10);
            var result = CombatSystem.AutoResolve(attackerSquad, defenderSquad, world);
            Assert.IsTrue(result.AttackerCasualties > result.DefenderCasualties);
            world.Dispose();
        }

        [Test]
        public void TestCombatUnitComponents()
        {
            var world = new World("Test");
            var worker = CombatArchetypes.CreateWorker(world);

            Assert.IsTrue(world.EntityManager.HasComponent<CombatUnit>(worker));
            Assert.IsTrue(world.EntityManager.HasComponent<CombatStats>(worker));
            Assert.IsTrue(world.EntityManager.HasComponent<GridPosition>(worker));
            Assert.IsTrue(world.EntityManager.HasComponent<CombatTag>(worker));

            var unit = world.EntityManager.GetComponentData<CombatUnit>(worker);
            Assert.AreEqual(UnitType.Worker, unit.Type);
            Assert.AreEqual(50f, unit.MaxHp);
            Assert.AreEqual(50f, unit.CurrentHp);
            Assert.AreEqual(5f, unit.Damage);
            Assert.AreEqual(2f, unit.Armor);
            Assert.AreEqual(3f, unit.Speed);
            Assert.AreEqual(1.5f, unit.Range);

            world.Dispose();
        }

        [Test]
        public void TestCombatSquadCreation()
        {
            var world = new World("Test");
            var squad = CombatArchetypes.CreateSquad(world, UnitType.Guard, 5, new float3(10, 0, 10), Formation.Wedge);

            Assert.IsTrue(world.EntityManager.HasComponent<CombatSquad>(squad));
            Assert.IsTrue(world.EntityManager.HasComponent<CombatTag>(squad));

            var squadData = world.EntityManager.GetComponentData<CombatSquad>(squad);
            Assert.AreEqual(UnitType.Guard, squadData.UnitType);
            Assert.AreEqual(5, squadData.UnitCount);
            Assert.AreEqual(Formation.Wedge, squadData.Formation);
            Assert.AreEqual(new float3(10, 0, 10), squadData.Position);
            Assert.IsFalse(squadData.IsAttacking);

            world.Dispose();
        }

        [Test]
        public void TestTypeEffectiveness()
        {
            Assert.AreEqual(2.5f, CombatArchetypes.GetTypeEffectiveness(UnitType.Guard, UnitType.Stinger));
            Assert.AreEqual(2.5f, CombatArchetypes.GetTypeEffectiveness(UnitType.Stinger, UnitType.Worker));
            Assert.AreEqual(2.5f, CombatArchetypes.GetTypeEffectiveness(UnitType.Worker, UnitType.Guard));
            Assert.AreEqual(0.4f, CombatArchetypes.GetTypeEffectiveness(UnitType.Stinger, UnitType.Guard));
            Assert.AreEqual(0.4f, CombatArchetypes.GetTypeEffectiveness(UnitType.Worker, UnitType.Stinger));
            Assert.AreEqual(0.4f, CombatArchetypes.GetTypeEffectiveness(UnitType.Guard, UnitType.Worker));
            Assert.AreEqual(1.5f, CombatArchetypes.GetTypeEffectiveness(UnitType.QueenGuard, UnitType.Worker));
            Assert.AreEqual(0.75f, CombatArchetypes.GetTypeEffectiveness(UnitType.Worker, UnitType.QueenGuard));
            Assert.AreEqual(1.0f, CombatArchetypes.GetTypeEffectiveness(UnitType.Worker, UnitType.Worker));
        }

        [Test]
        public void TestCombatMovementPathfinding()
        {
            var path = CombatMovementSystem.FindPath(new int2(0, 0), new int2(5, 3), Allocator.Temp);
            Assert.Greater(path.Length, 0);
            Assert.AreEqual(new int2(0, 0), path[0]);
            Assert.AreEqual(new int2(5, 3), path[path.Length - 1]);
            path.Dispose();
        }

        [Test]
        public void TestFormationModifiers()
        {
            var world = new World("Test");
            var attackerSquad = CombatArchetypes.CreateSquad(world, UnitType.Guard, 10, new float3(0, 0, 0), Formation.Line);
            var defenderSquad = CombatArchetypes.CreateSquad(world, UnitType.Worker, 10, new float3(10, 0, 10), Formation.Circle);

            var attackerData = world.EntityManager.GetComponentData<CombatSquad>(attackerSquad);
            var defenderData = world.EntityManager.GetComponentData<CombatSquad>(defenderSquad);

            attackerData.IsAttacking = true;
            attackerData.TargetEntity = defenderSquad;
            world.EntityManager.SetComponentData(attackerSquad, attackerData);

            var system = world.GetOrCreateSystemManaged<CombatResolutionSystem>();
            system.Update();

            var result = world.EntityManager.GetComponentData<CombatResult>(attackerSquad);
            Assert.IsTrue(result.IsResolved);

            world.Dispose();
        }

        // New tests for Unit Abilities
        [Test]
        public void TestWorkerHasHoneyDropAbility()
        {
            var world = new World("Test");
            var worker = CombatArchetypes.CreateWorker(world);
            var unit = world.EntityManager.GetComponentData<CombatUnit>(worker);
            Assert.AreEqual(UnitAbility.HoneyDrop, unit.Ability);
            Assert.AreEqual(10f, unit.AbilityCooldown);
            Assert.AreEqual(0f, unit.AbilityTimer);
            Assert.IsFalse(unit.AbilityUsedThisCombat);
            world.Dispose();
        }

        [Test]
        public void TestStingerHasDiveBombAbility()
        {
            var world = new World("Test");
            var stinger = CombatArchetypes.CreateStinger(world);
            var unit = world.EntityManager.GetComponentData<CombatUnit>(stinger);
            Assert.AreEqual(UnitAbility.DiveBomb, unit.Ability);
            Assert.AreEqual(8f, unit.AbilityCooldown);
            Assert.AreEqual(0f, unit.AbilityTimer);
            Assert.IsFalse(unit.AbilityUsedThisCombat);
            world.Dispose();
        }

        [Test]
        public void TestGuardHasTauntAbility()
        {
            var world = new World("Test");
            var guard = CombatArchetypes.CreateGuard(world);
            var unit = world.EntityManager.GetComponentData<CombatUnit>(guard);
            Assert.AreEqual(UnitAbility.Taunt, unit.Ability);
            Assert.AreEqual(12f, unit.AbilityCooldown);
            Assert.AreEqual(0f, unit.AbilityTimer);
            Assert.IsFalse(unit.AbilityUsedThisCombat);
            world.Dispose();
        }

        [Test]
        public void TestQueenGuardHasRoyalDecreeAbility()
        {
            var world = new World("Test");
            var queenGuard = CombatArchetypes.CreateQueenGuard(world);
            var unit = world.EntityManager.GetComponentData<CombatUnit>(queenGuard);
            Assert.AreEqual(UnitAbility.RoyalDecree, unit.Ability);
            Assert.AreEqual(15f, unit.AbilityCooldown);
            Assert.AreEqual(0f, unit.AbilityTimer);
            Assert.IsFalse(unit.AbilityUsedThisCombat);
            world.Dispose();
        }

        [Test]
        public void TestAbilityModifierWorkerDefensive()
        {
            var world = new World("Test");
            var system = world.GetOrCreateSystemManaged<CombatResolutionSystem>();

            // Use reflection to test private method
            var method = typeof(CombatResolutionSystem).GetMethod("GetAbilityModifier",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            float modifier = (float)method!.Invoke(system, new object[] { UnitType.Worker, false, 5 });
            Assert.AreEqual(1.05f, modifier); // Defensive bonus from HoneyDrop

            // Swarm tactics when many workers
            modifier = (float)method!.Invoke(system, new object[] { UnitType.Worker, true, 15 });
            Assert.AreEqual(1.15f, modifier);

            world.Dispose();
        }

        [Test]
        public void TestAbilityModifierStingerAttacking()
        {
            var world = new World("Test");
            var system = world.GetOrCreateSystemManaged<CombatResolutionSystem>();

            var method = typeof(CombatResolutionSystem).GetMethod("GetAbilityModifier",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            float modifier = (float)method!.Invoke(system, new object[] { UnitType.Stinger, true, 5 });
            Assert.AreEqual(1.25f, modifier); // DiveBomb first strike

            modifier = (float)method!.Invoke(system, new object[] { UnitType.Stinger, false, 5 });
            Assert.AreEqual(1.1f, modifier); // VenomSting DoT

            world.Dispose();
        }

        [Test]
        public void TestAbilityModifierGuard()
        {
            var world = new World("Test");
            var system = world.GetOrCreateSystemManaged<CombatResolutionSystem>();

            var method = typeof(CombatResolutionSystem).GetMethod("GetAbilityModifier",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            float attackModifier = (float)method!.Invoke(system, new object[] { UnitType.Guard, true, 5 });
            Assert.AreEqual(0.95f, attackModifier); // Slight offensive penalty

            float defenseModifier = (float)method!.Invoke(system, new object[] { UnitType.Guard, false, 5 });
            Assert.AreEqual(1.2f, defenseModifier); // Taunt + ShieldWall

            world.Dispose();
        }

        [Test]
        public void TestAbilityModifierQueenGuard()
        {
            var world = new World("Test");
            var system = world.GetOrCreateSystemManaged<CombatResolutionSystem>();

            var method = typeof(CombatResolutionSystem).GetMethod("GetAbilityModifier",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            float modifier = (float)method!.Invoke(system, new object[] { UnitType.QueenGuard, true, 5 });
            Assert.AreEqual(1.2f, modifier); // RoyalDecree + QueenPresence

            modifier = (float)method!.Invoke(system, new object[] { UnitType.QueenGuard, false, 5 });
            Assert.AreEqual(1.2f, modifier);

            world.Dispose();
        }

        [Test]
        public void TestAbilityTimerUpdates()
        {
            var world = new World("Test");
            var worker = CombatArchetypes.CreateWorker(world);

            // Set ability timer
            var unit = world.EntityManager.GetComponentData<CombatUnit>(worker);
            unit.AbilityTimer = 5f;
            unit.AbilityUsedThisCombat = true;
            world.EntityManager.SetComponentData(worker, unit);

            var system = world.GetOrCreateSystemManaged<CombatResolutionSystem>();

            // Simulate time passing
            SystemAPI.Time.DeltaTime = 1f;
            system.Update();

            unit = world.EntityManager.GetComponentData<CombatUnit>(worker);
            Assert.AreEqual(4f, unit.AbilityTimer);
            Assert.IsTrue(unit.AbilityUsedThisCombat);

            // Simulate more time passing
            SystemAPI.Time.DeltaTime = 5f;
            system.Update();

            unit = world.EntityManager.GetComponentData<CombatUnit>(worker);
            Assert.AreEqual(0f, unit.AbilityTimer);
            Assert.IsFalse(unit.AbilityUsedThisCombat); // Should reset when timer reaches 0

            world.Dispose();
        }

        [Test]
        public void TestSquadCombatWithAbilities()
        {
            var world = new World("Test");

            // Worker squad (with HoneyDrop healing) vs Stinger squad (with DiveBomb)
            var attackerSquad = CombatArchetypes.CreateSquad(world, UnitType.Worker, 20, new float3(0, 0, 0), Formation.Line);
            var defenderSquad = CombatArchetypes.CreateSquad(world, UnitType.Stinger, 10, new float3(10, 0, 10), Formation.Circle);

            var attackerData = world.EntityManager.GetComponentData<CombatSquad>(attackerSquad);
            var defenderData = world.EntityManager.GetComponentData<CombatSquad>(defenderSquad);

            attackerData.IsAttacking = true;
            attackerData.TargetEntity = defenderSquad;
            world.EntityManager.SetComponentData(attackerSquad, attackerData);

            var system = world.GetOrCreateSystemManaged<CombatResolutionSystem>();
            system.Update();

            var result = world.EntityManager.GetComponentData<CombatResult>(attackerSquad);
            Assert.IsTrue(result.IsResolved);

            // Workers get swarm tactics bonus when attacking with 20 units
            // Stingers get first strike when attacking but they're defending here
            Assert.Greater(result.DefenderCasualties, 0);

            world.Dispose();
        }

        [Test]
        public void TestAllUnitAbilitiesEnum()
        {
            // Verify all expected abilities exist
            Assert.AreEqual(8, System.Enum.GetValues(typeof(UnitAbility)).Length);
            Assert.IsTrue(System.Enum.IsDefined(typeof(UnitAbility), UnitAbility.HoneyDrop));
            Assert.IsTrue(System.Enum.IsDefined(typeof(UnitAbility), UnitAbility.DiveBomb));
            Assert.IsTrue(System.Enum.IsDefined(typeof(UnitAbility), UnitAbility.Taunt));
            Assert.IsTrue(System.Enum.IsDefined(typeof(UnitAbility), UnitAbility.RoyalDecree));
            Assert.IsTrue(System.Enum.IsDefined(typeof(UnitAbility), UnitAbility.SwarmTactics));
            Assert.IsTrue(System.Enum.IsDefined(typeof(UnitAbility), UnitAbility.VenomSting));
            Assert.IsTrue(System.Enum.IsDefined(typeof(UnitAbility), UnitAbility.ShieldWall));
            Assert.IsTrue(System.Enum.IsDefined(typeof(UnitAbility), UnitAbility.QueenPresence));
        }

        [Test]
        public void TestAllRaidEventTypesEnum()
        {
            // Verify all expected raid event types exist
            Assert.AreEqual(9, System.Enum.GetValues(typeof(RaidEventType)).Length);
            Assert.IsTrue(System.Enum.IsDefined(typeof(RaidEventType), RaidEventType.PyrrhicVictory));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RaidEventType), RaidEventType.ScoutIntel));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RaidEventType), RaidEventType.VengefulSwarm));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RaidEventType), RaidEventType.ResourceCache));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RaidEventType), RaidEventType.AncientRuins));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RaidEventType), RaidEventType.FriendlyTrader));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RaidEventType), RaidEventType.QueenBlessing));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RaidEventType), RaidEventType.SwarmMutation));
        }
    }
}
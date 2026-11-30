using NUnit.Framework;
using Unity.Entities;
using Unity.Collections;
using PlanetBee.ECS.Hive;

namespace PlanetBee.Tests.ECS
{
    public class HiveSimTests
    {
        [Test]
        public void TestResourceGathering()
        {
            var world = new World("Test");
            var entity = world.EntityManager.CreateEntity(typeof(ResourceComponent), typeof(ColonyState));
            var system = world.GetOrCreateSystemManaged<ResourceProductionSystem>();

            // Set initial resources and high population
            var resource = world.EntityManager.GetComponentData<ResourceComponent>(entity);
            resource.Nectar = 100;
            resource.Honey = 100;
            world.EntityManager.SetComponentData(entity, resource);

            var state = world.EntityManager.GetComponentData<ColonyState>(entity);
            state.Population = 100; // 10 honey per tick upkeep
            world.EntityManager.SetComponentData(entity, state);

            // Run system
            system.Update();

            // Verify resources
            var updatedResource = world.EntityManager.GetComponentData<ResourceComponent>(entity);
            Assert.Less(updatedResource.Honey, 100, "Honey should decrease due to upkeep and decay");
            Assert.Less(updatedResource.Nectar, 100, "Nectar should decrease due to decay");

            world.Dispose();
        }

        [Test]
        public void TestColonyStateComponent()
        {
            var world = new World("Test");
            var entity = world.EntityManager.CreateEntity(typeof(ColonyState));

            var state = world.EntityManager.GetComponentData<ColonyState>(entity);
            Assert.AreEqual(ColonyStatus.Active, state.Status);
            Assert.AreEqual(0, state.Population);
            Assert.AreEqual(0, state.BroodCount);

            world.Dispose();
        }

        [Test]
        public void TestBroodDevelopment()
        {
            var world = new World("Test");
            var entity = world.EntityManager.CreateEntity(typeof(BroodComponent), typeof(ColonyState));

            var brood = world.EntityManager.GetComponentData<BroodComponent>(entity);
            brood.Age = 0;
            brood.Stage = BroodStage.Egg;
            brood.DevelopmentProgress = 0f;
            world.EntityManager.SetComponentData(entity, brood);

            var system = world.GetOrCreateSystemManaged<BroodDevelopmentSystem>();
            system.Update();

            var updatedBrood = world.EntityManager.GetComponentData<BroodComponent>(entity);
            Assert.Greater(updatedBrood.DevelopmentProgress, 0f);

            world.Dispose();
        }

        [Test]
        public void TestBuildingProductionAndDependency()
        {
            var world = new World("Test");

            // Create colony entity with resources
            var colonyEntity = world.EntityManager.CreateEntity(typeof(ResourceComponent), typeof(ColonyState));

            var resource = world.EntityManager.GetComponentData<ResourceComponent>(colonyEntity);
            resource.Nectar = 0;
            resource.Pollen = 0;
            resource.Honey = 1000;
            resource.Wax = 100;
            resource.RoyalJelly = 0;
            world.EntityManager.SetComponentData(colonyEntity, resource);

            var state = world.EntityManager.GetComponentData<ColonyState>(colonyEntity);
            state.Status = ColonyStatus.Active;
            state.Population = 10;
            state.BroodCount = 0;
            world.EntityManager.SetComponentData(colonyEntity, state);

            // Add a Queen Chamber (L1) - this is the root building
            var queenChamberEntity = world.EntityManager.CreateEntity(
                typeof(BuildingComponent),
                typeof(ResourceComponent)
            );

            var building = new BuildingComponent
            {
                BuildingType = BuildingType.QueenChamber,
                Level = 1,
                IsActive = true,
                ConstructionProgress = 1f
            };
            world.EntityManager.SetComponentData(queenChamberEntity, building);

            var buildingResource = world.EntityManager.GetComponentData<ResourceComponent>(queenChamberEntity);
            buildingResource.Honey = 0;
            buildingResource.Pollen = 0;
            buildingResource.Wax = 0;
            buildingResource.Nectar = 0;
            buildingResource.RoyalJelly = 0;
            world.EntityManager.SetComponentData(queenChamberEntity, buildingResource);

            // Add a Honey Storage (L1) - should produce Honey
            var honeyStorageEntity = world.EntityManager.CreateEntity(
                typeof(BuildingComponent),
                typeof(ResourceComponent)
            );

            var honeyStorageBuilding = new BuildingComponent
            {
                BuildingType = BuildingType.HoneyStorage,
                Level = 1,
                IsActive = true,
                ConstructionProgress = 1f
            };
            world.EntityManager.SetComponentData(honeyStorageEntity, honeyStorageBuilding);

            var hsResource = world.EntityManager.GetComponentData<ResourceComponent>(honeyStorageEntity);
            hsResource.Honey = 0;
            hsResource.Pollen = 0;
            hsResource.Wax = 0;
            hsResource.Nectar = 0;
            hsResource.RoyalJelly = 0;
            world.EntityManager.SetComponentData(honeyStorageEntity, hsResource);

            // Create and run the BuildingSystem
            var buildingSystem = world.GetOrCreateSystemManaged<BuildingSystem>();
            buildingSystem.Update();

            // Verify Queen Chamber provides population cap bonus
            var updatedColony = world.EntityManager.GetComponentData<ColonyState>(colonyEntity);
            Assert.AreEqual(50, updatedColony.Population, "Queen Chamber L1 should allow up to 50 population");

            // Verify Honey Storage produces Honey
            var updatedHoneyStorage = world.EntityManager.GetComponentData<ResourceComponent>(honeyStorageEntity);
            Assert.Greater(updatedHoneyStorage.Honey, 0, "Honey Storage should produce Honey");

            world.Dispose();
        }
    }
}
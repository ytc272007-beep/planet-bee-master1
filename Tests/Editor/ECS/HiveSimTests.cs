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
            var entity = world.EntityManager.CreateEntity(typeof(ResourceComponent));
            var system = world.GetOrCreateSystemManaged<ResourceProductionSystem>();

            // Set initial resources
            var resource = world.EntityManager.GetComponentData<ResourceComponent>(entity);
            resource.Nectar = 0;
            resource.Pollen = 0;
            resource.Honey = 0;
            resource.Wax = 0;
            resource.RoyalJelly = 0;
            world.EntityManager.SetComponentData(entity, resource);

            // Run system
            system.Update();

            // Verify resources increased
            var updatedResource = world.EntityManager.GetComponentData<ResourceComponent>(entity);
            Assert.Greater(updatedResource.Nectar + updatedResource.Pollen + updatedResource.Honey + updatedResource.Wax + updatedResource.RoyalJelly, 0);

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
    }
}
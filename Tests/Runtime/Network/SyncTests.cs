using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Entities;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Networking;
using PlanetBee.ECS.Hive;
using PlanetBee.Network;

namespace PlanetBee.Tests.Network
{
    public class SyncTests
    {
        private World _world;
        private NetworkManager _networkManager;
        private GameObject _networkManagerGo;

        [SetUp]
        public void Setup()
        {
            _world = new World("TestWorld");

            _networkManagerGo = new GameObject("NetworkManager");
            _networkManager = _networkManagerGo.AddComponent<NetworkManager>();
            _networkManager.SetToken("test-token");
        }

        [TearDown]
        public void Teardown()
        {
            if (_world != null && _world.IsCreated)
            {
                _world.Dispose();
            }
            if (_networkManagerGo != null)
            {
                UnityEngine.Object.DestroyImmediate(_networkManagerGo);
            }
        }

        [UnityTest]
        public IEnumerator TestSyncApiToEcs()
        {
            var entity = _world.EntityManager.CreateEntity(typeof(ResourceComponent), typeof(ColonyState));

            var initialResource = new ResourceComponent
            {
                Nectar = 10,
                Pollen = 5,
                Honey = 20,
                Wax = 3,
                RoyalJelly = 1
            };
            _world.EntityManager.SetComponentData(entity, initialResource);

            var initialState = new ColonyState
            {
                Status = ColonyStatus.Active,
                Population = 100,
                BroodCount = 10
            };
            _world.EntityManager.SetComponentData(entity, initialState);

            var mockResponse = new ColonyStateResponse
            {
                userId = "user1",
                username = "testuser",
                colony = new ColonyData
                {
                    name = "Test Colony",
                    population = 250,
                    resources = new ResourceData
                    {
                        honey = 500,
                        pollen = 200,
                        wax = 100
                    },
                    buildings = new List<BuildingData>
                    {
                        new BuildingData { id = "hive1", type = "Hive", level = 3 },
                        new BuildingData { id = "storage1", type = "Storage", level = 2 }
                    },
                    lastUpdated = DateTime.UtcNow.ToString("O")
                }
            };

            var syncSystem = _world.GetOrCreateSystemManaged<SyncColonySystem>();
            syncSystem.ApplyColonyState(mockResponse);

            var updatedResource = _world.EntityManager.GetComponentData<ResourceComponent>(entity);
            var updatedState = _world.EntityManager.GetComponentData<ColonyState>(entity);

            Assert.AreEqual(500, updatedResource.Honey, "Honey should be updated from API response");
            Assert.AreEqual(200, updatedResource.Pollen, "Pollen should be updated from API response");
            Assert.AreEqual(100, updatedResource.Wax, "Wax should be updated from API response");
            Assert.AreEqual(10, updatedResource.Nectar, "Nectar should remain unchanged (not in API)");
            Assert.AreEqual(1, updatedResource.RoyalJelly, "RoyalJelly should remain unchanged (not in API)");

            Assert.AreEqual(250, updatedState.Population, "Population should be updated from API response");
            Assert.AreEqual(ColonyStatus.Active, updatedState.Status, "Status should remain unchanged");
            Assert.AreEqual(10, updatedState.BroodCount, "BroodCount should remain unchanged");

            yield return null;
        }

        [UnityTest]
        public IEnumerator TestSyncHandlesNullResources()
        {
            var entity = _world.EntityManager.CreateEntity(typeof(ResourceComponent), typeof(ColonyState));

            var initialResource = new ResourceComponent
            {
                Nectar = 10,
                Pollen = 5,
                Honey = 20,
                Wax = 3,
                RoyalJelly = 1
            };
            _world.EntityManager.SetComponentData(entity, initialResource);

            var mockResponse = new ColonyStateResponse
            {
                userId = "user1",
                username = "testuser",
                colony = new ColonyData
                {
                    name = "Test Colony",
                    population = 250,
                    resources = null,
                    buildings = new List<BuildingData>(),
                    lastUpdated = DateTime.UtcNow.ToString("O")
                }
            };

            var syncSystem = _world.GetOrCreateSystemManaged<SyncColonySystem>();
            syncSystem.ApplyColonyState(mockResponse);

            var updatedResource = _world.EntityManager.GetComponentData<ResourceComponent>(entity);

            Assert.AreEqual(0, updatedResource.Honey, "Honey should default to 0 when resources is null");
            Assert.AreEqual(0, updatedResource.Pollen, "Pollen should default to 0 when resources is null");
            Assert.AreEqual(0, updatedResource.Wax, "Wax should default to 0 when resources is null");

            yield return null;
        }

        [UnityTest]
        public IEnumerator TestSyncHandlesNullColony()
        {
            var entity = _world.EntityManager.CreateEntity(typeof(ResourceComponent), typeof(ColonyState));

            var initialResource = new ResourceComponent
            {
                Honey = 20,
                Pollen = 5,
                Wax = 3
            };
            _world.EntityManager.SetComponentData(entity, initialResource);

            var mockResponse = new ColonyStateResponse
            {
                userId = "user1",
                username = "testuser",
                colony = null
            };

            var syncSystem = _world.GetOrCreateSystemManaged<SyncColonySystem>();
            syncSystem.ApplyColonyState(mockResponse);

            var updatedResource = _world.EntityManager.GetComponentData<ResourceComponent>(entity);

            Assert.AreEqual(20, updatedResource.Honey, "Honey should remain unchanged when colony is null");
            Assert.AreEqual(5, updatedResource.Pollen, "Pollen should remain unchanged when colony is null");
            Assert.AreEqual(3, updatedResource.Wax, "Wax should remain unchanged when colony is null");

            yield return null;
        }

        [Test]
        public void TestNetworkManagerSingleton()
        {
            var instance1 = NetworkManager.Instance;
            var instance2 = NetworkManager.Instance;

            Assert.AreSame(instance1, instance2, "NetworkManager should be a singleton");
        }

        [Test]
        public void TestNetworkManagerTokenHandling()
        {
            _networkManager.ClearToken();
            Assert.IsFalse(_networkManager.IsAuthenticated, "Should not be authenticated without token");

            _networkManager.SetToken("test-jwt-token");
            Assert.IsTrue(_networkManager.IsAuthenticated, "Should be authenticated with token");
            Assert.AreEqual("test-jwt-token", _networkManager.JwtToken, "Token should be retrievable");

            _networkManager.ClearToken();
            Assert.IsFalse(_networkManager.IsAuthenticated, "Should not be authenticated after clearing token");
        }
    }
}
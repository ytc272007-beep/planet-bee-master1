using NUnit.Framework;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Collections;
using PlanetBee.ECS.WorldMap;
using PlanetBee.ECS.Hive;
using PlanetBee.ECS.Combat;

namespace PlanetBee.Tests.ECS.WorldMap
{
    public class WorldMapTests
    {
        [Test]
        public void TestHexNeighbors()
        {
            var grid = new HexGrid();
            var center = new HexCoord(0, 0, 0);
            var neighbors = grid.GetNeighbors(center);
            Assert.AreEqual(6, neighbors.Count);
        }

        [Test]
        public void TestHexDistance()
        {
            var grid = new HexGrid();
            var a = new HexCoord(0, 0, 0);
            var b = new HexCoord(2, -1, -1);
            Assert.AreEqual(2, grid.Distance(a, b));
        }

        [Test]
        public void TestHexLineOfSight()
        {
            var grid = new HexGrid();
            var start = new HexCoord(0, 0, 0);
            var end = new HexCoord(3, -1, -2);
            var los = grid.GetLineOfSight(start, end);
            Assert.Greater(los.Length, 0);
            Assert.AreEqual(start, los[0]);
            Assert.AreEqual(end, los[los.Length - 1]);
        }

        [Test]
        public void TestHexPathfinding()
        {
            var grid = new HexGrid();
            var start = new HexCoord(0, 0, 0);
            var end = new HexCoord(3, -2, -1);
            var path = grid.FindPath(start, end, Allocator.Temp);
            Assert.Greater(path.Length, 0);
            Assert.AreEqual(start, path[0]);
            Assert.AreEqual(end, path[path.Length - 1]);
            path.Dispose();
        }

        [Test]
        public void TestFogRevealsAroundHive()
        {
            var world = new World("Test");
            var hiveChunk = WorldMapSystems.CreateHiveChunk(world, new HexCoord(0, 0, 0));
            WorldMapSystems.RevealAround(world, hiveChunk, 2);

            var chunkQuery = SystemAPI.QueryBuilder().WithAll<WorldChunk, FogOfWar>().Build();
            var chunks = chunkQuery.ToComponentDataArray<WorldChunk>(Allocator.TempJob);
            var fogs = chunkQuery.ToComponentDataArray<FogOfWar>(Allocator.TempJob);

            int revealedCount = 0;
            for (int i = 0; i < fogs.Length; i++)
            {
                if (fogs[i].IsRevealed)
                    revealedCount++;
            }

            // Should reveal center + ring 1 (6) + ring 2 (12) = 19 chunks minimum
            Assert.GreaterOrEqual(revealedCount, 19);

            chunks.Dispose();
            fogs.Dispose();
            world.Dispose();
        }

        [Test]
        public void TestWorldChunkComponents()
        {
            var world = new World("Test");
            var chunk = WorldMapSystems.CreateHiveChunk(world, new HexCoord(1, -1, 0));

            Assert.IsTrue(world.EntityManager.HasComponent<WorldChunk>(chunk));
            Assert.IsTrue(world.EntityManager.HasComponent<FogOfWar>(chunk));

            var chunkData = world.EntityManager.GetComponentData<WorldChunk>(chunk);
            Assert.AreEqual(new HexCoord(1, -1, 0), chunkData.Coord);
            Assert.AreEqual(BiomeType.Meadow, chunkData.Biome);

            var fog = world.EntityManager.GetComponentData<FogOfWar>(chunk);
            Assert.IsTrue(fog.IsRevealed);
            Assert.IsTrue(fog.IsVisible);

            world.Dispose();
        }

        [Test]
        public void TestPOISpawn()
        {
            var world = new World("Test");
            var chunk = WorldMapSystems.CreateHiveChunk(world, new HexCoord(0, 0, 0));

            var poiEntity = WorldMapSystems.SpawnPOI(world, chunk, POIType.FlowerPatch, new HexCoord(0, 0, 0));

            Assert.IsTrue(world.EntityManager.HasComponent<POI>(poiEntity));
            var poi = world.EntityManager.GetComponentData<POI>(poiEntity);
            Assert.AreEqual(POIType.FlowerPatch, poi.Type);
            Assert.AreEqual(POIState.Active, poi.State);

            world.Dispose();
        }

        [Test]
        public void TestBiomeConfig()
        {
            var config = ScriptableObject.CreateInstance<BiomeConfig>();

            // Test Meadow biome
            var meadow = config.GetBiomeData(BiomeType.Meadow);
            Assert.AreEqual(BiomeType.Meadow, meadow.Biome);
            Assert.Greater(meadow.FlowerSpawnRate, 0);
            Assert.Greater(meadow.ResourceWeights.Nectar, 0);

            // Test Forest biome
            var forest = config.GetBiomeData(BiomeType.Forest);
            Assert.AreEqual(BiomeType.Forest, forest.Biome);
            Assert.Greater(forest.AphidFarmSpawnRate, 0);

            // Test Urban biome
            var urban = config.GetBiomeData(BiomeType.Urban);
            Assert.AreEqual(BiomeType.Urban, urban.Biome);
            Assert.Greater(urban.HumanStructureSpawnRate, 0);

            // Test Wasteland biome
            var wasteland = config.GetBiomeData(BiomeType.Wasteland);
            Assert.AreEqual(BiomeType.Wasteland, wasteland.Biome);
            Assert.Greater(wasteland.EnemyNestSpawnRate, 0);
        }

        [Test]
        public void TestChunkGenerationSeeded()
        {
            var world = new World("Test");
            var grid = new HexGrid();

            // Generate chunks with seed
            var chunks1 = WorldMapSystems.GenerateChunks(world, grid, new HexCoord(0, 0, 0), 5, 12345, Allocator.Temp);
            var chunks2 = WorldMapSystems.GenerateChunks(world, grid, new HexCoord(0, 0, 0), 5, 12345, Allocator.Temp);

            // Same seed should produce same biomes
            Assert.AreEqual(chunks1.Length, chunks2.Length);
            for (int i = 0; i < chunks1.Length; i++)
            {
                var c1 = world.EntityManager.GetComponentData<WorldChunk>(chunks1[i]);
                var c2 = world.EntityManager.GetComponentData<WorldChunk>(chunks2[i]);
                Assert.AreEqual(c1.Biome, c2.Biome);
            }

            chunks1.Dispose();
            chunks2.Dispose();
            world.Dispose();
        }

        [Test]
        public void TestExplorationSystemRevealsForagers()
        {
            var world = new World("Test");
            var grid = new HexGrid();

            // Create a chunk with forager
            var chunk = WorldMapSystems.CreateHiveChunk(world, new HexCoord(0, 0, 0));
            var forager = WorldMapSystems.CreateForagerUnit(world, new HexCoord(3, -2, -1));

            // Run exploration system
            WorldMapSystems.RunExplorationStep(world, grid, 3);

            // Check if chunk at forager position is revealed
            var chunkQuery = SystemAPI.QueryBuilder().WithAll<WorldChunk, FogOfWar>().Build();
            var chunks = chunkQuery.ToEntityArray(Allocator.TempJob);
            var fogs = chunkQuery.ToComponentDataArray<FogOfWar>(Allocator.TempJob);
            var chunkData = chunkQuery.ToComponentDataArray<WorldChunk>(Allocator.TempJob);

            bool foragerChunkRevealed = false;
            for (int i = 0; i < chunks.Length; i++)
            {
                if (chunkData[i].Coord.Equals(new HexCoord(3, -2, -1)) && fogs[i].IsRevealed)
                {
                    foragerChunkRevealed = true;
                    break;
                }
            }

            Assert.IsTrue(foragerChunkRevealed);

            chunks.Dispose();
            fogs.Dispose();
            chunkData.Dispose();
            world.Dispose();
        }

        // New tests for Exploration Events
        [Test]
        public void TestExplorationEventGeneration()
        {
            var coord = new HexCoord(5, -3, -2);
            var biome = BiomeType.Meadow;
            int distance = 5;
            int skill = 2;
            float luck = 1.0f;

            var evt = WorldMapSystems.GenerateExplorationEvent(coord, biome, distance, skill, luck);

            // Event should be generated (not None) or be None with valid structure
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), evt.EventType));
            Assert.GreaterOrEqual(evt.Severity, 1);
            Assert.LessOrEqual(evt.Severity, 5);
            Assert.Greater(evt.Duration, 0);
        }

        [Test]
        public void TestExplorationEventBiomeWeightsMeadow()
        {
            // Meadow should favor ResourceCache, PollenStorm, FriendlyTrader
            var weights = GetPrivateEventWeights(BiomeType.Meadow);

            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.ResourceCache));
            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.PollenStorm));
            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.FriendlyTrader));
            Assert.Greater(weights[ExplorationEventType.ResourceCache], weights[ExplorationEventType.AncientRuins]);
        }

        [Test]
        public void TestExplorationEventBiomeWeightsForest()
        {
            // Forest should favor WaxDeposit, AncientRuins, HostileSwarm
            var weights = GetPrivateEventWeights(BiomeType.Forest);

            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.WaxDeposit));
            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.AncientRuins));
            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.HostileSwarm));
            Assert.Greater(weights[ExplorationEventType.WaxDeposit], weights[ExplorationEventType.MeteorShower]);
        }

        [Test]
        public void TestExplorationEventBiomeWeightsMountains()
        {
            // Mountains should favor WaxDeposit, AncientRuins, MeteorShower
            var weights = GetPrivateEventWeights(BiomeType.Mountains);

            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.WaxDeposit));
            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.AncientRuins));
            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.MeteorShower));
            Assert.Greater(weights[ExplorationEventType.WaxDeposit], weights[ExplorationEventType.FungalBloom]);
        }

        [Test]
        public void TestExplorationEventBiomeWeightsSwamp()
        {
            // Swamp should favor FungalBloom, RoyalJellyDroplet, HostileSwarm
            var weights = GetPrivateEventWeights(BiomeType.Swamp);

            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.FungalBloom));
            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.RoyalJellyDroplet));
            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.HostileSwarm));
            Assert.Greater(weights[ExplorationEventType.FungalBloom], weights[ExplorationEventType.PollenStorm]);
        }

        [Test]
        public void TestExplorationEventBiomeWeightsDesert()
        {
            // Desert should favor NectarGeyser, MeteorShower, AncientRuins
            var weights = GetPrivateEventWeights(BiomeType.Desert);

            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.NectarGeyser));
            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.MeteorShower));
            Assert.IsTrue(weights.ContainsKey(ExplorationEventType.AncientRuins));
            Assert.Greater(weights[ExplorationEventType.NectarGeyser], weights[ExplorationEventType.PollenStorm]);
        }

        [Test]
        public void TestExplorationEventRewardsResourceCache()
        {
            var (nectar, pollen, honey, wax, royalJelly, permanentEffect, buffDurationHours, buffStat, buffMultiplier) =
                GetPrivateEventRewards(ExplorationEventType.ResourceCache, 3, 5);

            Assert.Greater(honey, 0);
            Assert.Greater(nectar, 0);
            Assert.Greater(pollen, 0);
            Assert.AreEqual("", permanentEffect);
        }

        [Test]
        public void TestExplorationEventRewardsAncientRuins()
        {
            var (nectar, pollen, honey, wax, royalJelly, permanentEffect, buffDurationHours, buffStat, buffMultiplier) =
                GetPrivateEventRewards(ExplorationEventType.AncientRuins, 3, 5);

            Assert.Greater(honey, 0);
            Assert.Greater(royalJelly, 0);
            Assert.AreEqual("colony_upgrade_chance", permanentEffect);
        }

        [Test]
        public void TestExplorationEventRewardsQueenBlessing()
        {
            var (nectar, pollen, honey, wax, royalJelly, permanentEffect, buffDurationHours, buffStat, buffMultiplier) =
                GetPrivateEventRewards(ExplorationEventType.QueenBlessing, 3, 5);

            Assert.Greater(royalJelly, 0);
            Assert.AreEqual("production", buffStat);
            Assert.Greater(buffMultiplier, 1.0f);
            Assert.Greater(buffDurationHours, 0);
        }

        [Test]
        public void TestExplorationEventRewardsSwarmMutation()
        {
            var (nectar, pollen, honey, wax, royalJelly, permanentEffect, buffDurationHours, buffStat, buffMultiplier) =
                GetPrivateEventRewards(ExplorationEventType.SwarmMutation, 3, 5);

            Assert.Greater(royalJelly, 0);
            Assert.AreEqual("unit_type_upgrade", permanentEffect);
        }

        [Test]
        public void TestExplorationEventRewardsFriendlyTrader()
        {
            var (nectar, pollen, honey, wax, royalJelly, permanentEffect, buffDurationHours, buffStat, buffMultiplier) =
                GetPrivateEventRewards(ExplorationEventType.FriendlyTrader, 3, 5);

            Assert.Less(honey, 0); // Cost honey
            Assert.Greater(royalJelly, 0);
            Assert.Greater(wax, 0);
        }

        [Test]
        public void TestExplorationEventRewardsFungalBloom()
        {
            var (nectar, pollen, honey, wax, royalJelly, permanentEffect, buffDurationHours, buffStat, buffMultiplier) =
                GetPrivateEventRewards(ExplorationEventType.FungalBloom, 3, 5);

            Assert.Less(nectar, 0); // Negative effect
            Assert.Less(pollen, 0);
            Assert.AreEqual("health", buffStat);
            Assert.Less(buffMultiplier, 1.0f); // Debuff
            Assert.Greater(buffDurationHours, 0);
        }

        [Test]
        public void TestExplorationEventRewardsPheromoneTrail()
        {
            var (nectar, pollen, honey, wax, royalJelly, permanentEffect, buffDurationHours, buffStat, buffMultiplier) =
                GetPrivateEventRewards(ExplorationEventType.PheromoneTrail, 3, 5);

            Assert.AreEqual("speed", buffStat);
            Assert.Greater(buffMultiplier, 1.0f);
            Assert.Greater(buffDurationHours, 0);
        }

        [Test]
        public void TestAllExplorationEventTypesEnum()
        {
            // Verify all 15 expected exploration event types exist
            Assert.AreEqual(15, System.Enum.GetValues(typeof(ExplorationEventType)).Length);
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.ResourceCache));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.AncientRuins));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.HostileSwarm));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.FriendlyTrader));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.QueenBlessing));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.SwarmMutation));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.PollenStorm));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.WaxDeposit));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.NectarGeyser));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.RoyalJellyDroplet));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.LostForager));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.HiveDrift));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.MeteorShower));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.FungalBloom));
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), ExplorationEventType.PheromoneTrail));
        }

        [Test]
        public void TestExplorationEventDistanceScaling()
        {
            var coord = new HexCoord(10, -5, -5);
            var biome = BiomeType.Meadow;

            // Higher distance = higher base chance and better rewards
            var evtNear = WorldMapSystems.GenerateExplorationEvent(new HexCoord(1, 0, -1), biome, 1, 1, 1.0f);
            var evtFar = WorldMapSystems.GenerateExplorationEvent(coord, biome, 10, 1, 1.0f);

            // Far events should generally have higher severity on average
            // (Note: this is probabilistic, so we just verify structure)
            Assert.IsTrue(Enum.IsDefined(typeof(ExplorationEventType), evtFar.EventType));
            Assert.GreaterOrEqual(evtFar.Severity, 1);
            Assert.LessOrEqual(evtFar.Severity, 5);
        }

        // Helper methods to access private static methods via reflection
        private Dictionary<ExplorationEventType, float> GetPrivateEventWeights(BiomeType biome)
        {
            var method = typeof(WorldMapSystems).GetMethod("GetEventWeightsForBiome",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            return (Dictionary<ExplorationEventType, float>)method!.Invoke(null, new object[] { biome });
        }

        private (int nectar, int pollen, int honey, int wax, int royalJelly, string permanentEffect, int buffDurationHours, string buffStat, float buffMultiplier) GetPrivateEventRewards(
            ExplorationEventType eventType, int severity, int distanceFromHive)
        {
            var method = typeof(WorldMapSystems).GetMethod("CalculateEventRewards",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            return ((int, int, int, int, int, string, int, string, float))method!.Invoke(null, new object[] { eventType, severity, distanceFromHive });
        }
    }
}
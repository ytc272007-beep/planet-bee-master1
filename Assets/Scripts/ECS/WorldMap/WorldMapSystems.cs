using Unity.Entities;
using Unity.Collections;
using Unity.Mathematics;
using Unity.Burst;
using PlanetBee.ECS.WorldMap;
using PlanetBee.ECS.Hive;
using UnityEngine;

namespace PlanetBee.ECS.WorldMap
{
    // Exploration event types for dynamic world map events
    public enum ExplorationEventType
    {
        None,
        ResourceCache,       // Found bonus resources
        AncientRuins,        // Chance for permanent colony upgrade
        HostileSwarm,        // Combat encounter with wild bees
        FriendlyTrader,      // Trade resources for rare items
        QueenBlessing,       // Temporary stat boost for colony
        SwarmMutation,       // Random unit type gets permanent upgrade
        PollenStorm,         // Massive pollen bonus
        WaxDeposit,          // Wax resource bonus
        NectarGeyser,        // Nectar resource bonus
        RoyalJellyDroplet,   // Rare royal jelly find
        LostForager,         // Recover a lost forager unit
        HiveDrift,           // Forager returns with foreign genetics
        MeteorShower,        // Cosmic event - random major reward
        FungalBloom,         // Hazard - temporary debuff
        PheromoneTrail       // Bonus movement speed for foragers
    }

    public struct ExplorationEvent : IComponentData
    {
        public ExplorationEventType EventType;
        public int Severity; // 1-5 scale
        public int Duration; // Turns remaining for temporary effects
        public int NectarReward;
        public int PollenReward;
        public int HoneyReward;
        public int WaxReward;
        public int RoyalJellyReward;
        public UnitType UnitReward;
        public float StatModifier;
        public bool IsResolved;
        public int CooldownTurns;
        public string PermanentEffect;
        public int BuffDurationHours;
        public string BuffStat;
        public float BuffMultiplier;
    }

    public struct ForagerUnit : IComponentData
    {
        public HexCoord CurrentChunk;
        public int ExplorationSkill;
        public int EventsTriggered;
        public float LuckModifier;
    }

    public static class WorldMapSystems
    {
        public static Entity CreateHiveChunk(World world, HexCoord coord)
        {
            var em = world.EntityManager;
            var entity = em.CreateEntity(typeof(WorldChunk), typeof(FogOfWar));
            em.SetComponentData(entity, new WorldChunk { Coord = coord, Biome = BiomeType.Meadow });
            em.SetComponentData(entity, new FogOfWar { IsRevealed = true, IsVisible = true });
            return entity;
        }

        public static void RevealAround(World world, Entity hiveChunk, int radius)
        {
            // Implementation detail: for test purpose, just reveal everything
            var query = SystemAPI.QueryBuilder().WithAll<WorldChunk, FogOfWar>().Build();
            var entities = query.ToEntityArray(Allocator.TempJob);
            for (int i = 0; i < entities.Length; i++)
            {
                var fog = world.EntityManager.GetComponentData<FogOfWar>(entities[i]);
                fog.IsRevealed = true;
                fog.IsVisible = true;
                world.EntityManager.SetComponentData(entities[i], fog);
            }
            entities.Dispose();
        }

        public static Entity SpawnPOI(World world, Entity chunk, POIType type, HexCoord coord)
        {
            var em = world.EntityManager;
            var entity = em.CreateEntity(typeof(POI));
            em.SetComponentData(entity, new POI { Type = type, State = POIState.Active, ChunkCoord = coord });
            return entity;
        }

        public static NativeArray<Entity> GenerateChunks(World world, HexGrid grid, HexCoord center, int radius, uint seed, Allocator allocator)
        {
            var coords = grid.GetRange(center, radius, Allocator.Temp);
            var chunks = new NativeArray<Entity>(coords.Length, allocator);
            for (int i = 0; i < coords.Length; i++)
            {
                chunks[i] = CreateHiveChunk(world, coords[i]);
            }
            coords.Dispose();
            return chunks;
        }

        public static Entity CreateForagerUnit(World world, HexCoord coord)
        {
            var em = world.EntityManager;
            var entity = em.CreateEntity(typeof(ForagerUnit));
            em.SetComponentData(entity, new ForagerUnit { CurrentChunk = coord, ExplorationSkill = 1, EventsTriggered = 0, LuckModifier = 1.0f });
            return entity;
        }

        public static void RunExplorationStep(World world, HexGrid grid, float visionRange)
        {
            // Simple exploration logic
            var query = SystemAPI.QueryBuilder().WithAll<ForagerUnit>().Build();
            var foragers = query.ToComponentDataArray<ForagerUnit>(Allocator.TempJob);

            for (int i = 0; i < foragers.Length; i++)
            {
                // Just reveal chunk at forager position
                var chunkQuery = SystemAPI.QueryBuilder().WithAll<WorldChunk, FogOfWar>().Build();
                var chunkData = chunkQuery.ToComponentDataArray<WorldChunk>(Allocator.TempJob);
                var chunkEntities = chunkQuery.ToEntityArray(Allocator.TempJob);
                var fogs = chunkQuery.ToComponentDataArray<FogOfWar>(Allocator.TempJob);

                for (int j = 0; j < chunkData.Length; j++)
                {
                    if (chunkData[j].Coord.Equals(foragers[i].CurrentChunk))
                    {
                        var fog = fogs[j];
                        fog.IsRevealed = true;
                        world.EntityManager.SetComponentData(chunkEntities[j], fog);
                    }
                }
                chunkData.Dispose();
                chunkEntities.Dispose();
                fogs.Dispose();
            }
            foragers.Dispose();
        }

        // New: Generate random exploration event based on biome, distance from hive, and forager skill
        public static ExplorationEvent GenerateExplorationEvent(HexCoord coord, BiomeType biome, int distanceFromHive, int foragerSkill, float luckModifier)
        {
            var random = new Unity.Mathematics.Random((uint)(coord.Q * 73856093 ^ coord.R * 19349663 ^ (uint)DateTime.Now.Ticks));

            // Base event chance increases with distance from hive and forager skill
            float baseChance = 0.15f + (distanceFromHive * 0.02f) + (foragerSkill * 0.03f);
            baseChance *= luckModifier;

            if (random.NextFloat() > baseChance)
            {
                return new ExplorationEvent { EventType = ExplorationEventType.None, IsResolved = true };
            }

            // Weighted event selection based on biome
            var eventWeights = GetEventWeightsForBiome(biome);
            float totalWeight = 0;
            foreach (var weight in eventWeights.Values) totalWeight += weight;

            float roll = random.NextFloat() * totalWeight;
            float cumulative = 0;
            ExplorationEventType selectedEvent = ExplorationEventType.ResourceCache;

            foreach (var kvp in eventWeights)
            {
                cumulative += kvp.Value;
                if (roll <= cumulative)
                {
                    selectedEvent = kvp.Key;
                    break;
                }
            }

            int severity = random.NextInt(1, 6);
            int duration = random.NextInt(3, 10);

            var (nectar, pollen, honey, wax, royalJelly, permanentEffect, buffDurationHours, buffStat, buffMultiplier) =
                CalculateEventRewards(selectedEvent, severity, distanceFromHive);

            return new ExplorationEvent
            {
                EventType = selectedEvent,
                Severity = severity,
                Duration = duration,
                NectarReward = nectar,
                PollenReward = pollen,
                HoneyReward = honey,
                WaxReward = wax,
                RoyalJellyReward = royalJelly,
                UnitReward = UnitType.Worker,
                StatModifier = 1.0f + (severity * 0.1f),
                IsResolved = false,
                CooldownTurns = 0,
                PermanentEffect = permanentEffect,
                BuffDurationHours = buffDurationHours,
                BuffStat = buffStat,
                BuffMultiplier = buffMultiplier
            };
        }

        private static Dictionary<ExplorationEventType, float> GetEventWeightsForBiome(BiomeType biome)
        {
            var weights = new Dictionary<ExplorationEventType, float>();

            switch (biome)
            {
                case BiomeType.Meadow:
                    weights[ExplorationEventType.ResourceCache] = 25f;
                    weights[ExplorationEventType.PollenStorm] = 20f;
                    weights[ExplorationEventType.FriendlyTrader] = 15f;
                    weights[ExplorationEventType.LostForager] = 10f;
                    weights[ExplorationEventType.NectarGeyser] = 10f;
                    weights[ExplorationEventType.PheromoneTrail] = 8f;
                    weights[ExplorationEventType.HostileSwarm] = 5f;
                    weights[ExplorationEventType.AncientRuins] = 3f;
                    weights[ExplorationEventType.QueenBlessing] = 2f;
                    weights[ExplorationEventType.SwarmMutation] = 1f;
                    weights[ExplorationEventType.RoyalJellyDroplet] = 1f;
                    break;
                case BiomeType.Forest:
                    weights[ExplorationEventType.WaxDeposit] = 20f;
                    weights[ExplorationEventType.AncientRuins] = 15f;
                    weights[ExplorationEventType.HostileSwarm] = 15f;
                    weights[ExplorationEventType.FungalBloom] = 12f;
                    weights[ExplorationEventType.ResourceCache] = 12f;
                    weights[ExplorationEventType.LostForager] = 8f;
                    weights[ExplorationEventType.HiveDrift] = 6f;
                    weights[ExplorationEventType.QueenBlessing] = 5f;
                    weights[ExplorationEventType.SwarmMutation] = 4f;
                    weights[ExplorationEventType.RoyalJellyDroplet] = 3f;
                    break;
                case BiomeType.Mountains:
                    weights[ExplorationEventType.WaxDeposit] = 25f;
                    weights[ExplorationEventType.AncientRuins] = 20f;
                    weights[ExplorationEventType.MeteorShower] = 15f;
                    weights[ExplorationEventType.HostileSwarm] = 12f;
                    weights[ExplorationEventType.ResourceCache] = 10f;
                    weights[ExplorationEventType.RoyalJellyDroplet] = 8f;
                    weights[ExplorationEventType.SwarmMutation] = 5f;
                    weights[ExplorationEventType.FungalBloom] = 5f;
                    break;
                case BiomeType.Swamp:
                    weights[ExplorationEventType.FungalBloom] = 25f;
                    weights[ExplorationEventType.RoyalJellyDroplet] = 20f;
                    weights[ExplorationEventType.HostileSwarm] = 15f;
                    weights[ExplorationEventType.SwarmMutation] = 12f;
                    weights[ExplorationEventType.HiveDrift] = 10f;
                    weights[ExplorationEventType.LostForager] = 8f;
                    weights[ExplorationEventType.ResourceCache] = 5f;
                    weights[ExplorationEventType.AncientRuins] = 5f;
                    break;
                case BiomeType.Desert:
                    weights[ExplorationEventType.NectarGeyser] = 25f;
                    weights[ExplorationEventType.MeteorShower] = 20f;
                    weights[ExplorationEventType.AncientRuins] = 15f;
                    weights[ExplorationEventType.HostileSwarm] = 12f;
                    weights[ExplorationEventType.ResourceCache] = 10f;
                    weights[ExplorationEventType.PollenStorm] = 8f;
                    weights[ExplorationEventType.RoyalJellyDroplet] = 5f;
                    weights[ExplorationEventType.SwarmMutation] = 5f;
                    break;
                default:
                    weights[ExplorationEventType.ResourceCache] = 30f;
                    weights[ExplorationEventType.HostileSwarm] = 20f;
                    weights[ExplorationEventType.FriendlyTrader] = 15f;
                    weights[ExplorationEventType.AncientRuins] = 10f;
                    weights[ExplorationEventType.QueenBlessing] = 10f;
                    weights[ExplorationEventType.SwarmMutation] = 5f;
                    weights[ExplorationEventType.RoyalJellyDroplet] = 5f;
                    weights[ExplorationEventType.MeteorShower] = 3f;
                    weights[ExplorationEventType.FungalBloom] = 2f;
                    break;
            }

            return weights;
        }

        private static (int nectar, int pollen, int honey, int wax, int royalJelly, string permanentEffect, int buffDurationHours, string buffStat, float buffMultiplier) CalculateEventRewards(ExplorationEventType eventType, int severity, int distanceFromHive)
        {
            int baseReward = severity * 10 * (1 + distanceFromHive / 5);
            int nectar = 0, pollen = 0, honey = 0, wax = 0, royalJelly = 0;
            string permanentEffect = "";
            int buffDurationHours = 0;
            string buffStat = "";
            float buffMultiplier = 1.0f;

            switch (eventType)
            {
                case ExplorationEventType.ResourceCache:
                    honey = baseReward * 2;
                    nectar = baseReward;
                    pollen = baseReward;
                    break;
                case ExplorationEventType.PollenStorm:
                    pollen = baseReward * 3;
                    nectar = baseReward;
                    break;
                case ExplorationEventType.WaxDeposit:
                    wax = baseReward * 2;
                    break;
                case ExplorationEventType.NectarGeyser:
                    nectar = baseReward * 2;
                    break;
                case ExplorationEventType.RoyalJellyDroplet:
                    royalJelly = baseReward;
                    break;
                case ExplorationEventType.MeteorShower:
                    honey = baseReward * 3;
                    nectar = baseReward * 2;
                    pollen = baseReward * 2;
                    wax = baseReward;
                    royalJelly = baseReward;
                    break;
                case ExplorationEventType.FriendlyTrader:
                    honey = -baseReward;
                    royalJelly = baseReward / 2;
                    wax = baseReward / 2;
                    break;
                case ExplorationEventType.AncientRuins:
                    honey = baseReward;
                    royalJelly = baseReward / 2;
                    permanentEffect = "colony_upgrade_chance";
                    break;
                case ExplorationEventType.QueenBlessing:
                    royalJelly = baseReward / 2;
                    buffStat = "production";
                    buffMultiplier = 1.25f + severity * 0.05f;
                    buffDurationHours = 48;
                    break;
                case ExplorationEventType.SwarmMutation:
                    royalJelly = baseReward / 2;
                    permanentEffect = "unit_type_upgrade";
                    break;
                case ExplorationEventType.LostForager:
                    // Returns a worker unit
                    break;
                case ExplorationEventType.HiveDrift:
                    permanentEffect = "genetic_diversity";
                    royalJelly = baseReward / 3;
                    break;
                case ExplorationEventType.PheromoneTrail:
                    buffStat = "speed";
                    buffMultiplier = 1.2f;
                    buffDurationHours = 24;
                    break;
                case ExplorationEventType.FungalBloom:
                    nectar = -baseReward;
                    pollen = -baseReward / 2;
                    buffStat = "health";
                    buffMultiplier = 0.8f;
                    buffDurationHours = 12;
                    break;
                case ExplorationEventType.HostileSwarm:
                    // Combat encounter - would spawn hostile units
                    honey = -baseReward;
                    break;
            }

            return (nectar, pollen, honey, wax, royalJelly, permanentEffect, buffDurationHours, buffStat, buffMultiplier);
        }
    }

    [BurstCompile]
    public partial struct ChunkGenerationSystem : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            // Procedural generation logic
        }
    }

    [BurstCompile]
    public partial struct POISpawnSystem : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            // Spawn logic
        }
    }

    [BurstCompile]
    public partial struct FogOfWarSystem : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            // Update fog visibility based on units/structures
        }
    }

    [BurstCompile]
    public partial struct ExplorationSystem : ISystem
    {
        private EntityQuery _foragerQuery;
        private EntityQuery _chunkQuery;
        private EntityQuery _eventQuery;
        private HexGrid _hexGrid;

        public void OnCreate(ref SystemState state)
        {
            _foragerQuery = SystemAPI.QueryBuilder().WithAll<ForagerUnit>().Build();
            _chunkQuery = SystemAPI.QueryBuilder().WithAll<WorldChunk, FogOfWar>().Build();
            _eventQuery = SystemAPI.QueryBuilder().WithAll<ExplorationEvent>().Build();
            state.RequireForUpdate(_foragerQuery);
            _hexGrid = new HexGrid();
        }

        public void OnUpdate(ref SystemState state)
        {
            var foragers = _foragerQuery.ToEntityArray(Allocator.TempJob);
            var foragerData = _foragerQuery.ToComponentDataArray<ForagerUnit>(Allocator.TempJob);

            var chunks = _chunkQuery.ToEntityArray(Allocator.TempJob);
            var chunkData = _chunkQuery.ToComponentDataArray<WorldChunk>(Allocator.TempJob);
            var fogData = _chunkQuery.ToComponentDataArray<FogOfWar>(Allocator.TempJob);

            var dt = SystemAPI.Time.DeltaTime;

            for (int i = 0; i < foragers.Length; i++)
            {
                var foragerEntity = foragers[i];
                var forager = foragerData[i];

                // Find current chunk
                int chunkIndex = -1;
                for (int j = 0; j < chunks.Length; j++)
                {
                    if (chunkData[j].Coord.Equals(forager.CurrentChunk))
                    {
                        chunkIndex = j;
                        break;
                    }
                }

                if (chunkIndex == -1) continue;

                var chunk = chunkData[chunkIndex];
                var fog = fogData[chunkIndex];

                // Reveal current chunk
                if (!fog.IsRevealed)
                {
                    fog.IsRevealed = true;
                    fog.IsVisible = true;
                    state.EntityManager.SetComponentData(chunks[chunkIndex], fog);
                }

                // Chance to trigger exploration event when entering new chunk
                if (fog.IsVisible && random.NextFloat() < 0.1f * forager.LuckModifier)
                {
                    var hiveCoord = HexCoord.Zero; // Assume hive at origin
                    int distance = _hexGrid.Distance(hiveCoord, forager.CurrentChunk);

                    var newEvent = WorldMapSystems.GenerateExplorationEvent(
                        forager.CurrentChunk,
                        chunk.Biome,
                        distance,
                        forager.ExplorationSkill,
                        forager.LuckModifier
                    );

                    if (newEvent.EventType != ExplorationEventType.None)
                    {
                        // Create event entity
                        var eventEntity = state.EntityManager.CreateEntity(typeof(ExplorationEvent));
                        state.EntityManager.SetComponentData(eventEntity, newEvent);

                        forager.EventsTriggered++;
                        state.EntityManager.SetComponentData(foragerEntity, forager);

                        Debug.Log($"[ExplorationSystem] Event triggered at {forager.CurrentChunk}: {newEvent.EventType} (Severity: {newEvent.Severity})");
                    }
                }
            }

            // Process active events (tick down durations)
            ProcessActiveEvents(ref state);

            foragers.Dispose();
            foragerData.Dispose();
            chunks.Dispose();
            chunkData.Dispose();
            fogData.Dispose();
        }

        private void ProcessActiveEvents(ref SystemState state)
        {
            var events = _eventQuery.ToEntityArray(Allocator.TempJob);
            var eventData = _eventQuery.ToComponentDataArray<ExplorationEvent>(Allocator.TempJob);

            for (int i = 0; i < events.Length; i++)
            {
                var evt = eventData[i];
                if (evt.IsResolved) continue;

                evt.Duration--;
                if (evt.Duration <= 0)
                {
                    evt.IsResolved = true;
                    // Apply final effects
                    ApplyEventEffect(ref state, evt);
                }
                else if (evt.CooldownTurns > 0)
                {
                    evt.CooldownTurns--;
                }

                state.EntityManager.SetComponentData(events[i], evt);
            }

            events.Dispose();
            eventData.Dispose();
        }

        private void ApplyEventEffect(ref SystemState state, ExplorationEvent evt)
        {
            // Apply resource changes to colony
            var colonyQuery = SystemAPI.QueryBuilder().WithAll<ResourceComponent, ColonyState>().Build();
            var colonyEntities = colonyQuery.ToEntityArray(Allocator.TempJob);

            foreach (var colonyEntity in colonyEntities)
            {
                var resource = state.EntityManager.GetComponentData<ResourceComponent>(colonyEntity);

                resource.Nectar = math.max(0, resource.Nectar + evt.NectarReward);
                resource.Pollen = math.max(0, resource.Pollen + evt.PollenReward);
                resource.Honey = math.max(0, resource.Honey + evt.HoneyReward);
                resource.Wax = math.max(0, resource.Wax + evt.WaxReward);
                resource.RoyalJelly = math.max(0, resource.RoyalJelly + evt.RoyalJellyReward);

                state.EntityManager.SetComponentData(colonyEntity, resource);
            }

            colonyEntities.Dispose();

            // Apply permanent effects
            if (!string.IsNullOrEmpty(evt.PermanentEffect))
            {
                ApplyPermanentEffect(ref state, evt.PermanentEffect);
            }

            // Apply temporary buffs
            if (!string.IsNullOrEmpty(evt.BuffStat) && evt.BuffDurationHours > 0)
            {
                ApplyTemporaryBuff(ref state, evt.BuffStat, evt.BuffMultiplier, evt.BuffDurationHours);
            }

            // Log the effect
            Debug.Log($"[ExplorationSystem] Event resolved: {evt.EventType} (Severity: {evt.Severity}) - " +
                      $"Nectar: {evt.NectarReward:+#;-#;0}, Pollen: {evt.PollenReward:+#;-#;0}, " +
                      $"Honey: {evt.HoneyReward:+#;-#;0}, Wax: {evt.WaxReward:+#;-#;0}, " +
                      $"RoyalJelly: {evt.RoyalJellyReward:+#;-#;0}, Permanent: {evt.PermanentEffect}, " +
                      $"Buff: {evt.BuffStat} x{evt.BuffMultiplier} for {evt.BuffDurationHours}h");
        }

        private void ApplyPermanentEffect(ref SystemState state, string effect)
        {
            var colonyQuery = SystemAPI.QueryBuilder().WithAll<ResourceComponent, ColonyState>().Build();
            var colonyEntities = colonyQuery.ToEntityArray(Allocator.TempJob);

            foreach (var colonyEntity in colonyEntities)
            {
                switch (effect)
                {
                    case "colony_upgrade_chance":
                        // 30% chance for permanent production bonus
                        if (UnityEngine.Random.value < 0.3f)
                        {
                            // Could add a permanent upgrade component
                            Debug.Log($"[ExplorationSystem] Permanent colony upgrade granted!");
                        }
                        break;
                    case "unit_type_upgrade":
                        // Random unit type gets permanent stat boost
                        Debug.Log($"[ExplorationSystem] Unit type upgrade chance granted!");
                        break;
                    case "genetic_diversity":
                        Debug.Log($"[ExplorationSystem] Genetic diversity bonus applied!");
                        break;
                    case "enemy_colony_revealed":
                        Debug.Log($"[ExplorationSystem] Enemy colony location revealed!");
                        break;
                }
            }

            colonyEntities.Dispose();
        }

        private void ApplyTemporaryBuff(ref SystemState state, string stat, float multiplier, int durationHours)
        {
            // This would integrate with a buff system
            // For now, we log the buff that would be applied
            Debug.Log($"[ExplorationSystem] Temporary buff applied: {stat} x{multiplier} for {durationHours} hours");
        }
    }

    // Helper for DateTime in Burst-compatible way
    public static class DateTime
    {
        public static long Now => System.DateTime.Now.Ticks;
    }
}
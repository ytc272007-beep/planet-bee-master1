using Unity.Entities;
using Unity.Mathematics;
using Unity.Collections;

namespace PlanetBee.ECS.Hive
{
    public static class BuildingRegistry
    {
        public static BuildingData GetData(BuildingType type, int level)
        {
            level = math.max(1, level);

            return type switch
            {
                BuildingType.QueenChamber => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 100 * level * level,
                    WaxCost = 50 * level,
                    PollenCost = 0,
                    RoyalJellyCost = 0,
                    BuildTime = 60f * level,
                    PopulationBonus = 50 * level,
                    ProductionRate = 0f,
                    ProducesResource = ResourceType.None,
                    UnlockRequirement = (BuildingType.QueenChamber, level - 1),
                    MaxLevel = 25
                },
                BuildingType.HoneyStorage => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 200 * level,
                    WaxCost = 20 * level,
                    PollenCost = 0,
                    RoyalJellyCost = 0,
                    BuildTime = 30f * level,
                    PopulationBonus = 0,
                    ProductionRate = 10f * level,
                    ProducesResource = ResourceType.Honey,
                    UnlockRequirement = (BuildingType.QueenChamber, 1),
                    MaxLevel = 30
                },
                BuildingType.PollenSilo => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 150 * level,
                    WaxCost = 15 * level,
                    PollenCost = 0,
                    RoyalJellyCost = 0,
                    BuildTime = 30f * level,
                    PopulationBonus = 0,
                    ProductionRate = 5f * level,
                    ProducesResource = ResourceType.Pollen,
                    UnlockRequirement = (BuildingType.QueenChamber, 3),
                    MaxLevel = 20
                },
                BuildingType.WaxGlandery => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 300 * level,
                    WaxCost = 10 * level,
                    PollenCost = 0,
                    RoyalJellyCost = 0,
                    BuildTime = 45f * level,
                    PopulationBonus = 0,
                    ProductionRate = 2f * level,
                    ProducesResource = ResourceType.Wax,
                    UnlockRequirement = (BuildingType.QueenChamber, 4),
                    MaxLevel = 15
                },
                BuildingType.RoyalJellySynthesizer => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 500 * level,
                    WaxCost = 50 * level,
                    PollenCost = 100 * level,
                    RoyalJellyCost = 0,
                    BuildTime = 120f * level,
                    PopulationBonus = 0,
                    ProductionRate = 0.1f * level,
                    ProducesResource = ResourceType.RoyalJelly,
                    UnlockRequirement = (BuildingType.QueenChamber, 8),
                    MaxLevel = 10
                },
                BuildingType.NectarRefinery => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 250 * level,
                    WaxCost = 30 * level,
                    PollenCost = 0,
                    RoyalJellyCost = 0,
                    BuildTime = 60f * level,
                    PopulationBonus = 0,
                    ProductionRate = 8f * level,
                    ProducesResource = ResourceType.Honey,
                    UnlockRequirement = (BuildingType.QueenChamber, 5),
                    MaxLevel = 15
                },
                BuildingType.GuardPost => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 200 * level,
                    WaxCost = 40 * level,
                    PollenCost = 50 * level,
                    RoyalJellyCost = 0,
                    BuildTime = 60f * level,
                    PopulationBonus = 0,
                    ProductionRate = 0f,
                    ProducesResource = ResourceType.None,
                    UnlockRequirement = (BuildingType.QueenChamber, 4),
                    MaxLevel = 20
                },
                BuildingType.StingerBarracks => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 200 * level,
                    WaxCost = 30 * level,
                    PollenCost = 80 * level,
                    RoyalJellyCost = 0,
                    BuildTime = 60f * level,
                    PopulationBonus = 0,
                    ProductionRate = 0f,
                    ProducesResource = ResourceType.None,
                    UnlockRequirement = (BuildingType.QueenChamber, 5),
                    MaxLevel = 20
                },
                BuildingType.WorkerQuarters => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 100 * level,
                    WaxCost = 10 * level,
                    PollenCost = 20 * level,
                    RoyalJellyCost = 0,
                    BuildTime = 30f * level,
                    PopulationBonus = 0,
                    ProductionRate = 0f,
                    ProducesResource = ResourceType.None,
                    UnlockRequirement = (BuildingType.QueenChamber, 1),
                    MaxLevel = 20
                },
                BuildingType.QueenGuardSanctum => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 1000 * level,
                    WaxCost = 200 * level,
                    PollenCost = 500 * level,
                    RoyalJellyCost = 50 * level,
                    BuildTime = 300f * level,
                    PopulationBonus = 0,
                    ProductionRate = 0f,
                    ProducesResource = ResourceType.None,
                    UnlockRequirement = (BuildingType.QueenChamber, 12),
                    MaxLevel = 10
                },
                BuildingType.ScoutTower => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 150 * level,
                    WaxCost = 20 * level,
                    PollenCost = 10 * level,
                    RoyalJellyCost = 0,
                    BuildTime = 45f * level,
                    PopulationBonus = 0,
                    ProductionRate = 0f,
                    ProducesResource = ResourceType.None,
                    UnlockRequirement = (BuildingType.QueenChamber, 3),
                    MaxLevel = 15
                },
                BuildingType.PheromoneRelay => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 300 * level,
                    WaxCost = 50 * level,
                    PollenCost = 0,
                    RoyalJellyCost = 0,
                    BuildTime = 60f * level,
                    PopulationBonus = 0,
                    ProductionRate = 0f,
                    ProducesResource = ResourceType.None,
                    UnlockRequirement = (BuildingType.QueenChamber, 6),
                    MaxLevel = 10
                },
                BuildingType.HiveEntrance => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 200 * level,
                    WaxCost = 100 * level,
                    PollenCost = 0,
                    RoyalJellyCost = 0,
                    BuildTime = 60f * level,
                    PopulationBonus = 0,
                    ProductionRate = 0f,
                    ProducesResource = ResourceType.None,
                    UnlockRequirement = (BuildingType.QueenChamber, 2),
                    MaxLevel = 15
                },
                BuildingType.Nursery => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 200 * level,
                    WaxCost = 20 * level,
                    PollenCost = 50 * level,
                    RoyalJellyCost = 0,
                    BuildTime = 60f * level,
                    PopulationBonus = 10 * level,
                    ProductionRate = 0f,
                    ProducesResource = ResourceType.None,
                    UnlockRequirement = (BuildingType.QueenChamber, 2),
                    MaxLevel = 20
                },
                BuildingType.Archive => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 1000 * level,
                    WaxCost = 100 * level,
                    PollenCost = 500 * level,
                    RoyalJellyCost = 100 * level,
                    BuildTime = 600f * level,
                    PopulationBonus = 0,
                    ProductionRate = 0f,
                    ProducesResource = ResourceType.None,
                    UnlockRequirement = (BuildingType.QueenChamber, 10),
                    MaxLevel = 5
                },
                _ => new BuildingData
                {
                    Type = type,
                    Level = level,
                    HoneyCost = 0,
                    WaxCost = 0,
                    PollenCost = 0,
                    RoyalJellyCost = 0,
                    BuildTime = 0f,
                    PopulationBonus = 0,
                    ProductionRate = 0f,
                    ProducesResource = ResourceType.None,
                    UnlockRequirement = (BuildingType.QueenChamber, 1),
                    MaxLevel = 1
                }
            };
        }

        public static bool CanBuild(BuildingType type, int queenChamberLevel)
        {
            var data = GetData(type, 1);
            return queenChamberLevel >= data.UnlockRequirement.Item2;
        }

        public static int GetMaxPopulation(int queenChamberLevel, int nurseryLevel)
        {
            return queenChamberLevel * 50 + nurseryLevel * 10;
        }
    }

    public struct BuildingData
    {
        public BuildingType Type;
        public int Level;
        public int HoneyCost;
        public int WaxCost;
        public int PollenCost;
        public int RoyalJellyCost;
        public float BuildTime;
        public int PopulationBonus;
        public float ProductionRate;
        public ResourceType ProducesResource;
        public (BuildingType, int) UnlockRequirement;
        public int MaxLevel;
    }

    public enum ResourceType
    {
        None,
        Nectar,
        Honey,
        Pollen,
        Wax,
        RoyalJelly
    }

    [UpdateInGroup(typeof(InitializationSystemGroup))]
    public partial class BuildingSystem : SystemBase
    {
        private EntityQuery _buildingQuery;
        private EntityQuery _colonyQuery;

        protected override void OnCreate()
        {
            _buildingQuery = GetEntityQuery(
                ComponentType.ReadWrite<BuildingComponent>(),
                ComponentType.ReadWrite<ResourceComponent>()
            );

            _colonyQuery = GetEntityQuery(
                ComponentType.ReadWrite<ColonyState>(),
                ComponentType.ReadWrite<ResourceComponent>()
            );

            RequireForUpdate(_buildingQuery);
            RequireForUpdate(_colonyQuery);
        }

        protected override void OnUpdate()
        {
            var deltaTime = SystemAPI.Time.DeltaTime;

            // Process each building for production
            Entities
                .WithAll<BuildingComponent, ResourceComponent>()
                .ForEach((ref BuildingComponent building, ref ResourceComponent resource) =>
                {
                    if (!building.IsActive || building.ConstructionProgress < 1f)
                    {
                        if (building.ConstructionProgress < 1f)
                        {
                            building.ConstructionProgress += deltaTime / BuildingRegistry.GetData(building.BuildingType, building.Level).BuildTime;
                            building.ConstructionProgress = math.min(building.ConstructionProgress, 1f);
                        }
                        return;
                    }

                    var data = BuildingRegistry.GetData(building.BuildingType, building.Level);

                    if (data.ProducesResource != ResourceType.None && data.ProductionRate > 0)
                    {
                        int amount = (int)(data.ProductionRate * deltaTime);
                        if (amount > 0)
                        {
                            AddResource(ref resource, data.ProducesResource, amount);
                        }
                    }
                }).Run();

            // Update colony population cap based on buildings
            Entities
                .WithAll<ColonyState, ResourceComponent>()
                .ForEach((ref ColonyState colony, ref ResourceComponent colonyResource) =>
                {
                    int queenChamberLevel = 0;
                    int nurseryLevel = 0;

                    // Find Queen Chamber and Nursery levels
                    Entities
                        .WithAll<BuildingComponent>()
                        .ForEach((ref BuildingComponent building) =>
                        {
                            if (building.BuildingType == BuildingType.QueenChamber && building.IsActive && building.ConstructionProgress >= 1f)
                            {
                                queenChamberLevel = math.max(queenChamberLevel, building.Level);
                            }
                            else if (building.BuildingType == BuildingType.Nursery && building.IsActive && building.ConstructionProgress >= 1f)
                            {
                                nurseryLevel = math.max(nurseryLevel, building.Level);
                            }
                        }).Run();

                    int maxPopulation = BuildingRegistry.GetMaxPopulation(queenChamberLevel, nurseryLevel);

                    // Cap population
                    if (colony.Population > maxPopulation)
                    {
                        colony.Population = maxPopulation;
                    }
                }).Run();
        }

        private void AddResource(ref ResourceComponent resource, ResourceType type, int amount)
        {
            switch (type)
            {
                case ResourceType.Nectar:
                    resource.Nectar += amount;
                    break;
                case ResourceType.Honey:
                    resource.Honey += amount;
                    break;
                case ResourceType.Pollen:
                    resource.Pollen += amount;
                    break;
                case ResourceType.Wax:
                    resource.Wax += amount;
                    break;
                case ResourceType.RoyalJelly:
                    resource.RoyalJelly += amount;
                    break;
            }
        }
    }
}
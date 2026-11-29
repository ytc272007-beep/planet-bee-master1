using UnityEngine;
using PlanetBee.ECS.WorldMap;

namespace PlanetBee.ECS.WorldMap
{
    [CreateAssetMenu(fileName = "BiomeConfig", menuName = "PlanetBee/BiomeConfig")]
    public class BiomeConfig : ScriptableObject
    {
        public BiomeData[] Biomes;

        public BiomeData GetBiomeData(BiomeType type)
        {
            foreach (var biome in Biomes)
            {
                if (biome.Biome == type)
                    return biome;
            }
            return new BiomeData(); // Default
        }

        private void OnEnable()
        {
            // Initialize with default values if empty
            if (Biomes == null || Biomes.Length == 0)
            {
                Biomes = new BiomeData[]
                {
                    new BiomeData {
                        Biome = BiomeType.Meadow,
                        Temperature = 0.5f,
                        Humidity = 0.5f,
                        Fertility = 0.7f,
                        ResourceWeights = new ResourceWeights { Nectar = 0.8f, Pollen = 0.6f, Water = 0.2f },
                        POISpawnRates = new POISpawnRates { FlowerPatch = 0.5f }
                    },
                    new BiomeData {
                        Biome = BiomeType.Forest,
                        Temperature = 0.4f,
                        Humidity = 0.8f,
                        Fertility = 0.9f,
                        ResourceWeights = new ResourceWeights { Nectar = 0.4f, Pollen = 0.8f, Water = 0.5f },
                        POISpawnRates = new POISpawnRates { AphidFarm = 0.4f }
                    },
                    new BiomeData {
                        Biome = BiomeType.Garden,
                        Temperature = 0.6f,
                        Humidity = 0.6f,
                        Fertility = 1.0f,
                        ResourceWeights = new ResourceWeights { Nectar = 0.9f, Pollen = 0.9f, Water = 0.4f },
                        POISpawnRates = new POISpawnRates { FlowerPatch = 0.8f }
                    },
                    new BiomeData {
                        Biome = BiomeType.Urban,
                        Temperature = 0.5f,
                        Humidity = 0.3f,
                        Fertility = 0.2f,
                        ResourceWeights = new ResourceWeights { Nectar = 0.1f, Pollen = 0.1f, Water = 0.1f },
                        POISpawnRates = new POISpawnRates { HumanStructure = 0.6f }
                    },
                    new BiomeData {
                        Biome = BiomeType.Wasteland,
                        Temperature = 0.8f,
                        Humidity = 0.1f,
                        Fertility = 0.0f,
                        ResourceWeights = new ResourceWeights { Nectar = 0.05f, Pollen = 0.05f, Water = 0.05f },
                        POISpawnRates = new POISpawnRates { EnemyNest = 0.7f }
                    }
                };
            }
        }
    }
}
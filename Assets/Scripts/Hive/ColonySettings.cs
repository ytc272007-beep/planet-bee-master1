using UnityEngine;

namespace PlanetBee.ECS.Hive
{
    [CreateAssetMenu(fileName = "ColonySettings", menuName = "PlanetBee/Colony Settings", order = 1)]
    public class ColonySettings : ScriptableObject
    {
        [Header("Gathering Rates")]
        public float baseNectarGatherRate = 1.0f;
        public float basePollenGatherRate = 0.5f;

        [Header("Conversion Rates")]
        public float honeyConversionEfficiency = 0.5f;
        public float waxProductionEfficiency = 0.1f;
        public float royalJellyProductionEfficiency = 0.05f;

        [Header("Colony Limits")]
        public int maxPopulationCapacity = 1000;
        public float broodDevelopmentTime = 60.0f;
        public float queenEggLayRate = 1.0f;

        [Header("Unit Attributes")]
        public float defaultForagerRange = 50.0f;
        public float defaultNurseEfficiency = 1.0f;
        public float defaultBuilderSpeed = 1.0f;
        public float resourceConsumptionPerUnit = 0.01f;
    }
}
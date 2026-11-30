using System;
using System.Collections.Generic;

// Mirrors backend/src/colony.ts. JsonUtility needs exact field names; extra JSON fields are ignored.
namespace PlanetBee.Network
{
    [Serializable]
    public class ResourceData
    {
        public int nectar;
        public int pollen;
        public int honey;
        public int wax;
        public int royalJelly;
    }

    [Serializable]
    public class RateData
    {
        public float nectar;
        public float pollen;
        public float honey;
        public float wax;
        public float royalJelly;
    }

    [Serializable]
    public class CostData
    {
        public int honey;
        public int pollen;
        public int wax;
        public int royalJelly;
    }

    [Serializable]
    public class BuildingData
    {
        public string id;
        public string type;          // PascalCase = BuildingType enum name = ArtCatalog key
        public int level;
        public int maxLevel;
        public CostData upgradeCost;
        public bool canUpgrade;
        public string blockedReason; // "" when upgrade is allowed
        public string effect;
        public string nextEffect;
    }

    [Serializable]
    public class BuildOptionData
    {
        public string type;
        public CostData cost;
        public int unlockQueenLevel;
        public bool canBuild;
        public string blockedReason;
        public string effect;
    }

    [Serializable]
    public class ColonyData
    {
        public string name;
        public int population;
        public int maxPopulation;
        public int power;
        public int slots;
        public long serverTime;      // ms since epoch
        public ResourceData resources;
        public ResourceData caps;    // 0 = uncapped
        public RateData ratesPerMin;   // net per minute (can be negative or fractional)
        public List<BuildingData> buildings;
        public List<BuildOptionData> buildOptions;
        public string lastUpdated;
    }
}

using Unity.Entities;
using Unity.Mathematics;
using Unity.Collections;

namespace PlanetBee.ECS.WorldMap
{
    /// <summary>
    /// Biome types for world generation
    /// </summary>
    public enum BiomeType : byte
    {
        Meadow = 0,
        Forest = 1,
        Garden = 2,
        Urban = 3,
        Wasteland = 4,
        Mountains = 5,
        Swamp = 6,
        Desert = 7
    }

    /// <summary>
    /// Types of Points of Interest that can spawn in chunks
    /// </summary>
    public enum POIType : byte
    {
        None = 0,
        FlowerPatch = 1,
        AphidFarm = 2,
        EnemyNest = 3,
        HumanStructure = 4,
        WaterSource = 5,
        RareFlower = 6
    }

    /// <summary>
    /// State of a POI
    /// </summary>
    public enum POIState : byte
    {
        Inactive = 0,
        Active = 1,
        Depleted = 2,
        Contested = 3,
        Destroyed = 4
    }

    /// <summary>
    /// World chunk component - represents a hex tile on the world map
    /// </summary>
    public struct WorldChunk : IComponentData
    {
        public HexCoord Coord;
        public BiomeType Biome;
        public ushort NectarAmount;
        public ushort PollenAmount;
        public ushort WaterAmount;
        public byte POICount;
        public byte ThreatLevel;        // 0-255, affects enemy spawn rates
        public byte ExplorationValue;   // How valuable this chunk is for exploration
        public ushort SeedHash;         // For deterministic generation
    }

    /// <summary>
    /// Point of Interest component - attached to entities representing POIs in chunks
    /// </summary>
    public struct POI : IComponentData
    {
        public POIType Type;
        public POIState State;
        public HexCoord ChunkCoord;     // Which chunk this POI belongs to
        public float3 LocalPosition;    // Position within chunk (0-1 range)
        public ushort ResourceAmount;   // Nectar/pollen/other resources available
        public ushort MaxResources;     // Maximum resources this POI can hold
        public float RespawnTimer;      // Time until respawn (if depleted)
        public float RespawnInterval;   // Base respawn interval
        public byte ThreatLevel;        // Enemy threat at this POI
        public Entity OwnerEntity;      // Entity that "owns" or controls this POI
        public uint SpawnTick;          // Game tick when spawned
    }

    /// <summary>
    /// Fog of War component - tracks visibility state of chunks
    /// </summary>
    public struct FogOfWar : IComponentData
    {
        public bool IsExplored;     // Has ever been revealed
        public bool IsRevealed;     // Currently visible (no fog)
        public bool IsVisible;      // Currently in vision range of a unit
        public float LastSeenTime;  // Game time when last visible
        public byte VisionSources;  // Number of units/structures providing vision
    }

    /// <summary>
    /// Biome data for procedural generation - stored in BiomeConfig ScriptableObject
    /// </summary>
    public struct BiomeData
    {
        public BiomeType Biome;
        public float Temperature;        // 0-1
        public float Humidity;           // 0-1
        public float Fertility;          // 0-1
        public ResourceWeights ResourceWeights;
        public POISpawnRates POISpawnRates;
        public EnemyArchetypes EnemyTypes;
    }

    /// <summary>
    /// Resource weights for biome generation
    /// </summary>
    public struct ResourceWeights
    {
        public float Nectar;
        public float Pollen;
        public float Water;
        public float Wax;
        public float RoyalJelly;
    }

    /// <summary>
    /// POI spawn rates per biome (chance per chunk)
    /// </summary>
    public struct POISpawnRates
    {
        public float FlowerPatch;
        public float AphidFarm;
        public float EnemyNest;
        public float HumanStructure;
        public float WaterSource;
        public float RareFlower;
    }

    /// <summary>
    /// Enemy archetypes that can spawn in this biome
    /// </summary>
    public struct EnemyArchetypes
    {
        public FixedString64Bytes PrimaryEnemy;
        public FixedString64Bytes SecondaryEnemy;
        public FixedString64Bytes EliteEnemy;
        public float PrimaryWeight;
        public float SecondaryWeight;
        public float EliteWeight;
    }

    /// <summary>
    /// Component for forager units that explore the map
    /// </summary>
    public struct ForagerUnit : IComponentData
    {
        public HexCoord CurrentChunk;
        public HexCoord TargetChunk;
        public float VisionRange;       // In chunks
        public float MoveSpeed;         // Chunks per second
        public float ExploreTimer;
        public float ExploreInterval;
        public byte ExplorationPriority;
        public int ExplorationSkill;
        public int EventsTriggered;
        public float LuckModifier;
    }

    /// <summary>
    /// Component marking an entity as a hive location
    /// </summary>
    public struct HiveLocation : IComponentData
    {
        public HexCoord ChunkCoord;
        public float3 WorldPosition;
        public int HiveLevel;
        public uint FoundedTick;
    }

    /// <summary>
    /// Chunk generation parameters
    /// </summary>
    public struct ChunkGenerationParams : IComponentData
    {
        public uint WorldSeed;
        public int ChunkRadius;
        public float BiomeNoiseScale;
        public float ResourceNoiseScale;
        public float POINoiseScale;
    }

    /// <summary>
    /// Tag component for chunks that need POI spawning
    /// </summary>
    public struct NeedsPOISpawn : IComponentData { }

    /// <summary>
    /// Tag component for chunks that need fog update
    /// </summary>
    public struct NeedsFogUpdate : IComponentData { }

    /// <summary>
    /// Buffer element for POI entities in a chunk
    /// </summary>
    public struct ChunkPOI : IBufferElementData
    {
        public Entity POIEntity;
        public POIType Type;
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetBee.Art
{
    /// <summary>
    /// Single lookup for all sprites. Keys are strings equal to the enum names
    /// (BuildingType, BiomeType, POIType, resource names), so this asset has no
    /// compile-time dependency on the ECS assemblies. Filled by PlanetBee/Assign Art.
    /// </summary>
    [CreateAssetMenu(fileName = "ArtCatalog", menuName = "PlanetBee/Art Catalog")]
    public class ArtCatalog : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string category;     // e.g. "Buildings", "Terrain", "Icons/Resources", "World/Poi"
            public string id;           // e.g. "QueenChamber"
            public string status;       // ok | variant | extra | decor | unassigned | missing
            public string assignedTo;   // e.g. "BuildingType.QueenChamber"
            public Vector2 pivot;
            public Sprite sprite;       // null when status == missing
        }

        public List<Entry> entries = new List<Entry>();

        /// <summary>Loads Assets/Resources/ArtCatalog.asset (created by PlanetBee/Assign Art).</summary>
        public static ArtCatalog Load() => Resources.Load<ArtCatalog>("ArtCatalog");

        // Used when a key has no art yet (e.g. BiomeType.Urban).
        private static readonly Dictionary<string, string> Fallbacks = new Dictionary<string, string>
        {
            { "Terrain/Urban", "Terrain/Variants/Rocky" },
        };

        private Dictionary<string, Sprite> _lookup;

        private void BuildLookup()
        {
            _lookup = new Dictionary<string, Sprite>();
            foreach (var e in entries)
                if (e.sprite != null) _lookup[e.category + "/" + e.id] = e.sprite;
        }

        public Sprite Get(string category, string id)
        {
            if (_lookup == null) BuildLookup();
            var key = category + "/" + id;
            if (_lookup.TryGetValue(key, out var s)) return s;
            if (Fallbacks.TryGetValue(key, out var fb) && _lookup.TryGetValue(fb, out s)) return s;
            Debug.LogWarning($"[ArtCatalog] No sprite for {key}");
            return null;
        }

        // Pass enum.ToString(): BuildingType.Nursery -> "Nursery"
        public Sprite Building(string buildingType) => Get("Buildings", buildingType);
        public Sprite Biome(string biomeType)       => Get("Terrain", biomeType);
        public Sprite Poi(string poiType)           => Get("World/Poi", poiType);
        public Sprite Resource(string resource)     => Get("Icons/Resources", resource);
        public Sprite UiIcon(string id)             => Get("Icons/UI", id);
        public Sprite Hud(string id)                => Get("UI/Hud", id);

        private void OnValidate() { _lookup = null; }
    }
}

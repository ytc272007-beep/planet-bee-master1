#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using PlanetBee.Art;

namespace PlanetBee.EditorTools
{
    /// <summary>
    /// Menu: PlanetBee/Assign Art. Reads Assets/Art/art_manifest.json, applies sprite import
    /// settings (pivot per entry), and (re)fills Assets/Art/ArtCatalog.asset.
    /// </summary>
    public static class ArtAssigner
    {
        private const string ManifestPath = "Assets/Art/art_manifest.json";
        public const string CatalogPath  = "Assets/Resources/ArtCatalog.asset";

        [Serializable] private class Manifest { public int version; public List<Item> entries; }
        [Serializable] private class Item
        {
            public string id, path, category, status, confidence, assignedTo, source, note;
            public float[] pivot;
        }

        [MenuItem("PlanetBee/Assign Art")]
        public static void Assign()
        {
            if (!File.Exists(ManifestPath)) { Debug.LogError("Missing " + ManifestPath); return; }
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));

            Directory.CreateDirectory("Assets/Resources");
            var catalog = AssetDatabase.LoadAssetAtPath<ArtCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ArtCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.entries.Clear();

            int ok = 0, missing = 0;
            AssetDatabase.Refresh();   // make Unity see the new PNGs first
            foreach (var it in manifest.entries)
            {
                if (string.IsNullOrEmpty(it.path)) { missing++; AddEntry(catalog, it, null); continue; }
                ConfigureImporter(it);
            }

            foreach (var it in manifest.entries)
            {
                if (string.IsNullOrEmpty(it.path)) continue;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(it.path);
                if (sprite == null) Debug.LogWarning("Not imported as Sprite: " + it.path);
                else ok++;
                AddEntry(catalog, it, sprite);
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ArtAssigner] {ok} sprites assigned, {missing} entries have no art yet (see art_manifest.json).");
        }

        private static void AddEntry(ArtCatalog c, Item it, Sprite s)
        {
            c.entries.Add(new ArtCatalog.Entry
            {
                category = it.category, id = it.id, status = it.status, assignedTo = it.assignedTo,
                pivot = it.pivot != null && it.pivot.Length == 2 ? new Vector2(it.pivot[0], it.pivot[1]) : new Vector2(0.5f, 0.5f),
                sprite = s
            });
        }

        private static void ConfigureImporter(Item it)
        {
            var ti = AssetImporter.GetAtPath(it.path) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100f;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);
            if (it.pivot != null && it.pivot.Length == 2)
                ti.spritePivot = new Vector2(it.pivot[0], it.pivot[1]);
            ti.SaveAndReimport();
        }
    }
}
#endif

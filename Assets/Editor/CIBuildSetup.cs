#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PlanetBee.EditorTools
{
    [InitializeOnLoad]
    public static class CIBuildSetup
    {
        const string ScenePath = "Assets/Scenes/Bootstrap.unity";

        static CIBuildSetup()
        {
            RunAll();
            // Editor: also (re)build the catalog once the importer is ready.
            EditorApplication.delayCall += EnsureArt;
        }

        // Assigns art once; re-run manually via PlanetBee/Assign Art after adding PNGs.
        static void EnsureArt()
        {
            try
            {
                var existing = AssetDatabase.LoadAssetAtPath<PlanetBee.Art.ArtCatalog>(ArtAssigner.CatalogPath);
                if (existing != null && existing.entries.Count > 0) return;
                if (!File.Exists("Assets/Art/art_manifest.json")) return;
                ArtAssigner.Assign();
            }
            catch (Exception e)
            {
                Debug.LogError("[CIBuildSetup] Art assign failed: " + e);
            }
        }

        public static void RunAll()
        {
            try
            {
                EnsureScene();
                EnsureArt();
                EnsureAddressables();
                EnsureAndroidSettings();
                AssetDatabase.SaveAssets();
            }
            catch (Exception e)
            {
                Debug.LogError("[CIBuildSetup] " + e);
            }
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(
                    NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("[CIBuildSetup] Created " + ScenePath);
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        static void EnsureAddressables()
        {
            if (AddressableAssetSettingsDefaultObject.SettingsExists)
                return;

            Directory.CreateDirectory(AddressableAssetSettingsDefaultObject.kDefaultConfigFolder);
            var settings = AddressableAssetSettings.Create(
                AddressableAssetSettingsDefaultObject.kDefaultConfigFolder,
                AddressableAssetSettingsDefaultObject.kDefaultConfigAssetName,
                true, true);

            if (settings == null)
            {
                Debug.LogError("[CIBuildSetup] Could not create Addressable Asset Settings.");
                return;
            }

            AddressableAssetSettingsDefaultObject.Settings = settings;
            AssetDatabase.SaveAssets();
            Debug.Log("[CIBuildSetup] Created Addressable Asset Settings.");
        }

        static void EnsureAndroidSettings()
        {
            PlayerSettings.companyName = "PlanetBee";
            PlayerSettings.productName = "PlanetBee";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.planetbee.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            // DEV ONLY: lets the app call http:// servers. Remove once the backend is on https.
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
        }

        // Runs again right before the build, before Addressables' own build step.
        class PreBuild : IPreprocessBuildWithReport
        {
            public int callbackOrder => -1000;
            public void OnPreprocessBuild(BuildReport report) => RunAll();
        }
    }
}
#endif

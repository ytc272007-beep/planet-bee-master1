#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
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
            try
            {
                EnsureScene();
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
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            if (settings == null)
                Debug.LogError("[CIBuildSetup] Could not create Addressable Asset Settings.");
        }

        static void EnsureAndroidSettings()
        {
            PlayerSettings.companyName = "PlanetBee";
            PlayerSettings.productName = "PlanetBee";
            PlayerSettings.SetApplicationIdentifier(
                UnityEditor.Build.NamedBuildTarget.Android, "com.planetbee.game");
            PlayerSettings.SetScriptingBackend(
                UnityEditor.Build.NamedBuildTarget.Android,
                UnityEditor.ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        }
    }
}
#endif

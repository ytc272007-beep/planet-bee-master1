using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using PlanetBee.Network;
using PlanetBee.Cosmetics;

namespace PlanetBee.Monetization
{
    public class AssetManager : MonoBehaviour
    {
        private static AssetManager _instance;
        public static AssetManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("AssetManager");
                    _instance = go.AddComponent<AssetManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        private Dictionary<string, AsyncOperationHandle> _loadedHandles = new Dictionary<string, AsyncOperationHandle>();

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public async Task<T> LoadAssetAsync<T>(string address) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(address))
            {
                Debug.LogError("[AssetManager] Cannot load asset with empty address");
                return null;
            }

            try
            {
                var handle = Addressables.LoadAssetAsync<T>(address);
                await handle.Task;

                if (handle.Status == AsyncOperationStatus.Succeeded)
                {
                    if (!_loadedHandles.ContainsKey(address))
                    {
                        _loadedHandles[address] = handle;
                    }
                    return handle.Result;
                }
                else
                {
                    Debug.LogError($"[AssetManager] Failed to load asset at address: {address}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AssetManager] Exception loading asset {address}: {ex.Message}");
                return null;
            }
        }

        public async Task<GameObject> LoadCosmeticModelAsync(string cosmeticId)
        {
            // Map cosmetic ID to Addressables key
            string address = $"Cosmetics/Models/{cosmeticId}";
            return await LoadAssetAsync<GameObject>(address);
        }

        public async Task<Sprite> LoadCosmeticIconAsync(string cosmeticId)
        {
            string address = $"Cosmetics/Icons/{cosmeticId}";
            return await LoadAssetAsync<Sprite>(address);
        }

        public void ReleaseAsset(string address)
        {
            if (_loadedHandles.TryGetValue(address, out var handle))
            {
                Addressables.Release(handle);
                _loadedHandles.Remove(address);
                Debug.Log($"[AssetManager] Released asset: {address}");
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                foreach (var kvp in _loadedHandles)
                {
                    Addressables.Release(kvp.Value);
                }
                _loadedHandles.Clear();
            }
        }
    }
}

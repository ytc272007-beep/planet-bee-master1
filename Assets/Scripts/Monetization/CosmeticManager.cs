using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace PlanetBee.Monetization
{
    public class CosmeticManager : MonoBehaviour
    {
        private static CosmeticManager _instance;
        public static CosmeticManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("CosmeticManager");
                    _instance = go.AddComponent<CosmeticManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        private HashSet<string> _unlockedCosmetics = new HashSet<string>();
        private Dictionary<string, string> _equippedCosmetics = new Dictionary<string, string>(); // Type -> CosmeticId

        public event Action<string> OnCosmeticUnlocked;
        public event Action<string, string> OnCosmeticEquipped;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            // Default unlocked free cosmetics
            _unlockedCosmetics.Add("summer_badge");
            _unlockedCosmetics.Add("hive_frame");
            _unlockedCosmetics.Add("waggle_emote");
        }

        public void UnlockCosmetic(string cosmeticId)
        {
            if (!string.IsNullOrEmpty(cosmeticId) && _unlockedCosmetics.Add(cosmeticId))
            {
                Debug.Log($"[CosmeticManager] Unlocked cosmetic: {cosmeticId}");
                OnCosmeticUnlocked?.Invoke(cosmeticId);
            }
        }

        public bool IsUnlocked(string cosmeticId)
        {
            return _unlockedCosmetics.Contains(cosmeticId);
        }

        public void EquipCosmetic(string type, string cosmeticId)
        {
            if (!IsUnlocked(cosmeticId))
            {
                Debug.LogWarning($"[CosmeticManager] Cannot equip locked cosmetic: {cosmeticId}");
                return;
            }

            _equippedCosmetics[type] = cosmeticId;
            Debug.Log($"[CosmeticManager] Equipped {cosmeticId} for slot {type}");
            OnCosmeticEquipped?.Invoke(type, cosmeticId);
        }

        public string GetEquippedCosmetic(string type)
        {
            return _equippedCosmetics.TryGetValue(type, out var cosmeticId) ? cosmeticId : null;
        }

        public async Task<bool> SyncWithBackendAsync()
        {
            try
            {
                var networkManager = PlanetBee.Network.NetworkManager.Instance;
                if (!networkManager.IsAuthenticated) return false;

                var response = await networkManager.GetAsync<CosmeticListResponse>("/api/cosmetics");
                if (response != null && response.cosmetics != null)
                {
                    Debug.Log($"[CosmeticManager] Synced {response.cosmetics.Count} cosmetics from backend");
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CosmeticManager] Sync failed: {ex.Message}");
            }
            return false;
        }
    }

    [Serializable]
    public class CosmeticListResponse
    {
        public List<CosmeticItemInfo> cosmetics;
    }

    [Serializable]
    public class CosmeticItemInfo
    {
        public string cosmeticId;
        public string name;
        public string description;
        public string rarity;
        public string type;
        public string iconUrl;
        public string modelUrl;
    }
}

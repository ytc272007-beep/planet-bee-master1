using System;
using System.Collections.Generic;
using UnityEngine;
using PlanetBee.Network;

namespace PlanetBee.Network
{
    public class RaidManager : MonoBehaviour
    {
        private static RaidManager _instance;
        public static RaidManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("RaidManager");
                    _instance = go.AddComponent<RaidManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        [SerializeField] private string _baseUrl = "http://localhost:3000/api";
        private string _jwtToken;

        public string BaseUrl => _baseUrl;
        public string JwtToken => _jwtToken;
        public bool IsAuthenticated => !string.IsNullOrEmpty(_jwtToken);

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

        // Token setting is intentionally internal — use proper auth flow
        internal void SetToken(string token)
        {
            _jwtToken = token;
        }

        public void ClearToken()
        {
            _jwtToken = null;
        }

        // Multiplayer: Async Raids

        public async UnityEngine.AsyncOperation StartRaidAsync(string targetId, Dictionary<string, int> troops)
        {
            if (!IsAuthenticated)
            {
                Debug.LogError("Not authenticated. Call LoginAsync first.");
                return null;
            }

            var request = new UnityWebRequest($"{_baseUrl}/raid/start", "POST");
            var json = JsonUtility.ToJson(new { attackerId = "", targetId = targetId, troops });
            var bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {_jwtToken}");

            await request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"StartRaid failed: {request.error}");
                yield break;
            }

            var response = JsonUtility.FromJson<RaidStartResponse>(request.downloadHandler.text);
            yield return response.operation;
        }

        public async UnityEngine.AsyncOperation GetRaidHistoryAsync(Action<List<RaidHistoryEntry>> callback)
        {
            if (!IsAuthenticated)
            {
                Debug.LogError("Not authenticated.");
                yield break;
            }

            var request = new UnityWebRequest($"{_baseUrl}/raid/history", "GET");
            request.SetRequestHeader("Authorization", $"Bearer {_jwtToken}");
            request.downloadHandler = new DownloadHandlerBuffer();

            await request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"GetRaidHistory failed: {request.error}");
                yield break;
            }

            var response = JsonUtility.FromJson<RaidHistoryResponse>(request.downloadHandler.text);
            callback?.Invoke(response.history);
        }

        // WebSocket subscription for real-time raid updates
        private SocketIOComponent _socket;

        public void SubscribeToRaidUpdates(Action<RaidUpdate> onRaidUpdate, Action<RaidResult> onRaidResult = null)
        {
            if (_socket != null)
            {
                Debug.LogWarning("Already subscribed to raid updates");
                return;
            }

            var go = new GameObject("SocketIO");
            _socket = go.AddComponent<SocketIOComponent>();
            DontDestroyOnLoad(go);

            _socket.On("raid:update", (SocketIOEvent e) =>
            {
                try
                {
                    var data = JsonUtility.FromJson<RaidUpdateJson>(e.data.ToString());
                    onRaidUpdate?.Invoke(new RaidUpdate
                    {
                        RaidId = data.raidId,
                        Type = data.type,
                        Message = data.message
                    });
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to parse raid:update: {ex.Message}");
                }
            });

            _socket.On("raid:result", (SocketIOEvent e) =>
            {
                try
                {
                    var data = JsonUtility.FromJson<RaidResultJson>(e.data.ToString());
                    onRaidResult?.Invoke(new RaidResult
                    {
                        RaidId = data.raidId,
                        Outcome = data.outcome,
                        AttackerCasualties = data.attackerCasualties,
                        DefenderCasualties = data.defenderCasualties,
                        ShieldGained = data.shieldGained
                    });
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to parse raid:result: {ex.Message}");
                }
            });

            _socket.Connect();
        }

        public void UnsubscribeFromRaidUpdates()
        {
            _socket?.Disconnect();
            Destroy(_socket.gameObject);
            _socket = null;
        }
    }

    [Serializable]
    public class RaidStartResponse
    {
        public RaidOperation operation;
    }

    [Serializable]
    public class RaidOperation
    {
        public string raidId;
        public string status;
    }

    [Serializable]
    public class RaidHistoryResponse
    {
        public List<RaidHistoryEntry> history;
    }

    [Serializable]
    public class RaidHistoryEntry
    {
        public string id;
        public string attackerUsername;
        public string defenderUsername;
        public string result;
        public string timestamp;
        public bool shieldGained;
    }

    [Serializable]
    public class RaidUpdateJson
    {
        public string raidId;
        public string type;
        public string message;
    }

    [Serializable]
    public class RaidResultJson
    {
        public string raidId;
        public string outcome;
        public int attackerCasualties;
        public int defenderCasualties;
        public bool shieldGained;
    }

    public struct RaidUpdate
    {
        public string RaidId;
        public string Type;
        public string Message;
    }

    public struct RaidResult
    {
        public string RaidId;
        public string Outcome;
        public int AttackerCasualties;
        public int DefenderCasualties;
        public bool ShieldGained;
    }
}

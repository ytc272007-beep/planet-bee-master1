using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PlanetBee.Network
{
    [Serializable]
    public class AuthResponse
    {
        public string token;
        public string userId;
        public string username;
    }

    [Serializable]
    public class ResourceData
    {
        public int honey;
        public int pollen;
        public int wax;
    }

    [Serializable]
    public class BuildingData
    {
        public string id;
        public string type;
        public int level;
    }

    [Serializable]
    public class ColonyData
    {
        public string name;
        public int population;
        public ResourceData resources;
        public List<BuildingData> buildings;
        public string lastUpdated;
    }

    [Serializable]
    public class ColonyStateResponse
    {
        public string userId;
        public string username;
        public ColonyData colony;
    }

    public class NetworkManager : MonoBehaviour
    {
        private static NetworkManager _instance;
        public static NetworkManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("NetworkManager");
                    _instance = go.AddComponent<NetworkManager>();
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

        public async Task<AuthResponse> LoginAsync(string username, string password)
        {
            var request = new UnityWebRequest($"{_baseUrl}/auth/login", "POST");
            var json = JsonUtility.ToJson(new { username, password });
            var bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            await request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                throw new Exception($"Login failed: {request.error}");
            }

            var response = JsonUtility.FromJson<AuthResponse>(request.downloadHandler.text);
            _jwtToken = response.token;
            return response;
        }

        public async Task<AuthResponse> RegisterAsync(string username, string password)
        {
            var request = new UnityWebRequest($"{_baseUrl}/auth/register", "POST");
            var json = JsonUtility.ToJson(new { username, password });
            var bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            await request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                throw new Exception($"Register failed: {request.error}");
            }

            var response = JsonUtility.FromJson<AuthResponse>(request.downloadHandler.text);
            _jwtToken = response.token;
            return response;
        }

        public async Task<ColonyStateResponse> GetColonyStateAsync()
        {
            if (string.IsNullOrEmpty(_jwtToken))
            {
                throw new InvalidOperationException("Not authenticated. Call LoginAsync first.");
            }

            var request = UnityWebRequest.Get($"{_baseUrl}/colony/state");
            request.SetRequestHeader("Authorization", $"Bearer {_jwtToken}");
            request.downloadHandler = new DownloadHandlerBuffer();

            await request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                if (request.responseCode == 401)
                {
                    _jwtToken = null;
                }
                throw new Exception($"GetColonyState failed: {request.error}");
            }

            return JsonUtility.FromJson<ColonyStateResponse>(request.downloadHandler.text);
        }

        private void SetTokenInternal(string token)
        {
            _jwtToken = token;
        }

        // Token setting is intentionally internal — use LoginAsync/RegisterAsync for proper auth flow.
        // External callers should not inject tokens directly (SECURITY: prevents token tampering).
        internal void SetToken(string token)
        {
            SetTokenInternal(token);
        }

        public void ClearToken()
        {
            _jwtToken = null;
        }
    }
}
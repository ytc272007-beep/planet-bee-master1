using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PlanetBee.Network
{
    public class ApiException : Exception
    {
        public long Status;
        public ApiException(long status, string message) : base(message) { Status = status; }
        public bool IsAuthError => Status == 401 || (Status == 404 && Message == "User not found"); // token expired / server restarted
    }

    [Serializable] internal class ApiError { public string error; }
    [Serializable] internal class BuildRequest { public string type; }
    [Serializable] internal class UpgradeRequest { public string id; }

    /// <summary>Colony endpoints. Reads the server's { "error": "..." } body so the UI can show real reasons.</summary>
    public static class ColonyApi
    {
        public static Task<ColonyStateResponse> GetState() => Send("GET", "/colony/state", null);
        public static Task<ColonyStateResponse> Build(string type) =>
            Send("POST", "/colony/build", JsonUtility.ToJson(new BuildRequest { type = type }));
        public static Task<ColonyStateResponse> Upgrade(string id) =>
            Send("POST", "/colony/upgrade", JsonUtility.ToJson(new UpgradeRequest { id = id }));

        private static async Task<ColonyStateResponse> Send(string method, string path, string json)
        {
            var nm = NetworkManager.Instance;
            using (var req = new UnityWebRequest(nm.BaseUrl + path, method))
            {
                req.downloadHandler = new DownloadHandlerBuffer();
                req.timeout = 15;
                if (json != null)
                {
                    req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                    req.SetRequestHeader("Content-Type", "application/json");
                }
                if (nm.IsAuthenticated) req.SetRequestHeader("Authorization", "Bearer " + nm.JwtToken);

                await req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                    return JsonUtility.FromJson<ColonyStateResponse>(req.downloadHandler.text);

                string msg = req.error;
                try
                {
                    var body = JsonUtility.FromJson<ApiError>(req.downloadHandler.text);
                    if (body != null && !string.IsNullOrEmpty(body.error)) msg = body.error;
                }
                catch { /* body was not JSON */ }
                throw new ApiException(req.responseCode, msg);
            }
        }
    }
}

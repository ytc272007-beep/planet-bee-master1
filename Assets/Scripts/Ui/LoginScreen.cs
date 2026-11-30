using System;
using UnityEngine;
using UnityEngine.UI;
using PlanetBee.Network;

namespace PlanetBee.Ui
{
    public class LoginScreen : MonoBehaviour
    {
        private const string PrefServer = "pb_server";
        private const string PrefUser = "pb_user";

        private GameRoot _root;
        private InputField _server, _user, _pass;
        private Text _status;
        private bool _busy;

        public void Init(GameRoot root, string message)
        {
            _root = root;
            var top = new Vector2(0.5f, 1f);

            var title = UiKit.Label(transform, "Title", "Planet Bee", 104, UiKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(title.rectTransform, top, new Vector2(0, -90), new Vector2(960, 130));

            var hive = UiKit.Pic(transform, "Hive", root.Art != null ? root.Art.Get("World/Hives", "PlayerHive") : null, 1.5f);
            UiKit.Place(hive.rectTransform, top, new Vector2(0, -250), hive.rectTransform.sizeDelta);

            _user = UiKit.Input(transform, "Username", "Username", PlayerPrefs.GetString(PrefUser, ""), false, new Vector2(900, 120));
            UiKit.Place((RectTransform)_user.transform, top, new Vector2(0, -740), new Vector2(900, 120));
            _pass = UiKit.Input(transform, "Password", "Password", "", true, new Vector2(900, 120));
            UiKit.Place((RectTransform)_pass.transform, top, new Vector2(0, -880), new Vector2(900, 120));

            Text t;
            var login = UiKit.TextButton(transform, "Login", "Log in", new Vector2(900, 130), () => Submit(false), out t);
            UiKit.Place(login.rectTransform, top, new Vector2(0, -1040), new Vector2(900, 130));

            var reg = UiKit.TextButton(transform, "Register", "Create account", new Vector2(900, 130), () => Submit(true), out t);
            reg.color = UiKit.Disabled;
            t.color = UiKit.Cream;
            UiKit.Place(reg.rectTransform, top, new Vector2(0, -1190), new Vector2(900, 130));

            _status = UiKit.Label(transform, "Status", message ?? "", 38, UiKit.Warn);
            UiKit.Place(_status.rectTransform, top, new Vector2(0, -1340), new Vector2(900, 120));

            if (root.Art == null)
                _status.text = "Art catalog missing. In Unity run PlanetBee > Assign Art.";

            // Dev field: on a phone "localhost" is the phone itself, so paste your Codespaces / server URL here.
            _server = UiKit.Input(transform, "Server", "Server URL", PlayerPrefs.GetString(PrefServer, "http://localhost:3000"), false, new Vector2(900, 110));
            UiKit.Place((RectTransform)_server.transform, new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(900, 110));
        }

        private async void Submit(bool register)
        {
            if (_busy) return;
            var user = _user.text.Trim();
            var pass = _pass.text;
            if (user.Length == 0 || pass.Length == 0) { SetStatus("Enter a username and password.", true); return; }

            _busy = true;
            SetStatus("Connecting...", false);
            PlayerPrefs.SetString(PrefServer, _server.text.Trim());
            PlayerPrefs.SetString(PrefUser, user);
            NetworkManager.Instance.SetBaseUrl(_server.text);

            try
            {
                if (register) await NetworkManager.Instance.RegisterAsync(user, pass);
                else await NetworkManager.Instance.LoginAsync(user, pass);
                if (this == null) return;
                _root.ShowHive();
            }
            catch (Exception e)
            {
                if (this == null) return;
                SetStatus(Friendly(e.Message), true);
            }
            finally
            {
                _busy = false;
            }
        }

        private void SetStatus(string msg, bool error)
        {
            _status.text = msg;
            _status.color = error ? UiKit.Warn : UiKit.Cream;
        }

        private static string Friendly(string m)
        {
            if (m.Contains("401")) return "Wrong username or password.";
            if (m.Contains("409")) return "That username is taken.";
            if (m.Contains("400")) return "Enter a username and password.";
            if (m.Contains("Cannot") || m.Contains("resolve") || m.Contains("connect") || m.Contains("Timeout"))
                return "Can't reach the server. Check the Server URL below.";
            return m;
        }
    }
}

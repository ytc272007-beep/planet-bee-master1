using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PlanetBee.Art;

namespace PlanetBee.Ui
{
    /// <summary>
    /// Builds camera, EventSystem, 1080x1920 canvas and a safe-area root at runtime, then shows Login.
    /// Starts itself in any scene, so no scene wiring is needed (CI builds an empty Bootstrap scene).
    /// </summary>
    public class GameRoot : MonoBehaviour
    {
        public ArtCatalog Art { get; private set; }
        public RectTransform Safe { get; private set; }

        private GameObject _screen;
        private Rect _lastSafe;
        private Vector2Int _lastSize;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindFirstObjectByType<GameRoot>() == null)
                new GameObject("GameRoot").AddComponent<GameRoot>();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            Art = ArtCatalog.Load();

            if (Camera.main == null)
            {
                var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
                cam.tag = "MainCamera";
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = UiKit.Moss;
            }

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                var module = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
                module.AssignDefaultActions();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;   // portrait: keep width fixed at 1080 units
            canvasGo.transform.SetParent(transform, false);

            var bg = UiKit.NewRect("Background", canvasGo.transform).gameObject.AddComponent<Image>();
            bg.color = UiKit.Moss;
            bg.raycastTarget = false;
            UiKit.Stretch(bg.rectTransform);

            Safe = UiKit.NewRect("SafeArea", canvasGo.transform);
            ApplySafeArea();

            ShowLogin();
        }

        private void Update()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (Screen.safeArea != _lastSafe || size != _lastSize) ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            _lastSafe = Screen.safeArea;
            _lastSize = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width == 0 || Screen.height == 0) return;
            Safe.anchorMin = new Vector2(_lastSafe.xMin / Screen.width, _lastSafe.yMin / Screen.height);
            Safe.anchorMax = new Vector2(_lastSafe.xMax / Screen.width, _lastSafe.yMax / Screen.height);
            Safe.offsetMin = Vector2.zero;
            Safe.offsetMax = Vector2.zero;
        }

        public void ShowLogin(string message = null) => Swap<LoginScreen>("Login").Init(this, message);
        public void ShowHive() => Swap<HiveScreen>("Hive").Init(this);

        private T Swap<T>(string name) where T : Component
        {
            if (_screen != null) Destroy(_screen);
            var rt = UiKit.NewRect(name, Safe);
            UiKit.Stretch(rt);
            _screen = rt.gameObject;
            return _screen.AddComponent<T>();
        }
    }
}

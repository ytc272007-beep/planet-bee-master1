using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PlanetBee.Ui
{
    /// <summary>Tiny uGUI toolkit. Reference canvas is 1080x1920 (match width), so 1dp is about 2.6 units: 48dp = 126 units.</summary>
    public static class UiKit
    {
        // Palette (contrast vs Ink: Cream 15:1, Gold 10:1, Warn 8:1, Muted 7.5:1; Ink on Gold 10:1)
        public static readonly Color Ink      = new Color32(0x1B, 0x12, 0x08, 0xF2); // #1B1208
        public static readonly Color Cream    = new Color32(0xFF, 0xF4, 0xD6, 0xFF); // #FFF4D6
        public static readonly Color Gold     = new Color32(0xF5, 0xB8, 0x2E, 0xFF); // #F5B82E
        public static readonly Color Warn     = new Color32(0xFF, 0x8A, 0x7A, 0xFF); // #FF8A7A
        public static readonly Color Muted    = new Color32(0xB8, 0xAD, 0x94, 0xFF); // #B8AD94
        public static readonly Color Disabled = new Color32(0x4A, 0x3A, 0x20, 0xFF); // #4A3A20
        public static readonly Color Moss     = new Color32(0x28, 0x42, 0x1F, 0xFF); // #28421F
        public static readonly Color Badge    = new Color32(0xD6, 0x28, 0x28, 0xFF); // #D62828

        public const int MinTouch = 126; // 48dp at the 1080 reference width

        private static Font _font;
        public static Font Font
        {
            get
            {
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        private static Sprite _round;
        public static Sprite Round
        {
            get
            {
                if (_round == null) _round = MakeRounded(64, 22);
                return _round;
            }
        }

        // 9-slice rounded rectangle generated at runtime (signed-distance, anti-aliased).
        private static Sprite MakeRounded(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - (half - radius), 0f);
                    float qy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - (half - radius), 0f);
                    float d = Mathf.Sqrt(qx * qx + qy * qy) - radius;
                    byte a = (byte)(Mathf.Clamp01(0.5f - d) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static void Stretch(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
        }

        /// <summary>Anchor and pivot share the same point (e.g. (0.5,0) = bottom-centre). pos is offset from that point.</summary>
        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        /// <summary>Top-left anchored placement: x right, y DOWN from the parent's top-left corner.</summary>
        public static void PlaceTL(RectTransform rt, float x, float y, Vector2 size)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = size;
        }

        public static Image Panel(Transform parent, string name, Color color)
        {
            var img = NewRect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = Round;
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        /// <summary>Art sprite at native size * scale. Non-interactive unless raycast is true.</summary>
        public static Image Pic(Transform parent, string name, Sprite sprite, float scale = 1f, bool raycast = false)
        {
            var img = NewRect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = raycast;
            img.preserveAspect = true;
            if (sprite != null)
                img.rectTransform.sizeDelta = new Vector2(sprite.rect.width, sprite.rect.height) * scale;
            else
                img.color = Color.clear;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var t = NewRect(name, parent).gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Button Clickable(Graphic target, UnityAction onClick)
        {
            target.raycastTarget = true;
            var b = target.gameObject.AddComponent<Button>();
            b.targetGraphic = target;
            var colors = b.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            b.colors = colors;
            b.onClick.AddListener(onClick);
            return b;
        }

        /// <summary>Gold pill button with dark label. Returns the Image so callers can recolour it.</summary>
        public static Image TextButton(Transform parent, string name, string label, Vector2 size, UnityAction onClick, out Text text)
        {
            var img = Panel(parent, name, Gold);
            img.rectTransform.sizeDelta = size;
            text = Label(img.transform, "Label", label, 44, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(text.rectTransform);
            Clickable(img, onClick);
            return img;
        }

        public static InputField Input(Transform parent, string name, string placeholder, string value, bool password, Vector2 size)
        {
            var bg = Panel(parent, name, new Color32(0x3A, 0x2C, 0x18, 0xFF));
            bg.rectTransform.sizeDelta = size;
            var text = Label(bg.transform, "Text", "", 40, Cream, TextAnchor.MiddleLeft);
            Stretch(text.rectTransform, 28, 0, 28, 0);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var ph = Label(bg.transform, "Placeholder", placeholder, 40, Muted, TextAnchor.MiddleLeft, FontStyle.Italic);
            Stretch(ph.rectTransform, 28, 0, 28, 0);
            var field = bg.gameObject.AddComponent<InputField>();
            field.targetGraphic = bg;
            field.textComponent = text;
            field.placeholder = ph;
            field.lineType = InputField.LineType.SingleLine;
            field.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            field.text = value ?? "";
            return field;
        }

        public static string Fmt(int n)
        {
            if (n >= 1000000) return (n / 1000000f).ToString("0.#") + "M";
            if (n >= 10000) return (n / 1000f).ToString("0.#") + "K";
            return n.ToString("N0");
        }

        /// <summary>"RoyalJellySynthesizer" -> "Royal Jelly Synthesizer"</summary>
        public static string Pretty(string pascal)
        {
            if (string.IsNullOrEmpty(pascal)) return "";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < pascal.Length; i++)
            {
                if (i > 0 && char.IsUpper(pascal[i]) && char.IsLower(pascal[i - 1])) sb.Append(' ');
                sb.Append(pascal[i]);
            }
            return sb.ToString();
        }
    }
}

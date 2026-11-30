using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using PlanetBee.Art;
using PlanetBee.Network;

namespace PlanetBee.Ui
{
    /// <summary>
    /// v1 Hive view. Server is authoritative: this screen only renders ColonyData and calls
    /// ColonyApi.Build / Upgrade. Resource numbers tick locally between 30s syncs using the
    /// server's per-minute rates, and re-sync on app focus (that is how offline progress shows up).
    /// </summary>
    public class HiveScreen : MonoBehaviour
    {
        private class SlotView
        {
            public Image building, plus;
            public GameObject labelBox;
            public Text label;
            public GameObject floor;
        }

        private static readonly string[] ResKeys = { "Nectar", "Honey", "Pollen", "Wax", "RoyalJelly" };

        // Assignment order: Queen Chamber in the centre, then the hex ring.
        private static readonly Vector2[] SlotPos =
        {
            new Vector2(0, 0), new Vector2(-330, 210), new Vector2(330, 210),
            new Vector2(-330, -210), new Vector2(330, -210), new Vector2(0, 420), new Vector2(0, -420),
        };

        private const float SyncOk = 30f, SyncRetry = 5f;
        private static readonly Color RowColor = new Color32(0x2E, 0x21, 0x10, 0xFF);

        private GameRoot _root;
        private ArtCatalog Art => _root.Art;

        private ColonyData _c;
        private float _snapAt, _nextSync, _hudTimer;
        private bool _busy;

        private readonly Text[] _resNum = new Text[5];
        private readonly Text[] _resRate = new Text[5];
        private Text _popText, _nameText, _powerText, _badgeText, _toastText;
        private Image _badgeBg;
        private GameObject _toastBox;
        private RectTransform _hive, _navRt, _sheetRoot;
        private SlotView[] _slots;
        private string _openInfoId;
        private bool _buildOpen;
        private Coroutine _toastCo;

        // ---------------------------------------------------------------- setup

        public void Init(GameRoot root)
        {
            _root = root;
            BuildHive();
            BuildHud();
            BuildNav();
            BuildToast();
            Sync();
        }

        private Sprite S(string category, string id) => Art != null ? Art.Get(category, id) : null;

        private void BuildHive()
        {
            _hive = UiKit.NewRect("Hive", transform);
            UiKit.Stretch(_hive, 0, 280, 0, 260);   // between the top HUD and the nav bar

            _slots = new SlotView[SlotPos.Length];
            var order = new List<int>();
            for (int i = 0; i < SlotPos.Length; i++) order.Add(i);
            order.Sort((a, b) => SlotPos[b].y.CompareTo(SlotPos[a].y));   // back (top) to front (bottom)

            var mid = new Vector2(0.5f, 0.5f);
            foreach (int i in order)
            {
                int idx = i;
                var hit = UiKit.NewRect("Slot" + i, _hive).gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                UiKit.Place(hit.rectTransform, mid, SlotPos[i], new Vector2(330, 340));
                UiKit.Clickable(hit, () => OnSlotTapped(idx));

                var v = new SlotView();
                var floor = UiKit.Pic(hit.transform, "Floor", S("Terrain", "Garden"), 2.4f);
                UiKit.Place(floor.rectTransform, mid, new Vector2(0, -50), floor.rectTransform.sizeDelta);
                v.floor = floor.gameObject;

                v.building = UiKit.Pic(hit.transform, "Building", null);
                v.plus = UiKit.Pic(hit.transform, "Plus", S("Icons/UI", "Plus"), 2.4f);
                UiKit.Place(v.plus.rectTransform, mid, new Vector2(0, 10), v.plus.rectTransform.sizeDelta);

                var box = UiKit.Panel(hit.transform, "LabelBox", UiKit.Ink);
                UiKit.Place(box.rectTransform, mid, new Vector2(0, -140), new Vector2(330, 84));
                v.labelBox = box.gameObject;
                v.label = UiKit.Label(box.transform, "T", "", 30, UiKit.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Stretch(v.label.rectTransform, 8, 4, 8, 4);
                v.labelBox.SetActive(false);               // shown by RefreshSlots once data arrives
                v.plus.gameObject.SetActive(false);
                _slots[i] = v;
            }
        }

        private void BuildHud()
        {
            var top = new Vector2(0.5f, 1f);
            var bar = UiKit.Panel(transform, "ResBar", UiKit.Ink);
            UiKit.Place(bar.rectTransform, top, new Vector2(0, -12), new Vector2(1056, 120));
            var left = new Vector2(0f, 0.5f);
            for (int i = 0; i < ResKeys.Length; i++)
            {
                var cell = UiKit.NewRect("Cell" + i, bar.transform);
                UiKit.Place(cell, left, new Vector2(i * 210f + 4f, 0), new Vector2(205, 120));
                var icon = UiKit.Pic(cell, "Icon", S("Icons/Resources", ResKeys[i]), 1.25f);
                UiKit.Place(icon.rectTransform, left, new Vector2(6, 0), icon.rectTransform.sizeDelta);
                _resNum[i] = UiKit.Label(cell, "Num", "0", 36, UiKit.Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiKit.Place(_resNum[i].rectTransform, left, new Vector2(70, 16), new Vector2(132, 44));
                _resRate[i] = UiKit.Label(cell, "Rate", "", 30, UiKit.Muted, TextAnchor.MiddleLeft);
                UiKit.Place(_resRate[i].rectTransform, left, new Vector2(70, -22), new Vector2(132, 36));
            }

            _popText = Chip(new Vector2(0f, 1f), new Vector2(12, -150), new Vector2(330, 90), UiKit.Cream);
            _nameText = Chip(new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(380, 90), UiKit.Gold);
            _powerText = Chip(new Vector2(1f, 1f), new Vector2(-12, -150), new Vector2(330, 90), UiKit.Cream);
        }

        private Text Chip(Vector2 anchor, Vector2 pos, Vector2 size, Color textColor)
        {
            var p = UiKit.Panel(transform, "Chip", UiKit.Ink);
            UiKit.Place(p.rectTransform, anchor, pos, size);
            var t = UiKit.Label(p.transform, "T", "", 36, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch(t.rectTransform, 12, 0, 12, 0);
            return t;
        }

        private void BuildNav()
        {
            var nav = UiKit.Panel(transform, "NavBar", UiKit.Ink);
            _navRt = nav.rectTransform;
            _navRt.anchorMin = new Vector2(0, 0);
            _navRt.anchorMax = new Vector2(1, 0);
            _navRt.pivot = new Vector2(0.5f, 0);
            _navRt.anchoredPosition = Vector2.zero;
            _navRt.sizeDelta = new Vector2(0, 250);

            // HUD art has labels baked in. Only Build gets a live badge (see BuildBadge).
            var build = NavButton("BtnBuild", 0.11f, 1.25f, OpenBuildMenu);
            BuildBadge(build);
            NavButton("NavForage", 0.29f, 1.0f, ComingSoon);
            NavButton("NavArmy", 0.47f, 1.0f, ComingSoon);
            NavButton("NavBag", 0.64f, 1.05f, ComingSoon);
            NavButton("NavExplore", 0.86f, 1.0f, ComingSoon);
        }

        private Image NavButton(string id, float xFrac, float scale, UnityAction onClick)
        {
            var img = UiKit.Pic(_navRt, id, S("UI/Hud", id), scale, true);
            var rt = img.rectTransform;
            var size = rt.sizeDelta;
            rt.anchorMin = new Vector2(xFrac, 0);
            rt.anchorMax = new Vector2(xFrac, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, 40);
            rt.sizeDelta = size;
            UiKit.Clickable(img, onClick);
            return img;
        }

        // BtnBuild.png ships with a baked "3" badge. We draw a live badge over it (top-right of the sprite).
        // If it looks off-centre on device, nudge the (89, 4) offset below.
        private void BuildBadge(Image build)
        {
            _badgeBg = UiKit.Panel(build.transform, "Badge", UiKit.Badge);
            UiKit.PlaceTL(_badgeBg.rectTransform, 89, -4, new Vector2(46, 46));
            _badgeBg.raycastTarget = false;
            _badgeText = UiKit.Label(_badgeBg.transform, "N", "", 28, UiKit.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch(_badgeText.rectTransform);
        }

        private void BuildToast()
        {
            var box = UiKit.Panel(transform, "Toast", UiKit.Ink);
            UiKit.Place(box.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 280), new Vector2(920, 100));
            _toastText = UiKit.Label(box.transform, "T", "", 38, UiKit.Cream);
            UiKit.Stretch(_toastText.rectTransform, 16, 0, 16, 0);
            _toastBox = box.gameObject;
            _toastBox.SetActive(false);
        }

        // ---------------------------------------------------------------- data

        private void Update()
        {
            if (!_busy && Time.unscaledTime >= _nextSync) Sync();
            if (_c == null) return;
            _hudTimer += Time.unscaledDeltaTime;
            if (_hudTimer >= 0.25f) { _hudTimer = 0f; RefreshHud(); }
        }

        private void OnApplicationFocus(bool focus)
        {
            if (focus) _nextSync = 0f;   // coming back from background: fetch offline progress
        }

        private async void Sync()
        {
            if (_busy) return;
            _busy = true;
            float next = SyncRetry;
            try
            {
                var r = await ColonyApi.GetState();
                if (this == null) return;
                ApplyState(r);
                next = SyncOk;
            }
            catch (Exception e)
            {
                if (this == null) return;
                HandleError(e, true);
            }
            finally
            {
                _busy = false;
                _nextSync = Time.unscaledTime + next;
            }
        }

        private async void Act(Func<Task<ColonyStateResponse>> call, string okMessage, bool closeSheet)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                var r = await call();
                if (this == null) return;
                if (closeSheet) CloseSheet();
                ApplyState(r);
                Toast(okMessage);
            }
            catch (Exception e)
            {
                if (this == null) return;
                HandleError(e, false);
            }
            finally
            {
                _busy = false;
            }
        }

        private void HandleError(Exception e, bool quiet)
        {
            if (e is ApiException a && a.IsAuthError)
            {
                NetworkManager.Instance.ClearToken();
                _root.ShowLogin("Session expired. Please log in again.");
                return;
            }
            Toast(quiet ? "Offline. Retrying..." : e.Message);
        }

        private void ApplyState(ColonyStateResponse r)
        {
            if (r == null || r.colony == null) return;
            _c = r.colony;
            if (_c.ratesPerMin == null) _c.ratesPerMin = new RateData();
            if (_c.caps == null) _c.caps = new ResourceData();
            if (_c.resources == null) _c.resources = new ResourceData();
            if (_c.buildings == null) _c.buildings = new List<BuildingData>();
            if (_c.buildOptions == null) _c.buildOptions = new List<BuildOptionData>();
            _snapAt = Time.realtimeSinceStartup;

            RefreshSlots();
            RefreshHud();
            RefreshBadge();
            if (_openInfoId != null) OpenInfo(_openInfoId);
            else if (_buildOpen) OpenBuildMenu();
        }

        private static int Val(ResourceData r, string k)
        {
            switch (k)
            {
                case "Nectar": return r.nectar;
                case "Honey": return r.honey;
                case "Pollen": return r.pollen;
                case "Wax": return r.wax;
                default: return r.royalJelly;
            }
        }

        private static float Rate(RateData r, string k)
        {
            switch (k)
            {
                case "Nectar": return r.nectar;
                case "Honey": return r.honey;
                case "Pollen": return r.pollen;
                case "Wax": return r.wax;
                default: return r.royalJelly;
            }
        }

        private static int CostVal(CostData c, string k)
        {
            if (c == null) return 0;
            switch (k)
            {
                case "Honey": return c.honey;
                case "Pollen": return c.pollen;
                case "Wax": return c.wax;
                case "RoyalJelly": return c.royalJelly;
                default: return 0;
            }
        }

        /// <summary>Snapshot value plus local interpolation, clamped to the cap.</summary>
        private int CurrentVal(string key)
        {
            float mins = (Time.realtimeSinceStartup - _snapAt) / 60f;
            float v = Val(_c.resources, key) + Rate(_c.ratesPerMin, key) * mins;
            int cap = Val(_c.caps, key);
            if (cap > 0) v = Mathf.Min(v, cap);
            return Mathf.Max(0, Mathf.FloorToInt(v));
        }

        // ---------------------------------------------------------------- rendering

        private void RefreshHud()
        {
            for (int i = 0; i < ResKeys.Length; i++)
            {
                string k = ResKeys[i];
                int v = CurrentVal(k);
                int cap = Val(_c.caps, k);
                bool full = cap > 0 && v >= cap;
                _resNum[i].text = full ? "MAX" : UiKit.Fmt(v);
                _resNum[i].color = full ? UiKit.Gold : UiKit.Cream;

                float rate = Rate(_c.ratesPerMin, k);
                _resRate[i].text = Mathf.Abs(rate) < 0.05f ? ""
                    : (rate > 0 ? "+" : "-") + Mathf.Abs(rate).ToString("0.#", CultureInfo.InvariantCulture) + "/m";
            }
            _popText.text = "Pop " + _c.population + "/" + _c.maxPopulation;
            _nameText.text = _c.name;
            _powerText.text = "Power " + UiKit.Fmt(_c.power);
        }

        private void RefreshSlots()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                var v = _slots[i];
                bool unlocked = i < _c.slots;
                bool has = i < _c.buildings.Count;
                v.floor.SetActive(unlocked);
                v.plus.gameObject.SetActive(unlocked && !has);
                v.labelBox.SetActive(has);
                v.building.gameObject.SetActive(has);
                if (!has) continue;

                var b = _c.buildings[i];
                var sprite = S("Buildings", b.type);
                v.building.sprite = sprite;
                v.building.color = sprite != null ? Color.white : Color.clear;
                if (sprite != null)
                    UiKit.Place(v.building.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 25),
                        new Vector2(sprite.rect.width, sprite.rect.height));
                v.label.text = UiKit.Pretty(b.type) + " Lv." + b.level;
            }
        }

        private void RefreshBadge()
        {
            int n = 0;
            foreach (var b in _c.buildings) if (b.canUpgrade) n++;
            foreach (var o in _c.buildOptions) if (o.canBuild) n++;
            _badgeText.text = n > 0 ? n.ToString() : "";
            _badgeBg.color = n > 0 ? UiKit.Badge : new Color32(0x3A, 0x22, 0x10, 0xFF);   // covers the baked "3" either way
        }

        // ---------------------------------------------------------------- input

        private void OnSlotTapped(int i)
        {
            if (_c == null || i >= _c.slots) return;
            if (i < _c.buildings.Count) OpenInfo(_c.buildings[i].id);
            else OpenBuildMenu();
        }

        private void ComingSoon() => Toast("Coming soon");

        private void Toast(string msg)
        {
            _toastText.text = msg;
            _toastBox.SetActive(true);
            _toastBox.transform.SetAsLastSibling();
            if (_toastCo != null) StopCoroutine(_toastCo);
            _toastCo = StartCoroutine(HideToast());
        }

        private IEnumerator HideToast()
        {
            yield return new WaitForSecondsRealtime(2.2f);
            _toastBox.SetActive(false);
        }

        // ---------------------------------------------------------------- sheets

        private RectTransform NewSheet(float height, string title)
        {
            CloseSheet();
            _sheetRoot = UiKit.NewRect("SheetRoot", transform);
            UiKit.Stretch(_sheetRoot);
            var dim = _sheetRoot.gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, 0.5f);
            UiKit.Clickable(dim, CloseSheet);

            var sheet = UiKit.Panel(_sheetRoot, "Sheet", UiKit.Ink);   // raycast on: taps inside do not close
            var rt = sheet.rectTransform;
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, 12);
            rt.sizeDelta = new Vector2(-24, height);

            var close = UiKit.Pic(rt, "Close", S("Icons/UI", "Close"), 2.6f, true);
            var cs = close.rectTransform.sizeDelta;
            UiKit.Place(close.rectTransform, new Vector2(1f, 1f), new Vector2(-24, -24), cs);
            UiKit.Clickable(close, CloseSheet);

            if (!string.IsNullOrEmpty(title))
            {
                var t = UiKit.Label(rt, "Title", title, 56, UiKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiKit.PlaceTL(t.rectTransform, 36, 36, new Vector2(700, 80));
            }
            return rt;
        }

        private void CloseSheet()
        {
            if (_sheetRoot != null) Destroy(_sheetRoot.gameObject);
            _sheetRoot = null;
            _openInfoId = null;
            _buildOpen = false;
        }

        private void OpenInfo(string id)
        {
            var b = _c.buildings.Find(x => x.id == id);
            if (b == null) { CloseSheet(); return; }

            var sheet = NewSheet(880, null);
            _openInfoId = id;

            var icon = UiKit.Pic(sheet, "Icon", S("Buildings", b.type), 0.7f);
            UiKit.PlaceTL(icon.rectTransform, 36, 36, icon.rectTransform.sizeDelta);

            var title = UiKit.Label(sheet, "Title", UiKit.Pretty(b.type) + "  Lv." + b.level, 50, UiKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.PlaceTL(title.rectTransform, 270, 40, new Vector2(620, 70));
            var effect = UiKit.Label(sheet, "Effect", b.effect, 34, UiKit.Cream, TextAnchor.UpperLeft);
            UiKit.PlaceTL(effect.rectTransform, 270, 120, new Vector2(740, 130));

            if (b.level >= b.maxLevel)
            {
                var max = UiKit.Label(sheet, "Max", "Max level reached", 44, UiKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.PlaceTL(max.rectTransform, 36, 500, new Vector2(1008, 80));
                return;
            }

            var next = UiKit.Label(sheet, "Next", "Lv." + (b.level + 1) + ": " + b.nextEffect, 34, UiKit.Muted, TextAnchor.UpperLeft);
            UiKit.PlaceTL(next.rectTransform, 36, 320, new Vector2(1008, 110));
            CostRow(sheet, b.upgradeCost, 36, 450, 36, 1.5f, 330f);

            Text label;
            Image btn;
            if (b.canUpgrade)
            {
                btn = UiKit.TextButton(sheet, "Upgrade", "Upgrade to Lv." + (b.level + 1), new Vector2(900, 140), () =>
                    Act(() => ColonyApi.Upgrade(b.id), UiKit.Pretty(b.type) + " upgraded to Lv." + (b.level + 1), false), out label);
            }
            else
            {
                btn = UiKit.Panel(sheet, "Upgrade", UiKit.Disabled);   // no click handler while blocked
                label = UiKit.Label(btn.transform, "Label", "Upgrade", 44, UiKit.Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Stretch(label.rectTransform);
                var why = UiKit.Label(sheet, "Why", b.blockedReason, 36, UiKit.Warn);
                UiKit.Place(why.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 200), new Vector2(900, 60));
            }
            UiKit.Place(btn.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(900, 140));
        }

        private void OpenBuildMenu()
        {
            if (_c == null) return;
            var sheet = NewSheet(1300, "Build");
            _buildOpen = true;

            var options = new List<BuildOptionData>(_c.buildOptions);
            options.Sort((a, b) =>
            {
                int c = b.canBuild.CompareTo(a.canBuild);
                return c != 0 ? c : a.unlockQueenLevel.CompareTo(b.unlockQueenLevel);
            });

            const float rowH = 230f, gap = 12f;
            var viewport = UiKit.NewRect("Viewport", sheet);
            UiKit.Stretch(viewport, 24, 24, 24, 150);
            var catcher = viewport.gameObject.AddComponent<Image>();   // lets drags start between rows
            catcher.color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = UiKit.NewRect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0, Mathf.Max(1, options.Count) * (rowH + gap));

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            if (options.Count == 0)
            {
                var none = UiKit.Label(content, "None", "Everything is built.", 42, UiKit.Muted);
                UiKit.PlaceTL(none.rectTransform, 0, 40, new Vector2(1008, 80));
            }

            for (int i = 0; i < options.Count; i++)
            {
                var o = options[i];
                var row = UiKit.Panel(content, "Row" + i, RowColor);
                var rr = row.rectTransform;
                rr.anchorMin = new Vector2(0, 1);
                rr.anchorMax = new Vector2(1, 1);
                rr.pivot = new Vector2(0.5f, 1);
                rr.anchoredPosition = new Vector2(0, -i * (rowH + gap));
                rr.sizeDelta = new Vector2(0, rowH);

                var icon = UiKit.Pic(row.transform, "Icon", S("Buildings", o.type), 0.5f);
                UiKit.PlaceTL(icon.rectTransform, 14, 40, icon.rectTransform.sizeDelta);

                var name = UiKit.Label(row.transform, "Name", UiKit.Pretty(o.type), 40, UiKit.Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiKit.PlaceTL(name.rectTransform, 180, 12, new Vector2(600, 52));
                var info = UiKit.Label(row.transform, "Info", o.canBuild ? o.effect : o.blockedReason, 30,
                    o.canBuild ? UiKit.Muted : UiKit.Warn, TextAnchor.UpperLeft);
                UiKit.PlaceTL(info.rectTransform, 180, 66, new Vector2(600, 76));
                CostRow(row.transform, o.cost, 180, 156, 32, 1.1f, 200f);

                string type = o.type;
                Text bl;
                Image bb;
                if (o.canBuild)
                {
                    bb = UiKit.TextButton(row.transform, "Build", "Build", new Vector2(200, 126), () =>
                        Act(() => ColonyApi.Build(type), UiKit.Pretty(type) + " built", true), out bl);
                }
                else
                {
                    bb = UiKit.Panel(row.transform, "Build", UiKit.Disabled);
                    bl = UiKit.Label(bb.transform, "Label", "Build", 44, UiKit.Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                    UiKit.Stretch(bl.rectTransform);
                }
                UiKit.Place(bb.rectTransform, new Vector2(1f, 0.5f), new Vector2(-16, 0), new Vector2(200, 126));
            }
        }

        /// <summary>Icons + amounts. Short resources are Warn-coloured AND carry a "(-N)" text cue (not colour-only).</summary>
        private void CostRow(Transform parent, CostData cost, float x, float y, int fontSize, float iconScale, float stride)
        {
            float cx = x;
            foreach (var key in ResKeys)
            {
                int need = CostVal(cost, key);
                if (need <= 0) continue;

                var icon = UiKit.Pic(parent, "C_" + key, S("Icons/Resources", key), iconScale);
                var isz = icon.rectTransform.sizeDelta;
                UiKit.PlaceTL(icon.rectTransform, cx, y, isz);

                int lack = need - CurrentVal(key);
                string text = UiKit.Fmt(need) + (lack > 0 ? " (-" + UiKit.Fmt(lack) + ")" : "");
                var lbl = UiKit.Label(parent, "T_" + key, text, fontSize, lack > 0 ? UiKit.Warn : UiKit.Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
                float h = Mathf.Max(isz.y, fontSize + 14);
                UiKit.PlaceTL(lbl.rectTransform, cx + isz.x + 8, y - (h - isz.y) * 0.5f, new Vector2(stride - isz.x - 16, h));
                cx += stride;
            }
        }
    }
}

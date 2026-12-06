using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium.EditorTools
{
    /// <summary>
    /// Membangun UI Orbitarium (uGUI + TextMeshPro) secara idempoten: objek UI lama dihapus lalu dibuat ulang
    /// (hanya objek "OrbitariumCanvas" milik Orbitarium). Referensi 1920×1080, landscape.
    /// </summary>
    public static class OrbitariumUIBuilder
    {
        private static readonly Color Panel = new Color(0.04f, 0.07f, 0.18f, 0.78f);
        private static readonly Color ButtonBg = new Color(0.10f, 0.15f, 0.32f, 0.92f);
        private static readonly Color Accent = new Color(1.0f, 0.78f, 0.25f, 1f);

        private static Sprite rounded, knob, background;
        private static TMP_FontAsset font;

        public static void Build(SimulationClock clock, OrbitCameraController controller, IList<PlanetBody> planets,
            IList<SatelliteBody> satellites, GraphicsTierManager graphics, System.Text.StringBuilder log)
        {
            rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            font = TMP_Settings.defaultFontAsset;

            var scene = SceneManager.GetActiveScene();
            foreach (var g in scene.GetRootGameObjects())
                if (g.name == "OrbitariumCanvas") Object.DestroyImmediate(g);

            EnsureEventSystem(scene, log);

            var canvasGo = new GameObject("OrbitariumCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // ---- Atas: tanggal (kiri), judul fokus (tengah), Lihat Semua (kanan) ----
            var dateBox = Box(canvasGo.transform, "Tanggal", new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -26), new Vector2(430, 84), Panel);
            var dateText = Label(dateBox, "Text", "3 Desember 2026", 40, TextAlignmentOptions.Center, Color.white);

            var title = Label(canvasGo.transform, "JudulFokus", "Tata Surya", 64, TextAlignmentOptions.Center, Color.white);
            var trt = title.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1); trt.pivot = new Vector2(0.5f, 1);
            trt.anchoredPosition = new Vector2(0, -20); trt.sizeDelta = new Vector2(900, 100);
            title.fontStyle = FontStyles.Bold;
            title.enableAutoSizing = true; title.fontSizeMin = 34; title.fontSizeMax = 64;   // judul panjang tidak meluber
            trt.sizeDelta = new Vector2(980, 100);
            title.outlineWidth = 0.18f; title.outlineColor = new Color32(0, 0, 0, 200);

            var overview = MakeButton(canvasGo.transform, "TombolLihatSemua", "Lihat Semua", 38, Accent, new Color(0.15f, 0.1f, 0f, 1f));
            Place(overview.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -26), new Vector2(330, 84));

            // ---- Bawah: baris tombol benda langit + baris kontrol waktu ----
            var bottom = Box(canvasGo.transform, "PanelBawah", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 250), Panel);
            var brt = (RectTransform)bottom;
            brt.pivot = new Vector2(0.5f, 0);
            brt.offsetMin = new Vector2(20, 16); brt.offsetMax = new Vector2(-20, 266);

            var row = new GameObject("BarisBenda", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            row.SetParent(bottom, false);
            row.anchorMin = new Vector2(0, 1); row.anchorMax = new Vector2(1, 1); row.pivot = new Vector2(0.5f, 1);
            row.offsetMin = new Vector2(16, -142); row.offsetMax = new Vector2(-16, -12);
            var hl = row.GetComponent<HorizontalLayoutGroup>();
            hl.spacing = 12; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            var focusButtons = new List<OrbitariumUI.FocusButton>();
            focusButtons.Add(new OrbitariumUI.FocusButton { button = BodyButton(row, "Matahari", new Color(1f, 0.82f, 0.35f)), planet = null });
            foreach (var p in planets)
                focusButtons.Add(new OrbitariumUI.FocusButton { button = BodyButton(row, p.Data.displayName, p.Data.orbitColor), planet = p });

            var pause = MakeButton(bottom, "TombolJeda", "JEDA", 40, Accent, new Color(0.15f, 0.1f, 0f, 1f));
            Place(pause.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 14), new Vector2(260, 84));
            var pauseLabel = pause.GetComponentInChildren<TMP_Text>();

            var slider = MakeSlider(bottom);
            var srt = (RectTransform)slider.transform;
            srt.anchorMin = new Vector2(0, 0); srt.anchorMax = new Vector2(1, 0); srt.pivot = new Vector2(0, 0);
            srt.offsetMin = new Vector2(310, 36); srt.offsetMax = new Vector2(-560, 76);

            var speedBox = Box(bottom, "KecepatanTeks", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 14), new Vector2(520, 84), ButtonBg);
            ((RectTransform)speedBox).pivot = new Vector2(1, 0);
            var speedLabel = Label(speedBox, "Text", "1 detik = 10 hari", 38, TextAlignmentOptions.Center, Color.white);

            // Menu grafis (kiri atas, di bawah tanggal): Otomatis → Rendah → Sedang → Tinggi.
            var gfx = MakeButton(canvasGo.transform, "TombolGrafis", "Grafis: Otomatis", 28, ButtonBg, Color.white);
            Place(gfx.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -122), new Vector2(430, 64));
            var gfxLabel = gfx.GetComponentInChildren<TMP_Text>();
            gfxLabel.fontStyle = FontStyles.Normal;

            // Baris satelit (kontekstual): muncul di atas panel bawah saat sebuah planet/satelitnya difokus.
            var moonRow = new GameObject("BarisSatelit", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            moonRow.SetParent(canvasGo.transform, false);
            moonRow.anchorMin = moonRow.anchorMax = new Vector2(0.5f, 0); moonRow.pivot = new Vector2(0.5f, 0);
            moonRow.anchoredPosition = new Vector2(0, 282); moonRow.sizeDelta = new Vector2(900, 86);
            var mhl = moonRow.GetComponent<HorizontalLayoutGroup>();
            mhl.spacing = 14; mhl.childAlignment = TextAnchor.MiddleCenter;
            mhl.childControlWidth = false; mhl.childControlHeight = true; mhl.childForceExpandWidth = false; mhl.childForceExpandHeight = true;
            var moonButtons = new List<OrbitariumUI.MoonButton>();
            var sorted = new List<SatelliteBody>(satellites);
            sorted.Sort((a, b) => a.Data.order.CompareTo(b.Data.order));
            foreach (var s in sorted)
            {
                var b = MoonButton(moonRow, s.Data.displayName, s.Data.orbitColor);
                moonButtons.Add(new OrbitariumUI.MoonButton { button = b, satellite = s });
            }
            moonRow.gameObject.SetActive(false);

            // Baris komet (kontekstual): muncul saat komet difokus.
            PlanetBody cometBody = null;
            foreach (var p in planets) if (p.Data.kind == BodyKind.Comet) cometBody = p;
            RectTransform cometRow = null; Button jump = null, now = null;
            if (cometBody != null)
            {
                cometRow = new GameObject("BarisKomet", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
                cometRow.SetParent(canvasGo.transform, false);
                cometRow.anchorMin = cometRow.anchorMax = new Vector2(0.5f, 0); cometRow.pivot = new Vector2(0.5f, 0);
                cometRow.anchoredPosition = new Vector2(0, 282); cometRow.sizeDelta = new Vector2(1100, 86);
                var chl = cometRow.GetComponent<HorizontalLayoutGroup>();
                chl.spacing = 18; chl.childAlignment = TextAnchor.MiddleCenter;
                chl.childControlWidth = false; chl.childControlHeight = true; chl.childForceExpandWidth = false; chl.childForceExpandHeight = true;
                jump = MakeButton(cometRow, "TombolKometLompat", "Lompat ke 2061 (dekat Matahari)", 30, Accent, new Color(0.15f, 0.1f, 0f, 1f));
                ((RectTransform)jump.transform).sizeDelta = new Vector2(560, 80);
                now = MakeButton(cometRow, "TombolKometHariIni", "Kembali ke hari ini", 30, new Color(0.12f, 0.18f, 0.36f, 0.95f), Color.white);
                ((RectTransform)now.transform).sizeDelta = new Vector2(380, 80);
                cometRow.gameObject.SetActive(false);
            }

            var ui = canvasGo.AddComponent<OrbitariumUI>();
            ui.Configure(clock, controller, pause, pauseLabel, slider, speedLabel, dateText, title, overview, focusButtons);
            ui.ConfigureGraphics(graphics, gfx, gfxLabel);
            ui.ConfigureMoons(moonRow, moonButtons);
            ui.ConfigureComet(cometRow, cometBody, jump, now);
            log.AppendLine("UI dibuat: OrbitariumCanvas (" + focusButtons.Count + " tombol benda)");
        }

        private static void EnsureEventSystem(Scene scene, System.Text.StringBuilder log)
        {
            foreach (var g in scene.GetRootGameObjects())
                if (g.GetComponent<EventSystem>() != null)
                {
                    if (g.GetComponent<InputSystemUIInputModule>() == null) g.AddComponent<InputSystemUIInputModule>();
                    return;
                }
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            log.AppendLine("EventSystem dibuat (Input System UI module)");
        }

        private static Transform Box(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = rounded; img.type = Image.Type.Sliced; img.color = color; img.pixelsPerUnitMultiplier = 0.35f;
            Place(go.transform, anchorMin, anchorMax, pos, size);
            return go.transform;
        }

        private static void Place(Transform t, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var rt = (RectTransform)t;
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = anchorMin;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        private static TextMeshProUGUI Label(Transform parent, string name, string text, float size, TextAlignmentOptions align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text; t.fontSize = size; t.alignment = align; t.color = color;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            var rt = t.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return t;
        }

        private static Button MakeButton(Transform parent, string name, string text, float size, Color bg, Color fg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = rounded; img.type = Image.Type.Sliced; img.color = bg; img.pixelsPerUnitMultiplier = 0.35f;
            var b = go.GetComponent<Button>();
            var colors = b.colors; colors.pressedColor = new Color(0.8f, 0.8f, 0.8f); colors.highlightedColor = new Color(1f, 1f, 1f); b.colors = colors;
            var l = Label(go.transform, "Text", text, size, TextAlignmentOptions.Center, fg);
            l.fontStyle = FontStyles.Bold;
            return b;
        }

        private static Button BodyButton(Transform parent, string name, Color color)
        {
            var b = MakeButton(parent, "Tombol" + name, "", 30, ButtonBg, Color.white);
            var dot = new GameObject("Titik", typeof(RectTransform), typeof(Image));
            dot.transform.SetParent(b.transform, false);
            var di = dot.GetComponent<Image>(); di.sprite = knob; di.color = color; di.raycastTarget = false;
            var drt = (RectTransform)dot.transform;
            drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 1); drt.pivot = new Vector2(0.5f, 1);
            drt.anchoredPosition = new Vector2(0, -12); drt.sizeDelta = new Vector2(52, 52);
            var label = b.GetComponentInChildren<TMP_Text>();
            label.text = name; label.fontSize = 30; label.enableAutoSizing = true; label.fontSizeMin = 18; label.fontSizeMax = 30;
            var lrt = label.rectTransform; lrt.offsetMin = new Vector2(6, 6); lrt.offsetMax = new Vector2(-6, -66);
            return b;
        }

        /// <summary>Tombol satelit: titik warna di kiri + nama.</summary>
        private static Button MoonButton(Transform parent, string name, Color color)
        {
            var b = MakeButton(parent, "TombolSatelit" + name, name, 30, new Color(0.12f, 0.18f, 0.36f, 0.95f), Color.white);
            ((RectTransform)b.transform).sizeDelta = new Vector2(250, 80);
            var dot = new GameObject("Titik", typeof(RectTransform), typeof(Image));
            dot.transform.SetParent(b.transform, false);
            var di = dot.GetComponent<Image>(); di.sprite = knob; di.color = color; di.raycastTarget = false;
            var drt = (RectTransform)dot.transform;
            drt.anchorMin = drt.anchorMax = new Vector2(0, 0.5f); drt.pivot = new Vector2(0, 0.5f);
            drt.anchoredPosition = new Vector2(16, 0); drt.sizeDelta = new Vector2(36, 36);
            var label = b.GetComponentInChildren<TMP_Text>();
            var lrt = label.rectTransform; lrt.offsetMin = new Vector2(58, 4); lrt.offsetMax = new Vector2(-8, -4);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return b;
        }

        private static Slider MakeSlider(Transform parent)
        {
            var go = DefaultControls.CreateSlider(new DefaultControls.Resources { standard = rounded, background = background, knob = knob });
            go.name = "SliderKecepatan";
            go.transform.SetParent(parent, false);
            var s = go.GetComponent<Slider>();
            var bg = go.transform.Find("Background").GetComponent<Image>(); bg.color = new Color(1f, 1f, 1f, 0.25f);
            var fill = go.transform.Find("Fill Area/Fill").GetComponent<Image>(); fill.color = Accent;
            var handle = go.transform.Find("Handle Slide Area/Handle");
            handle.GetComponent<Image>().color = Color.white;
            ((RectTransform)handle).sizeDelta = new Vector2(56, 0);
            return s;
        }
    }
}

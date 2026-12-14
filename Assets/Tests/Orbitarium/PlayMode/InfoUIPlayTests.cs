#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium.Tests
{
    /// <summary>UI 2D Orbitarium: navigasi, header, satelit, trivia, dan semua teks muat di areanya.</summary>
    public class InfoUIPlayTests
    {
        private const string ScenePath = "Assets/Scenes/Orbitarium (testing).unity";
        private OrbitariumInfoUI ui;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            ui = Object.FindAnyObjectByType<OrbitariumInfoUI>();
            var view = Object.FindAnyObjectByType<OrbitariumView>();
            ui.ShowBody("Earth");
            do yield return null; while (view.IsMoving);
        }

        private static T Find<T>(string name) where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include).First(c => c.name == name);

        /// <summary>Klik lewat raycast UI sungguhan, seperti jari pengguna.</summary>
        private static bool Tap(Component target)
        {
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            ((RectTransform)target.transform).GetWorldCorners(corners);
            var data = new PointerEventData(EventSystem.current) { position = (corners[0] + corners[2]) * 0.5f };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            if (hits.Count == 0) return false;
            var handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
            if (handler == null || !handler.transform.IsChildOf(target.transform)) return false;
            return ExecuteEvents.Execute(handler, data, ExecuteEvents.pointerClickHandler);
        }

        private readonly List<string> misfits = new List<string>();

        /// <summary>Catat teks yang keluar dari areanya (semua dikumpulkan dulu, baru dilaporkan).</summary>
        private void CheckFits(TMP_Text t, string context)
        {
            t.ForceMeshUpdate();
            Rect r = t.rectTransform.rect;
            Bounds b = t.textBounds;
            if (b.size.x > r.width + 1f || b.size.y > r.height + 1f)
                misfits.Add($"{context} [{t.name}] {b.size.x:0}x{b.size.y:0} > {r.width:0}x{r.height:0}, huruf {t.fontSize:0.0}: {t.text.Replace('\n', '/')}");
        }

        [UnityTest]
        public IEnumerator NextAndBack_FollowDistanceFromSun()
        {
            var order = new[] { "Sun", "Mercury", "Venus", "Earth", "Mars", "Ceres", "Jupiter", "Saturn", "Uranus", "Neptune", "Pluto", "Halley" };
            CollectionAssert.AreEqual(order, ui.Bodies.Select(b => b.bodyId));
            ui.ShowBody("Sun");
            var next = Find<Button>("Next");
            foreach (var id in order.Skip(1).Append("Sun"))
            {
                Assert.IsTrue(Tap(next));
                Assert.AreEqual(id, ui.Current.bodyId);
                yield return null;
            }
            Assert.IsTrue(Tap(Find<Button>("Back")));
            Assert.AreEqual("Halley", ui.Current.bodyId);
            Assert.AreEqual("Komet Halley", Find<TMP_Text>("planet_title").text);
        }

        [UnityTest]
        public IEnumerator SatelliteTab_IsDisabledWithoutSatellites()
        {
            var tab = Find<HeaderTab>("Tombol Satelit");
            foreach (var body in ui.Bodies)
            {
                ui.ShowBody(body.bodyId);
                ui.ShowTab(OrbitariumInfoUI.Tab.Information);
                yield return null;
                bool expected = body.satellites.Count > 0;
                Tap(tab);
                Assert.AreEqual(expected, ui.CurrentTab == OrbitariumInfoUI.Tab.Satellites, body.bodyId);
                if (!expected) Assert.AreEqual("Tidak ada", Find<InfoCard>("Kartu Jumlah satelit").Value.text);
            }
            // Pindah dari planet bersatelit ke yang tidak punya: kembali ke informasi.
            ui.ShowBody("Earth");
            ui.ShowTab(OrbitariumInfoUI.Tab.Satellites);
            ui.ShowBody("Venus");
            Assert.AreEqual(OrbitariumInfoUI.Tab.Information, ui.CurrentTab);
        }

        [UnityTest]
        public IEnumerator SatelliteButtons_AreCenteredInsideArea_AndSendEvents()
        {
            string satellite = null, returned = null;
            ui.SatelliteSelected += id => satellite = id;
            var area = (RectTransform)Find<RectTransform>("posisi list planet");
            foreach (var body in ui.Bodies.Where(b => b.HasSatellites))
            {
                ui.ShowBody(body.bodyId);
                ui.ShowTab(OrbitariumInfoUI.Tab.Satellites);
                yield return null;
                var buttons = Object.FindObjectsByType<SatelliteButton>(FindObjectsInactive.Exclude).OrderBy(b => b.Rect.anchoredPosition.x).ToArray();
                Assert.AreEqual(body.satellites.Count, buttons.Length, body.bodyId);
                Assert.AreEqual(0f, buttons.Average(b => b.Rect.anchoredPosition.x), 0.01f, body.bodyId + ": tidak di tengah");
                float half = buttons[0].Rect.rect.width * buttons[0].Rect.localScale.x * 0.5f;
                Assert.LessOrEqual(buttons.Last().Rect.anchoredPosition.x + half, area.rect.width * 0.5f, body.bodyId + ": keluar area");
                for (int i = 0; i < buttons.Length; i++)
                {
                    Assert.IsTrue(Tap(buttons[i]), body.bodyId);
                    Assert.AreEqual(body.satellites[i].satelliteId, satellite);
                    Assert.AreEqual(body.satellites[i].displayName, Find<TMP_Text>("satelit_name").text);
                    Assert.IsNotNull(body.satellites[i].portrait);
                    Assert.IsNotNull(body.satellites[i].photo);
                }
                ui.BodySelected += OnBody;
                Assert.IsTrue(Tap(Find<HeaderTab>("Tombol Informasi")));
                ui.BodySelected -= OnBody;
                Assert.AreEqual(body.bodyId, returned, "kamera harus kembali ke objek induk");
            }
            void OnBody(string id) => returned = id;
        }

        [UnityTest]
        public IEnumerator Trivia_FiftyPerBody_NoRepeatUntilAllShown()
        {
            var refresh = Find<Button>("Tombol_refresh");
            foreach (var body in ui.Bodies)
            {
                Assert.AreEqual(50, body.trivia.Count, body.bodyId);
                Assert.IsTrue(body.trivia.All(t => !string.IsNullOrWhiteSpace(t.source)), body.bodyId + ": trivia tanpa sumber");
                ui.ShowBody(body.bodyId);
                ui.ShowTab(OrbitariumInfoUI.Tab.Trivia);
                yield return null;
                var seen = new HashSet<string> { ui.CurrentTrivia };
                for (int i = 1; i < 50; i++) { Assert.IsTrue(Tap(refresh)); seen.Add(ui.CurrentTrivia); }
                Assert.AreEqual(50, seen.Count, body.bodyId);
            }
        }

        [UnityTest]
        public IEnumerator HeaderHighlight_SlidesSmoothlyToPressedTab()
        {
            var highlight = Object.FindAnyObjectByType<HeaderHighlight>();
            HeaderTab information = Find<HeaderTab>("Tombol Informasi"), trivia = Find<HeaderTab>("Tombol Tahukah Kamu");
            float start = information.transform.localPosition.x, end = trivia.transform.localPosition.x;
            float restWidth = highlight.Width;
            Assert.AreEqual(start, highlight.Center, 0.5f);

            Assert.IsTrue(Tap(trivia));
            Assert.AreEqual(start, highlight.Center, 0.5f, "tidak boleh langsung melompat");
            float previous = highlight.Center, widest = restWidth;
            int between = 0;
            while (highlight.IsMoving)
            {
                yield return null;
                Assert.GreaterOrEqual(highlight.Center, previous - 0.01f, "tidak boleh mundur");
                previous = highlight.Center;
                widest = Mathf.Max(widest, highlight.Width);
                if (highlight.Center > start + 1f && highlight.Center < end - 1f) between++;
            }
            Assert.Greater(between, 2, "harus ada posisi di antara kedua tombol");
            Assert.Greater(widest, restWidth + 10f, "harus memanjang saat bergerak");
            Assert.AreEqual(end, highlight.Center, 0.5f);
            Assert.AreEqual(restWidth, highlight.Width, 0.5f);

            // Ditekan lagi di tengah jalan: berbalik dari posisi saat itu, bukan melompat.
            Assert.IsTrue(Tap(information));
            yield return new WaitForSecondsRealtime(highlight.Duration * 0.5f);
            float middle = highlight.Center;
            Assert.IsTrue(Tap(trivia));
            Assert.AreEqual(middle, highlight.Center, 0.5f);
            yield return new WaitForSecondsRealtime(highlight.Duration + 0.1f);
            Assert.AreEqual(end, highlight.Center, 0.5f);
        }

        /// <summary>Bintang dan lingkaran efek judul selalu di tepi nama, tidak di tengah huruf, dan tidak tertarik.</summary>
        [UnityTest]
        public IEnumerator TitleGlow_FollowsNameLength_WithoutDistortingLenses()
        {
            var glow = Object.FindAnyObjectByType<TitleGlow>();
            var title = Find<TMP_Text>("planet_title");
            foreach (var body in ui.Bodies)
            {
                ui.ShowBody(body.bodyId);
                yield return null;
                float half = title.textBounds.size.x * 0.5f;
                const float star = 322f, circle = 71f;   // pusat bintang dan lingkaran di gambar
                Assert.GreaterOrEqual(glow.PositionOf(star), half, body.title + ": bintang di dalam nama");
                Assert.LessOrEqual(glow.PositionOf(circle), -half, body.title + ": lingkaran di dalam nama");
                if (glow.Extra > 0f) Assert.AreEqual(121f - 108f, glow.PositionOf(star) - half, 1f, body.title + ": jarak bintang seperti Bumi");
                Assert.AreEqual(80f, glow.PositionOf(360f) - glow.PositionOf(280f), 0.1f, body.title + ": bintang tertarik");
                Assert.AreEqual(70f, glow.PositionOf(100f) - glow.PositionOf(30f), 0.1f, body.title + ": lingkaran tertarik");
            }
        }

        /// <summary>Teks untuk anak SD: kalimat pendek, tanpa mitologi, tanpa istilah berat.</summary>
        [UnityTest]
        public IEnumerator Texts_AreSimpleEnoughForChildren()
        {
            yield return null;
            var hard = new System.Text.RegularExpressions.Regex(
                @"\b(dewa|dewi|mitologi|Romawi|Yunani|hidrogen|helium|metana|amonia|nitrogen|karbon|massa|poros|sumbu|persen|wahana|atmosfer|miliar)\b",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            var problems = new List<string>();
            foreach (var body in ui.Bodies)
            {
                var texts = body.trivia.Select(t => t.text).Concat(body.satellites.Select(s => s.description)).Append(body.moonsDescription);
                foreach (var text in texts.Where(t => !string.IsNullOrEmpty(t)))
                {
                    if (hard.IsMatch(text)) problems.Add(body.bodyId + " istilah berat: " + text);
                    if (text.Split('.', '!', '?').Any(s => s.Split(' ', System.StringSplitOptions.RemoveEmptyEntries).Length > 14))
                        problems.Add(body.bodyId + " kalimat terlalu panjang: " + text);
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [UnityTest]
        public IEnumerator ButtonStates_AreEasyToTellApart()
        {
            var satellites = Find<HeaderTab>("Tombol Satelit");
            ui.ShowBody("Venus");
            yield return null;
            Assert.AreEqual(0.65f, satellites.Background.color.a, 0.051f, "tombol yang tidak bisa diklik harus 60-70%");
            Assert.AreEqual(satellites.Background.color.a, satellites.Icon.color.a, 0.001f);
            Assert.AreEqual(satellites.Icon.color, satellites.Label.color);

            ui.ShowBody("Jupiter");
            ui.ShowTab(OrbitariumInfoUI.Tab.Satellites);
            yield return null;
            Assert.IsTrue(satellites.IsActive);
            Assert.IsFalse(Find<HeaderTab>("Tombol Informasi").IsActive);
            foreach (var n in new[] { "Ikon", "Tulisan" })
                Assert.AreEqual(Color.black, Find<Image>("Tombol Satelit " + n).color, "tombol kuning: ikon dan tulisan hitam");
            Assert.AreEqual(Color.white, satellites.Background.color);
            Assert.AreEqual(Color.white, Find<HeaderTab>("Tombol Informasi").Icon.color);

            var buttons = Object.FindObjectsByType<SatelliteButton>(FindObjectsInactive.Exclude);
            foreach (var pressed in buttons)
            {
                Assert.IsTrue(Tap(pressed));
                foreach (var b in buttons)
                {
                    Assert.AreEqual(b == pressed, b.IsSelected);
                    Assert.AreEqual(b == pressed ? 1f : 0.65f, b.Opacity, 0.051f);
                }
            }
        }

        [UnityTest]
        public IEnumerator TextBoxes_StayInsideTheirPanels()
        {
            ui.ShowBody("Jupiter");
            ui.ShowTab(OrbitariumInfoUI.Tab.Satellites);
            yield return null;
            foreach (var n in new[] { "satelit_desc_name", "satelit_desc_text", "jumlah_satelit_khusus", "Jumlah satelit_desc" }) AssertInside(n, "BG_popup_trivia");
            foreach (var n in new[] { "satelit_name", "satelit_desc" }) AssertInside(n, "BG_popup_trivia2");
            ui.ShowTab(OrbitariumInfoUI.Tab.Trivia);
            yield return null;
            foreach (var n in new[] { "planet_trivia", "Tombol_refresh" }) AssertInside(n, "BG_trivia");
        }

        private static void AssertInside(string child, string panel)
        {
            var c = new Vector3[4];
            var p = new Vector3[4];
            Find<RectTransform>(child).GetWorldCorners(c);
            Find<RectTransform>(panel).GetWorldCorners(p);
            Assert.IsTrue(c[0].x >= p[0].x && c[0].y >= p[0].y && c[2].x <= p[2].x && c[2].y <= p[2].y,
                $"{child} {c[0]}..{c[2]} keluar dari {panel} {p[0]}..{p[2]}");
        }

        [UnityTest]
        public IEnumerator AllTexts_FitTheirAreas()
        {
            var trivia = Find<TMP_Text>("planet_trivia");
            float smallestValue = float.MaxValue, smallestName = float.MaxValue;
            foreach (var body in ui.Bodies)
            {
                ui.ShowBody(body.bodyId);
                ui.ShowTab(OrbitariumInfoUI.Tab.Information);
                yield return null;
                CheckFits(Find<TMP_Text>("planet_title"), body.bodyId);
                CheckFits(Find<TMP_Text>("planet_desc"), body.bodyId);
                foreach (var card in Object.FindObjectsByType<InfoCard>(FindObjectsInactive.Exclude))
                {
                    CheckFits(card.Value, body.bodyId + " " + card.name);
                    smallestValue = Mathf.Min(smallestValue, card.Value.fontSize);
                }

                if (body.HasSatellites)
                {
                    ui.ShowTab(OrbitariumInfoUI.Tab.Satellites);
                    yield return null;
                    foreach (var n in new[] { "satelit_desc_name", "satelit_desc_text", "jumlah_satelit_khusus" }) CheckFits(Find<TMP_Text>(n), body.bodyId);
                    foreach (var b in Object.FindObjectsByType<SatelliteButton>(FindObjectsInactive.Exclude))
                    {
                        Tap(b);
                        CheckFits(b.NameText, body.bodyId);
                        smallestName = Mathf.Min(smallestName, b.NameText.fontSize);
                        CheckFits(Find<TMP_Text>("satelit_name"), body.bodyId);
                        CheckFits(Find<TMP_Text>("satelit_desc"), body.bodyId);
                    }
                }

                ui.ShowTab(OrbitariumInfoUI.Tab.Trivia);
                foreach (var t in body.trivia) { trivia.text = t.text; CheckFits(trivia, body.bodyId + " trivia"); }
            }
            Assert.IsEmpty(misfits, misfits.Count + " teks keluar dari area:\n" + string.Join("\n", misfits));
            Debug.Log($"[InfoUI] huruf terkecil: isi kartu {smallestValue:0.0}, nama satelit {smallestName:0.0}");
        }
    }
}
#endif

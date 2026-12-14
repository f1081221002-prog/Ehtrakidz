#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Ethrakidz.Orbitarium.Tests
{
    /// <summary>Mode AR di scene asli dengan ruangan buatan (<see cref="ArRoomSource"/>); webcam tidak dinyalakan.</summary>
    public class ArModePlayTests
    {
        private const string ScenePath = "Assets/Scenes/Orbitarium (testing).unity";
        private ArMode ar;
        private ArRoomSource room;
        private OrbitariumView view;
        private OrbitCameraController controller;
        private Camera cam;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            for (int i = 0; i < 5; i++) yield return null;
            ar = Object.FindAnyObjectByType<ArMode>();
            view = Object.FindAnyObjectByType<OrbitariumView>();
            controller = Object.FindAnyObjectByType<OrbitCameraController>();
            cam = controller.GetComponent<Camera>();
            room = ar.gameObject.AddComponent<ArRoomSource>();
            ar.Source = room;
        }

        private static Rect ScreenRect(Component c)
        {
            var corners = new Vector3[4];
            ((RectTransform)c.transform).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static bool Tap(Component target)
        {
            Canvas.ForceUpdateCanvases();
            var data = new PointerEventData(EventSystem.current) { position = ScreenRect(target).center };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            if (hits.Count == 0) return false;
            var handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
            return handler != null && handler.transform.IsChildOf(target.transform) && ExecuteEvents.Execute(handler, data, ExecuteEvents.pointerClickHandler);
        }

        private IEnumerator OpenAr(string id)
        {
            var info = Object.FindAnyObjectByType<OrbitariumInfoUI>();
            info.ShowBody(id);
            yield return new WaitForSecondsRealtime(2f);
            Assert.IsTrue(Tap(ar.OpenButton), "tombol AR tidak bisa diketuk");
            for (int i = 0; i < 6; i++) yield return null;
        }

        private static float3x3 Turn(float yaw, float pitch) => math.mul(float3x3.RotateY(math.radians(yaw)), float3x3.RotateX(math.radians(pitch)));

        /// <summary>Letak titik ruangan di layar (0..1), dihitung dari gambar kamera, tidak lewat kamera Unity.</summary>
        private Vector2 Expected(float3 point)
        {
            float3 q = math.mul(math.transpose(room.R), point - room.C);
            float aspect = Screen.width / (float)Screen.height;
            float tan = math.min(60f / room.Focal, 80f / room.Focal / aspect);
            return new Vector2(0.5f + 0.5f * q.x / q.z / (tan * aspect), 0.5f - 0.5f * q.y / q.z / tan);
        }

        private Vector2 Shown() => cam.WorldToViewportPoint(controller.Target.position);

        private IEnumerator Rest()
        {
            for (int i = 0; i < 25; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Floating_StaysInPlace_WhenPhoneTurns([Values("Earth", "Saturn")] string id)
        {
            yield return OpenAr(id);
            Assert.IsTrue(ar.IsOpen && ar.IsTracking);
            Assert.AreEqual(ArAnchorMode.Floating, ar.Mode);
            Assert.Less((Shown() - new Vector2(0.5f, 0.5f)).magnitude, 0.01f, "mulai di tengah layar");
            float3 anchor = new float3(0, -1, 1.3f);
            for (float a = 0f; a < 40f; a += 1.2f)
            {
                room.R = Turn(a, a * 0.2f);
                yield return null;
            }
            yield return Rest();
            float back = 14f;
            Assert.IsTrue(ar.IsTracking, "jejak hilang saat menoleh");
            for (float a = 39.6f; a > back; a -= 1.2f)
            {
                room.R = Turn(a, a * 0.2f);
                yield return null;
            }
            room.R = Turn(back, back * 0.2f);
            yield return Rest();
            float error = (Shown() - Expected(anchor)).magnitude;
            Debug.Log($"[AR] melayang {id}: tampil {Shown():F3}, seharusnya {Expected(anchor):F3}, selisih {error:P2}");
            Assert.Less(error, 0.015f);
            Assert.Greater(Mathf.Abs(Shown().x - 0.5f), 0.1f, "objek harus bergeser di layar saat HP menoleh");
        }

        [UnityTest]
        public IEnumerator Surface_PlaceByTap_ThenWalkAround()
        {
            yield return OpenAr("Earth");
            room.R = Turn(0f, -35f);
            Assert.IsTrue(Tap(ar.SurfaceButton));
            Assert.IsTrue(ar.IsWaitingForTap);
            Assert.That(ar.Hint, Does.Contain("ketuk"));
            yield return Rest();
            Assert.IsTrue(ar.PlaceOnSurface(new Vector2(Screen.width, Screen.height) * 0.5f));
            Assert.AreEqual(ArAnchorMode.Surface, ar.Mode);
            Assert.AreEqual("", ar.Hint);

            float distance = 1f / math.tan(math.radians(35f));
            var spot = new float3(0, 0, distance);
            Vector3 firstOffset = cam.transform.position - controller.Target.position;
            float lift = controller.TargetRadius / controller.TargetExtent * ar.Radius * 1.15f;
            lift = math.max(lift, ar.Radius * 0.6f);
            for (float a = 0f; a <= 60f; a += 1f)
            {
                room.C = new float3(math.sin(math.radians(a)) * -distance, -1f, distance - math.cos(math.radians(a)) * distance);
                room.R = Turn(a, -35f);
                yield return null;
            }
            yield return Rest();
            Assert.IsTrue(ar.IsTracking, "jejak hilang saat berkeliling");
            var want = Expected(spot - new float3(0, lift, 0));
            float error = (Shown() - want).magnitude;
            Vector3 offset = cam.transform.position - controller.Target.position;
            firstOffset.y = offset.y = 0f;
            float walked = Vector3.Angle(firstOffset, offset);
            Debug.Log($"[AR] lantai: tampil {Shown():F3}, seharusnya {want:F3}, selisih {error:P2}; keliling 60 derajat terbaca {walked:F1}");
            Assert.Less(error, 0.015f);
            Assert.AreEqual(60f, walked, 1.5f, "sisi Bumi yang terlihat harus ikut berganti");
        }

        [UnityTest]
        public IEnumerator Back_RestoresNormalView()
        {
            float fov = cam.fieldOfView;
            var clear = cam.clearFlags;
            yield return OpenAr("Saturn");
            var extras = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include).First(t => t.name == "Kontrol Tambahan").gameObject;
            var panel = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include).First(t => t.name == "Informasi panel").gameObject;
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsFalse(extras.activeInHierarchy);
            Assert.IsFalse(panel.activeInHierarchy);
            Assert.IsFalse(controller.enabled);
            Assert.AreEqual(CameraClearFlags.SolidColor, cam.clearFlags);

            Assert.IsTrue(Tap(view.BackButton));
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsFalse(ar.IsOpen);
            Assert.IsFalse(room.IsOpened, "kamera HP harus mati setelah keluar");
            Assert.IsTrue(view.IsBodyOpen, "kembali ke halaman informasi objek yang sama");
            Assert.IsTrue(panel.activeInHierarchy && extras.activeInHierarchy && controller.enabled);
            Assert.AreEqual(fov, cam.fieldOfView, 0.01f);
            Assert.AreEqual(clear, cam.clearFlags);
        }

        [UnityTest]
        public IEnumerator Hints_PlainPlace_AndCameraProblem()
        {
            room.Blank = true;
            yield return OpenAr("Mars");
            Assert.That(ar.Hint, Does.Contain("polos"));
            Assert.Less((Shown() - new Vector2(0.5f, 0.5f)).magnitude, 0.01f, "objek tetap tampil di tengah");
            room.Blank = false;
            yield return Rest();
            Assert.AreEqual("", ar.Hint);
            Assert.IsTrue(ar.IsTracking);
            room.Message = "Kamera tidak ditemukan di HP ini.";
            yield return null; yield return null;
            Assert.AreEqual(room.Message, ar.Hint);
        }

        [UnityTest]
        public IEnumerator AllTexts_FitTheirBoxes_AndButtonsDoNotOverlap()
        {
            yield return OpenAr("Earth");
            Assert.IsTrue(Tap(ar.SurfaceButton));
            yield return null;
            foreach (var t in GameObject.Find("Panel AR").GetComponentsInChildren<TMPro.TMP_Text>())
            {
                t.ForceMeshUpdate();
                Assert.AreEqual(1, t.textInfo.lineCount, t.text);
                Assert.Less(t.preferredWidth, t.rectTransform.rect.width, t.text);
            }
            var buttons = Object.FindObjectsByType<UnityEngine.UI.Button>().Where(b => b.isActiveAndEnabled && b.GetComponentInParent<CanvasGroup>()?.alpha != 0f).ToArray();
            Assert.GreaterOrEqual(buttons.Length, 8, "Kembali, 4 tombol waktu, 3 tombol AR");
            foreach (var a in new[] { ar.FloatingButton, ar.SurfaceButton, ar.ResetButton })
                foreach (var b in buttons)
                    if (a != b) Assert.IsFalse(ScreenRect(a).Overlaps(ScreenRect(b)), a.name + " menimpa " + b.name);
        }
    }
}
#endif

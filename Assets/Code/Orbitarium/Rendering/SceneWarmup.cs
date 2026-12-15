using System.Collections.Generic;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Pemanasan 3D di balik layar pemuatan: setiap pasangan mesh + material (Matahari, planet, cincin, awan, komet, asteroid,
    /// garis orbit; termasuk yang sedang tersembunyi) digambar sekali oleh kamera utama. Shader-nya dikompilasi dan teksturnya
    /// masuk GPU di sini, bukan saat benda itu pertama kali dilihat. Kamera dan benda asli tidak digeser.
    /// </summary>
    public static class SceneWarmup
    {
        public static IEnumerator<float> Run(TierContentApplier content)
        {
            var cam = Camera.main;
            if (cam == null) yield break;
            var seen = new HashSet<(Mesh, Material)>();
            var list = new List<MeshRenderer>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                var filter = r.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null && r.sharedMaterial != null && seen.Add((filter.sharedMesh, r.sharedMaterial))) list.Add(r);
            }

            int perFrame = 1, done = 0;
            while (done < list.Count)
            {
                for (int i = 0; i < perFrame && done < list.Count; i++) Draw(list[done++], cam);
                yield return 0.8f * done / list.Count;
                // HP yang sanggup menggambar lebih banyak sekaligus; yang berat tetap satu per satu supaya bar bergerak.
                perFrame = Time.unscaledDeltaTime < 0.04f ? Mathf.Min(perFrame + 1, 6) : 1;
            }

            while (content != null && content.HighResLoading) yield return 0.85f;
            if (content != null)
                foreach (var r in content.HighResRenderers)
                {
                    if (r != null) Draw(r, cam);
                    yield return 0.95f;
                }
            yield return 1f;
        }

        private static void Draw(MeshRenderer r, Camera cam)
        {
            var filter = r.GetComponent<MeshFilter>();
            if (filter.sharedMesh == null) return;
            Vector3 at = cam.transform.position + cam.transform.forward * Mathf.Max(5f, cam.nearClipPlane * 4f);
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            var p = new RenderParams(r.sharedMaterial)
            {
                camera = cam,
                layer = r.gameObject.layer,
                matProps = block,
                shadowCastingMode = r.shadowCastingMode,
                receiveShadows = r.receiveShadows,
                worldBounds = new Bounds(at, Vector3.one),   // selalu dianggap terlihat, walau shader menghitung letaknya sendiri
            };
            Graphics.RenderMesh(p, filter.sharedMesh, 0, Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * 0.05f));
        }
    }
}

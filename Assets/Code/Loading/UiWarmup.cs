using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Loading
{
    /// <summary>
    /// Menggambar setiap pasangan tekstur + material UI di scene satu kali, termasuk panel yang masih tersembunyi (soal, skor,
    /// kartu info). Gambarnya kecil dan tertutup latar layar pemuatan, jadi tekstur dan shader-nya sudah siap sebelum panelnya dibuka.
    /// </summary>
    public static class UiWarmup
    {
        private const int PerFrame = 6;

        public static IEnumerator<float> Run()
        {
            var area = LoadingScreen.WarmupArea;
            if (area == null) yield break;

            var seen = new HashSet<(Texture, Material)>();
            var list = new List<(Texture texture, Material material)>();
            foreach (var g in Object.FindObjectsByType<Graphic>(FindObjectsInactive.Include))
            {
                if (g.transform.IsChildOf(area.root)) continue;
                var texture = g.mainTexture;
                var material = g.material;
                if (texture != null && material != null && seen.Add((texture, material))) list.Add((texture, material));
            }

            var made = new List<GameObject>();
            for (int i = 0; i < list.Count; i++)
            {
                var go = new GameObject("Pemanasan", typeof(RectTransform), typeof(RawImage));
                var rect = (RectTransform)go.transform;
                rect.SetParent(area, false);
                rect.sizeDelta = new Vector2(4f, 4f);
                rect.anchoredPosition = new Vector2(i % 40 * 5f, i / 40 * 5f);
                var image = go.GetComponent<RawImage>();
                image.raycastTarget = false;
                image.texture = list[i].texture;
                image.material = list[i].material;
                made.Add(go);
                if ((i + 1) % PerFrame != 0) continue;
                yield return (i + 1f) / list.Count;
            }
            yield return 1f;   // kelompok terakhir ikut tergambar dulu
            foreach (var go in made) Object.Destroy(go);
        }
    }
}

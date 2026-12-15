using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Sorotan kuning tombol header. Saat tab berganti, sorotan meluncur ke tombol baru: sisi depannya
    /// bergerak lebih dulu dan sisi belakangnya menyusul, sehingga tampak mengalir. Ikon dan tulisan
    /// menjadi hitam tepat di bagian yang tertutup kuning. Semua objeknya dibuat saat Play, jadi posisi
    /// ikon dan tulisan tetap diatur dari tombolnya masing-masing.
    /// </summary>
    public class HeaderHighlight : MonoBehaviour
    {
        [SerializeField] private Sprite sprite;
        [Tooltip("Warna ikon dan tulisan di atas sorotan kuning.")]
        [SerializeField] private Color iconColor = Color.black;
        [Tooltip("Lama perpindahan dalam detik. 0 = langsung pindah.")]
        [Range(0f, 1f)]
        [SerializeField] private float duration = 0.4f;
        [Tooltip("Seberapa jauh sorotan memanjang saat bergerak. 0 = tidak memanjang.")]
        [Range(0f, 0.4f)]
        [SerializeField] private float stretch = 0.12f;

        private const float CornerWidth = 60f;   // sudut sprite tidak ikut tertarik saat memanjang
        private const float GlowWidth = 6f;      // cahaya di tepi sprite, di luar badan tombol

        private RectTransform body, clip, content;
        private Sprite slicedSprite;
        private HeaderTab target;
        private float left, right, fromLeft, fromRight, toLeft, toRight, time;

        public bool IsMoving { get; private set; }
        public float Duration => duration;
        /// <summary>Titik tengah sorotan, dalam koordinat lokal wadah tombol.</summary>
        public float Center => (left + right) * 0.5f;
        public float Width => right - left;

        /// <summary>Pindah ke tombol ini. Panggilan pertama langsung menempatkan tanpa animasi.</summary>
        public void MoveTo(HeaderTab tab)
        {
            if (tab == target) return;
            bool first = target == null;
            if (first) Build();
            target = tab;

            float x = tab.transform.localPosition.x + tab.Background.transform.localPosition.x;
            fromLeft = left;
            fromRight = right;
            toLeft = x - sprite.rect.width * 0.5f;
            toRight = x + sprite.rect.width * 0.5f;
            time = 0f;
            IsMoving = !first && duration > 0f && isActiveAndEnabled;
            if (!IsMoving) Place(toLeft, toRight);
        }

        private void Update()
        {
            if (!IsMoving) return;
            time += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(time / duration);
            float lead = Ease(t / (1f - stretch));
            float trail = Ease((t - stretch) / (1f - stretch));
            bool toTheRight = toLeft > fromLeft;
            Place(Mathf.Lerp(fromLeft, toLeft, toTheRight ? trail : lead),
                  Mathf.Lerp(fromRight, toRight, toTheRight ? lead : trail));
            if (t >= 1f) IsMoving = false;
        }

        private void OnDisable()
        {
            if (!IsMoving) return;
            IsMoving = false;
            Place(toLeft, toRight);
        }

        private void OnDestroy()
        {
            if (slicedSprite != null) Destroy(slicedSprite);
        }

        /// <summary>Pelan di awal, cepat di tengah, pelan di akhir.</summary>
        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(2f - 2f * t, 3f) * 0.5f;
        }

        private void Place(float newLeft, float newRight)
        {
            left = newLeft;
            right = newRight;
            float y = target.transform.localPosition.y + target.Background.transform.localPosition.y;
            var position = new Vector3(Center, y, 0f);
            body.localPosition = position;
            body.sizeDelta = new Vector2(Width, sprite.rect.height);
            clip.localPosition = position;
            clip.sizeDelta = new Vector2(Width - GlowWidth * 2f, sprite.rect.height);
            content.localPosition = -position;   // ikon hitam diam di tempat, hanya jendelanya yang bergeser
        }

        private void Build()
        {
            slicedSprite = Sprite.Create(sprite.texture, sprite.rect, new Vector2(0.5f, 0.5f), sprite.pixelsPerUnit, 0,
                SpriteMeshType.FullRect, new Vector4(CornerWidth, 0f, CornerWidth, 0f));

            body = NewRect("Sorotan kuning", transform);
            var image = body.gameObject.AddComponent<Image>();
            image.sprite = slicedSprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;

            clip = NewRect("Ikon hitam", transform);
            clip.gameObject.AddComponent<RectMask2D>();
            content = NewRect("Isi", clip);
            foreach (var tab in GetComponentsInChildren<HeaderTab>(true))
            {
                Copy(tab, tab.Icon);
                Copy(tab, tab.Label);
            }
        }

        private void Copy(HeaderTab tab, Image source)
        {
            var rect = NewRect(tab.name + " " + source.name, content);
            rect.pivot = source.rectTransform.pivot;
            rect.sizeDelta = source.rectTransform.rect.size;
            rect.localScale = source.transform.localScale;
            rect.localPosition = transform.InverseTransformPoint(source.transform.position);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = source.sprite;
            image.preserveAspect = source.preserveAspect;
            image.color = iconColor;
            image.raycastTarget = false;
        }

        private RectTransform NewRect(string objectName, Transform parent)
        {
            var created = new GameObject(objectName, typeof(RectTransform)) { layer = gameObject.layer };
            created.transform.SetParent(parent, false);
            return (RectTransform)created.transform;
        }
    }
}

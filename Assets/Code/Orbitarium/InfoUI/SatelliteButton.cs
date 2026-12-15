using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Tombol satu satelit di header 2: gambar objek dan nama. Yang dipilih bercahaya kuning,
    /// yang lain sedikit transparan tetapi tetap berwarna (abu-abu berarti "tidak bisa diklik").
    /// Selama belum ada yang dipilih, semua tombol tampil penuh tanpa cahaya.
    /// </summary>
    public class SatelliteButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private CanvasGroup group;
        [Tooltip("Cahaya kuning di sekeliling tombol yang dipilih.")]
        [SerializeField] private Image glow;
        [Tooltip("Keburaman tombol yang tidak dipilih.")]
        [Range(0f, 1f)]
        [SerializeField] private float unselectedOpacity = 0.65f;

        private float baseNameSize;

        public Button Button => button;
        public TMP_Text NameText => nameText;
        public RectTransform Rect => (RectTransform)transform;
        public bool IsSelected => glow.enabled;
        public float Opacity => group.alpha;

        public void Show(BodyInfo.Satellite satellite)
        {
            if (baseNameSize <= 0f) baseNameSize = nameText.fontSizeMax;
            nameText.fontSizeMax = baseNameSize + satellite.nameSizeOffset;
            nameText.text = satellite.displayName;
            portrait.sprite = satellite.portrait;
        }

        /// <param name="dimmed">True jika satelit lain yang sedang dipilih.</param>
        public void SetSelected(bool selected, bool dimmed)
        {
            glow.enabled = selected;
            group.alpha = dimmed ? unselectedOpacity : 1f;
        }
    }
}

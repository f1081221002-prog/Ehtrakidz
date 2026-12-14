using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Tombol header: biru, atau abu-abu transparan saat tidak bisa diklik. Warna kuning untuk tombol
    /// yang aktif digambar oleh <see cref="HeaderHighlight"/> supaya bisa meluncur antar tombol.
    /// </summary>
    public class HeaderTab : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [Tooltip("Gambar tulisan di sebelah ikon.")]
        [SerializeField] private Image label;
        [Tooltip("Material UI abu-abu, dipakai saat tombol tidak bisa diklik.")]
        [SerializeField] private Material disabledMaterial;
        [Tooltip("Keburaman saat tombol tidak bisa diklik.")]
        [Range(0f, 1f)]
        [SerializeField] private float disabledOpacity = 0.65f;

        public Button Button => button;
        public bool IsActive { get; private set; }
        public Image Background => background;
        public Image Icon => icon;
        public Image Label => label;

        public void SetState(bool active, bool available)
        {
            IsActive = active && available;
            button.interactable = available;
            background.material = icon.material = label.material = available ? null : disabledMaterial;
            background.color = icon.color = label.color = new Color(1f, 1f, 1f, available ? 1f : disabledOpacity);
        }
    }
}

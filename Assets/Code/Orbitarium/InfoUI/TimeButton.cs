using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium
{
    /// <summary>Satu tombol waktu. Yang tidak dipilih menjadi abu-abu dan transparan, tetapi tetap bisa diklik.</summary>
    public class TimeButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image image;
        [Tooltip("Material UI abu-abu, dipakai saat tombol tidak dipilih.")]
        [SerializeField] private Material unselectedMaterial;
        [Range(0f, 1f)]
        [SerializeField] private float unselectedOpacity = 0.6f;
        [Tooltip("Kecepatan waktu dalam hari per detik. 0 = waktu berhenti.")]
        [Min(0f)]
        [SerializeField] private float daysPerSecond;

        public Button Button => button;
        public float DaysPerSecond => daysPerSecond;
        public bool IsSelected { get; private set; }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            image.material = selected ? null : unselectedMaterial;
            image.color = new Color(1f, 1f, 1f, selected ? 1f : unselectedOpacity);
        }
    }
}

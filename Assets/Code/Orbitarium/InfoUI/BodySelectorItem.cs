using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium
{
    /// <summary>Satu kotak benda langit di Panel Seleksi: gambar, nama, dan tombol menuju objek itu.</summary>
    public class BodySelectorItem : MonoBehaviour
    {
        [Tooltip("Data objek yang dituju. Gambar dan nama diambil dari sini.")]
        [SerializeField] private BodyInfo body;
        [SerializeField] private Button button;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameText;

        public BodyInfo Body => body;
        public Button Button => button;
        public Image Portrait => portrait;
        public TMP_Text NameText => nameText;

        private void Awake() => Refresh();

        public void Refresh()
        {
            if (body == null) return;
            portrait.sprite = body.portrait;
            nameText.text = body.title;
        }
    }
}

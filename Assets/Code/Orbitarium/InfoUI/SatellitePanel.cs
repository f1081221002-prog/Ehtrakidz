using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium
{
    /// <summary>Panel bawah header 2: foto, nama, dan hal menarik tentang satelit yang dipilih. Hanya latarnya yang tampil sebelum ada pilihan.</summary>
    public class SatellitePanel : MonoBehaviour
    {
        [SerializeField] private Image photo;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;

        [Tooltip("Isi panel selain latarnya; disembunyikan selama belum ada satelit yang dipilih.")]
        [SerializeField] private GameObject[] content;

        public bool HasContent => content[0].activeSelf;
        public TMP_Text NameText => nameText;
        public TMP_Text DescriptionText => descriptionText;

        public void Clear() => SetContent(false);

        private void SetContent(bool shown)
        {
            foreach (var part in content) part.SetActive(shown);
        }

        public void Show(BodyInfo.Satellite satellite)
        {
            SetContent(true);
            photo.sprite = satellite.photo;
            nameText.text = satellite.displayName;
            descriptionText.text = satellite.description;
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium
{
    /// <summary>Panel bawah header 2: foto, nama, dan hal menarik tentang satelit yang dipilih.</summary>
    public class SatellitePanel : MonoBehaviour
    {
        [SerializeField] private Image photo;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;

        public TMP_Text NameText => nameText;
        public TMP_Text DescriptionText => descriptionText;

        public void Show(BodyInfo.Satellite satellite)
        {
            photo.sprite = satellite.photo;
            nameText.text = satellite.displayName;
            descriptionText.text = satellite.description;
        }
    }
}

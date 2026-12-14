using TMPro;
using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>Satu kartu di header informasi: judul (mis. "Diameter") dan isinya.</summary>
    public class InfoCard : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text value;

        public TMP_Text Value => value;

        public void SetLabel(string text) => label.text = text;
        public void SetValue(string text) => value.text = text;
    }
}

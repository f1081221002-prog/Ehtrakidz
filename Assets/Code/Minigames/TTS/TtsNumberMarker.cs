using TMPro;
using UnityEngine;

/// <summary>
/// Penanda nomor soal (bintang_tts) pada minigame TTS.
///
/// PASANG SCRIPT DI ROOT PREFAB "bintang_tts". Reference nomorText
/// (child "nomor_tts") diisi MANUAL di prefab.
/// </summary>
public class TtsNumberMarker : MonoBehaviour
{
    [SerializeField] private TMP_Text nomorText;

    public void SetNumber(int number)
    {
        if (nomorText != null)
            nomorText.text = number.ToString();
    }
}

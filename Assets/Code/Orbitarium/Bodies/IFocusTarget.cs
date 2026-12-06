using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>Benda yang bisa difokus kamera (planet, planet katai, satelit).</summary>
    public interface IFocusTarget
    {
        Transform FocusTransform { get; }
        float FocusRadius { get; }
        /// <summary>Radius luar cincin terang (kelipatan radius) yang harus muat di layar; 0 jika tidak ada.</summary>
        float BrightRingOuterRadii { get; }
        string FocusTitle { get; }
        /// <summary>Id sistem planet (untuk menampilkan tombol satelit): planet = bodyId sendiri, satelit = bodyId induk.</summary>
        string SystemId { get; }
        bool IsFocusable { get; }
    }
}

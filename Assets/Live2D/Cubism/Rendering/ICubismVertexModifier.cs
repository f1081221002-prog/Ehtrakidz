/**
 * Tambahan Ethrakidz (bukan bagian SDK resmi): kait untuk memodifikasi posisi vertex drawable SETELAH Core menghitung deformer
 * dan SEBELUM diserahkan ke renderer. Dipakai untuk gerak sekunder (lengan, pita, rambut, leher) yang tidak ada di rig PSD2Live.
 */
using Live2D.Cubism.Core;
using UnityEngine;

namespace Live2D.Cubism.Rendering
{
    public interface ICubismVertexModifier
    {
        /// <summary>Dipanggil sekali per update model, SEBELUM Wants/Modify. Data dinamis frame ini (semua drawable) - baca di sini, jangan menyalin dari drawable.</summary>
        void BeginFrame(CubismDynamicDrawableData[] data);

        /// <summary>true bila drawable ber-indeks (unmanaged) ini dimodifikasi; renderer lalu dipaksa memperbarui mesh tiap frame.</summary>
        bool Wants(int unmanagedIndex);

        /// <summary>Kembalikan posisi vertex baru. 'pristine' hasil Core (jangan diubah). Array hasil boleh dipakai ulang antar frame.</summary>
        Vector3[] Modify(int unmanagedIndex, Vector3[] pristine);
    }
}

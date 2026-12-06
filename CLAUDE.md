# Ethrakidz – Aturan Kerja untuk Claude Code

Bahasa komunikasi: Bahasa Indonesia.

## ATURAN MUTLAK
1. Jangan membuat proyek Unity baru atau scene pengganti. Pekerjaan Orbitarium hanya di `Assets/Scenes/Orbitarium (testing).unity`.
2. Jangan mengubah scene lain, prefab Live2D/minigame, atau aset lama tanpa izin pengguna.
3. Jangan mengubah `UniversalRP.asset`, `Renderer2D.asset`, `CubismURPRenderer.asset`, atau QualitySettings yang ada. Butuh setelan baru → buat ASET BARU. Jika perubahan setelan global tidak bisa dihindari, minta izin dulu, jelaskan alasannya dan dampaknya ke scene/fitur lain.
4. GIT: DILARANG commit, branch, stash, reset, checkout, atau push. Yang boleh hanya `git status` dan `git diff` (baca saja).
5. TANPA CADANGAN: jangan membuat folder arsip/backup, jangan menyalin scene/setelan proyek, jangan membuat file versi `_V2`. Ubah dan timpa langsung. Jangan menghapus file milik proyek yang sudah ada. Sebagai ganti cadangan, laporkan daftar file yang diubah di setiap tahap.
6. Jangan mengklaim sudah menguji jika belum. Pisahkan dengan jelas: TERUJI (ada angka/log), ESTIMASI, BELUM DIUJI.
7. Jangan memasang package, menjalankan `unity setup`, login, atau build APK tanpa izin pengguna. Tanyakan sekali, lalu tunggu.
9. Simpan setiap MonoBehaviour di file .cs sendiri, nama file = nama class.

## Mengendalikan Unity
- CLI: `C:\Users\rachm\AppData\Local\Unity\bin\unity.exe` (Unity CLI) + paket `com.unity.pipeline`.
- Selalu sertakan `--project-path "D:\Sisi\DATA REAL-LIFE\PGSD\S2\Tesis\Produk\Ethrakidz"` dan, untuk `script eval`, `--caller plugin --skill orbitarium`.
- Cek dulu `unity status`; lihat perintah yang ada dengan `unity command` (jangan menebak nama perintah).
- Jangan mengedit file `.unity/.prefab/.asset` secara manual selama Editor bisa dijangkau. Jika Editor tidak terhubung: cek Safe Mode / compile error; jika Editor tertutup, minta pengguna membukanya.

## Catatan teknis proyek
- Unity 6000.6.11f1, URP 17.6.0, Input System baru.
- `UniversalRP.asset`: renderer [0] Renderer2D (default), [1] CubismURPRenderer. Orbitarium memakai aset URP sendiri di `Assets/Settings/Orbitarium/` yang dipasang hanya saat scene Orbitarium aktif lalu dikembalikan.
- Proses berat (GPU/rendering offline) diusahakan tidak membebani laptop pengguna; pilih cara yang ringan.

## Struktur Orbitarium
- `Assets/Code/Orbitarium/` (asmdef), `Assets/Design/Orbitarium/`, `Assets/Shader/Orbitarium/`, `Assets/Settings/Orbitarium/`, `Assets/Tests/Orbitarium/`.
- Kerja bertahap (TAHAP 0–7); berhenti di setiap ⛔ dan tunggu "lanjut".

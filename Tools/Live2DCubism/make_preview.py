"""
Membuat gambar preview (pose diam) karakter untuk tampilan di Unity Editor saat TIDAK Play, lalu memasangnya ke prefab.

Langkah: Unity Play-probe merender model Cubism pada pose diam -> disalin ke Assets/Live2D/Models/Ethrakidz/Ethrakidz_Preview.png
         -> Live2DCubismSetup.BatchSetup memasangnya sebagai tekstur RawImage di prefab & scene.
Jalankan setelah model berubah:   python Tools/Live2DCubism/make_preview.py
"""
import argparse, os, shutil, subprocess, sys, tempfile
ap = argparse.ArgumentParser(); ap.add_argument("--char", default="ethrakidz", choices=["ethrakidz", "used8", "used3", "used1", "used2", "used4", "used7", "mcm1", "mcm2", "mcm3", "mcf1", "mcf2", "mcf3"]); A = ap.parse_args()
CH = {"ethrakidz": ("final", "Ethrakidz", "Ethrakidz"), "used8": ("final_used8", "Used8", "Used8"), "used3": ("final_used3", "Used3", "Used3"), "used1": ("final_used1", "Used1", "Used1"), "used2": ("final_used2", "Used2", "Used2"), "used4": ("final_used4", "Used4", "Used4"), "used7": ("final_used7", "Used7", "Used7"), "mcm1": ("final_mcm1", "MCM1", "MCM1"), "mcm2": ("final_mcm2", "MCM2", "MCM2"), "mcm3": ("final_mcm3", "MCM3", "MCM3"), "mcf1": ("final_mcf1", "MCF1", "MCF1"), "mcf2": ("final_mcf2", "MCF2", "MCF2"), "mcf3": ("final_mcf3", "MCF3", "MCF3")}   # (folder out, folder model di Assets, kunci)
FINAL, MODELDIR, KEY = CH[A.char]

root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
# versi Unity project dibaca otomatis dari ProjectVersion.txt (Unity di-update ke 6000.6.4f1)
_ver = [l.split(":")[1].split()[0] for l in open(os.path.join(root, "ProjectSettings", "ProjectVersion.txt")) if l.startswith("m_EditorVersion:")][0]
UNITY = os.path.join(r"C:\Program Files\Unity\Hub\Editor", _ver, "Editor", "Unity.exe")
tmp = tempfile.mkdtemp(prefix="l2dprev_")

def unity(*args, play=False):
    cmd = [UNITY, "-batchmode"] + ([] if play else ["-quit"]) + ["-projectPath", root, *args, "-logFile", os.path.join(tmp, "unity.log")]
    return subprocess.run(cmd, timeout=900).returncode

src_final = os.path.join(root, "Tools", "Live2DCubism", "out", FINAL)
dst_model = os.path.join(root, "Assets", "Live2D", "Models", MODELDIR)
for dp, _, fs in os.walk(src_final):
    for f in fs:
        if f.endswith((".cmo3", ".psd2live.json")): continue
        rel = os.path.relpath(os.path.join(dp, f), src_final); out = os.path.join(dst_model, rel)
        os.makedirs(os.path.dirname(out), exist_ok=True); shutil.copyfile(os.path.join(dp, f), out)
subprocess.run([sys.executable, os.path.join(root, "Tools", "Live2DCubism", "make_fxmap.py"), "--char", A.char], check=True)
print("model baru disalin dari out/final ->", dst_model)
print("0/3 import ulang model (paksa) + sambungkan prefab...")
unity("-executeMethod", "Live2DCubismSetup.ReimportModel", "-l2dChar", A.char)
unity("-executeMethod", "Live2DCubismSetup.BatchSetup", "-l2dChar", A.char)
print("1/3 render pose diam (Play Mode)...")
unity("-executeMethod", "Live2DPlayProbeRunner.Run", "-l2dCubismProbe", tmp, "-l2dPoseTest", "-l2dChar", A.char, play=True)
src = os.path.join(tmp, "pose_rest.png")
if not os.path.isfile(src): sys.exit("pose_rest.png tidak terbentuk - lihat " + os.path.join(tmp, "unity.log"))
dst = os.path.join(root, "Assets", "Live2D", "Models", MODELDIR, KEY + "_Preview.png")
shutil.copyfile(src, dst); print("2/3 preview disalin ->", dst)

print("3/3 pasang ke prefab & scene...")
unity("-executeMethod", "Live2DCubismSetup.BatchSetup", "-l2dChar", A.char)
print("selesai.")

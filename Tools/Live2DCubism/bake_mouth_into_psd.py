"""
Memindahkan versi mulut SEKARANG (rongga ditarik ke garis bibir, lidah & gigi di-mask ke rongga) ke dalam Used#3.psd milik user,
supaya PSD jadi sumber tunggal. Hanya 3 layer yang diganti (Mouth_Inner, Mouth_Tongue, Mouth_Teeth) pada posisinya semula di grup MOUTH;
semua layer lain tidak disentuh. Cadangan berkas asli disimpan di Tools/Live2DCubism/work/backup.
    python bake_mouth_into_psd.py [--out path.psd]   (default: menimpa PSD sumber)
"""
import argparse, importlib.util, os, shutil, sys, time
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

HERE = os.path.dirname(os.path.abspath(__file__))
ap = argparse.ArgumentParser(); ap.add_argument("--out", default=None); a = ap.parse_args()
spec = importlib.util.spec_from_file_location("b", os.path.join(HERE, "build_used3_psd.py")); b = importlib.util.module_from_spec(spec); spec.loader.exec_module(b)

# Mode 'cut' (tahap 2): bagian mulut terbuka di atas tepi bawah garis bibir tertutup disembunyikan. Memakai layer yang SUDAH di-bake tahap 1 (idempoten).
baked = {}
for nm in ("Mouth_Inner", "Mouth_Tongue", "Mouth_Teeth", "Mouth_Line_Lower"):
    baked[nm] = b.cut_above_line(b.load(nm), b.lay[nm]["x"], b.lay[nm]["y"])
src = b.SRC; out = a.out or src
if out == src:
    bk = os.path.join(HERE, "work", "backup"); os.makedirs(bk, exist_ok=True)
    shutil.copy2(src, os.path.join(bk, "Used3_before_bake_%s.psd" % time.strftime("%Y%m%d_%H%M%S")))
psd = PSDImage.open(src)
grp = [l for l in psd.descendants() if l.is_group() and l.name == "MOUTH"][0]
for nm, (img, x, y) in baked.items():
    old = [l for l in grp if l.name.replace("=PNG", "").strip() == nm][0]
    idx = grp.index(old)
    new = PixelLayer.frompil(img, psd, old.name, top=int(y + b.CY), left=int(x + b.CX))
    new.visible = old.visible; new.opacity = old.opacity
    grp.remove(old); grp.insert(idx, new)
    print(f"  {old.name}: diganti ({img.width}x{img.height} @ {x + b.CX},{y + b.CY}), index {idx}")
psd.save(out)
print("tersimpan ->", out)

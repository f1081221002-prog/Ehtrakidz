"""
Merakit PSD khusus Cubism/PSD2Live untuk karakter "Used#8" (Assets/Design/Live2D/Used#8) - konsep sama dengan Ethrakidz:
 - nama layer = tag PSD2Live; data "_L" (sisi layar kiri) = karakter KANAN ("-r"), data "_R" = karakter KIRI ("-l").
 - telinga, rambut, ikat kepala, leher, rahang, bayangan bibir bawah, dsb. ditandai `facedetail` => satu deformer dengan wajah (bergerak SATU kesatuan).
 - iris + pupil + highlight digabung ("irides"); bayangan mata digabung ke kelopak atas ("eyelash") agar tetap di tempat saat iris bergeser.
 - mulut tertutup disintesis dari Mouth_Inner (dipipihkan, gigi -> merah) + garis Mouth_Upper_Lip.
 - kanvas dipotong ke 2043x4150 px (rasio = 568x1154) lalu diskala (L2D_SCALE, default 0.6667) agar atlas 4096 cukup.
Hasil: out/Used8_Cubism.psd dan out/Used8_roles.json (peran -> nama layer, dipakai make_fxmap.py).

Jalankan dari root project:  python Tools/Live2DCubism/build_used8_psd.py
"""
import json, os
import numpy as np
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BASE = os.path.join(ROOT, "Assets", "Design", "Live2D", "Used#8")
ASSETS = os.path.join(BASE, "Used_8_Live2D.psd-assets")
STRUCT = os.path.join(BASE, "Used_8_Live2D.psd-structure.json")
OUT = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "Used8_Cubism.psd")
ROLES = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "Used8_roles.json")

CX, CY, CW, CH = 729, 200, 2043, 4150           # kotak potong di koordinat PSD asli (3500x7000); rasio CW:CH = 568:1154
SCALE = float(os.environ.get("L2D_SCALE", "0.6667"))
W, H = round(CW * SCALE), round(CH * SCALE)

J = json.load(open(STRUCT, encoding="utf8"))
lay = {}
def walk(n):
    for c in n.get("children", []):
        if c["type"] == "png":
            lay[c["name"]] = dict(path=os.path.join(ASSETS, c["relativePath"].replace("/", os.sep) + ".png"),
                                  x=c["offset"]["left"] - CX, y=c["offset"]["top"] - CY)
        walk(c)
walk(J)

def load(n): return Image.open(lay[n]["path"]).convert("RGBA")

def merge(names):
    """Gabungkan beberapa layer (urut bawah -> atas) jadi satu RGBA + posisi kiri-atas."""
    x0 = min(lay[n]["x"] for n in names); y0 = min(lay[n]["y"] for n in names)
    x1 = max(lay[n]["x"] + load(n).width for n in names); y1 = max(lay[n]["y"] + load(n).height for n in names)
    can = Image.new("RGBA", (x1 - x0, y1 - y0), (0, 0, 0, 0))
    for n in names: can.alpha_composite(load(n), (lay[n]["x"] - x0, lay[n]["y"] - y0))
    return can, x0, y0

def mouth_closed():
    """Mulut tertutup: Mouth_Inner dipipihkan ke 42% tinggi (gigi putih -> merah bibir) + garis Mouth_Upper_Lip."""
    inner = load("Mouth_Inner"); a = np.array(inner); rgb = a[..., :3].astype(int)
    white = (rgb.min(axis=2) > 170) & (a[..., 3] > 0)
    a[white, :3] = (103, 46, 45)
    im = Image.fromarray(a, "RGBA"); nh = max(2, int(inner.height * 0.42))
    sq = im.resize((inner.width, nh), Image.LANCZOS)
    ix, iy = lay["Mouth_Inner"]["x"], lay["Mouth_Inner"]["y"]
    cy = iy + inner.height // 2
    layers = [(sq, ix, cy - nh // 2), (load("Mouth_Upper_Lip"), lay["Mouth_Upper_Lip"]["x"], lay["Mouth_Upper_Lip"]["y"])]
    x0 = min(l[1] for l in layers); y0 = min(l[2] for l in layers)
    x1 = max(l[1] + l[0].width for l in layers); y1 = max(l[2] + l[0].height for l in layers)
    can = Image.new("RGBA", (x1 - x0, y1 - y0), (0, 0, 0, 0))
    for im_, x, y in layers: can.alpha_composite(im_, (x - x0, y - y0))
    return can, x0, y0

def scaled(img):
    if SCALE == 1.0: return img
    return img.resize((max(1, round(img.width * SCALE)), max(1, round(img.height * SCALE))), Image.LANCZOS)

# (nama di PSD, sumber, kunci-peran) dari BAWAH ke ATAS - urutan = urutan gambar di PSD asli.
# sumber: nama layer | list nama (digabung) | "@mouth_closed".  Peran dipakai make_fxmap.py (boleh None).
STACK = [
    ("facedetail-r 2",   "Sideburn_L",       None),
    ("facedetail-l 2",   "Sideburn_R",       None),
    # lengan KIRI-layar (karakter kanan) - di BELAKANG badan; bawah -> atas: tangan, jari, jempol, lengan bawah, lengan atas
    ("handwear-r 1",     "Hand_L",           "armR"),
    ("handwear-r 2",     "Fingers_L",        "armR"),
    ("handwear-r 3",     "Thumb_L",          "armR"),
    ("handwear-r 4",     "Arm_Lower_L",      "armR"),
    ("handwear-r 5",     "Arm_Upper_L",      "armR"),
    ("facedetail 2",     "Hair_Back",        "hairBack"),
    ("neckwear 1",       "Collar_Back",      None),
    ("facedetail 3",     "Neck",             "neck"),
    ("topwear",          "Clothes",          "clothes"),
    ("facedetail 4",     "Headband_Tail",    "ribbon"),
    ("facedetail-r 3",   "Ear_L",            None),
    ("facedetail-l 3",   "Ear_R",            None),
    ("face",             "Face",             "face"),
    # mata karakter-kanan (layar kiri)
    ("eyewhite-r",       "Eye_White_L",      "eyeWhiteR"),
    ("irides-r",         ["Iris_L", "Pupil_L", "Eye_Highlight_L"], "irisR"),
    ("eye close-r",      "Eye_Closed_L",     None),
    ("facedetail-r",     "Eyelid_Lower_L",   "lidR"),
    ("eyelash-r",        ["Eye_Shadow_L", "Eyelid_Upper_L"], None),
    # mata karakter-kiri (layar kanan)
    ("eyewhite-l",       "Eye_White_R",      "eyeWhiteL"),
    ("irides-l",         ["Iris_R", "Pupil_R", "Eye_Highlight_R"], "irisL"),
    ("eye close-l",      "Eye_Closed_R",     None),
    ("facedetail-l",     "Eyelid_Lower_R",   "lidL"),
    ("eyelash-l",        ["Eye_Shadow_R", "Eyelid_Upper_R"], None),
    # mulut
    ("mouth open",       "Mouth_Inner",      "mouthOpen"),
    ("facedetail 5",     "Mouth_Lower_Lip",  "mouthFollow"),
    ("mouth close",      "@mouth_closed",    None),
    ("eyebrow-r",        "Eyebrow_L",        None),
    ("eyebrow-l",        "Eyebrow_R",        None),
    ("facedetail 6",     "Headband_Knot",    "knot"),
    ("facedetail-r 4",   "Hair_Side_L",      "hairSide"),
    ("facedetail-l 4",   "Hair_Side_R",      "hairSide"),
    ("facedetail 7",     "Hair_Top",         None),
    ("facedetail 8",     "Hair_Front_Lock",  "hair"),
    ("facedetail 9",     "Hair_Ahoge",       "hairUp"),
    ("facedetail-l 5",   "Hair_Strand_R",    "hair"),
    ("facedetail 10",    "Headband",         None),
    # lengan KANAN-layar (karakter kiri) - di DEPAN badan
    ("handwear-l 1",     "Hand_R",           "armL"),
    ("handwear-l 2",     "Thumb_R",          "armL"),
    ("handwear-l 3",     "Fingers_R",        "armL"),
    ("handwear-l 4",     "Arm_Lower_R",      "armL"),
    ("handwear-l 5",     "Arm_Upper_R",      "armL"),
]

def main():
    psd = PSDImage.new("RGBA", (W, H))     # mode RGBA wajib (RGB mengubah alpha jadi mask layer)
    roles = {}
    for name, src, role in STACK:
        if src == "@mouth_closed": img, x, y = mouth_closed()
        elif isinstance(src, list): img, x, y = merge(src)
        else: img, x, y = load(src), lay[src]["x"], lay[src]["y"]
        img = scaled(img); x = round(x * SCALE); y = round(y * SCALE)
        psd.append(PixelLayer.frompil(img, psd, name, top=y, left=x))
        if role: roles.setdefault(role, []).append(name)
        print(f"  + {name:16s} <- {str(src):28s} ({img.width}x{img.height} @ {x},{y})")
    # urutan lengan: sleeve (atas) dulu -> tangan, agar parts[0] = lengan atas
    for k in ("armR", "armL"): roles[k] = list(reversed(roles[k]))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    psd.save(OUT)
    json.dump(dict(roles=roles, canvas=dict(w=W, h=H, scale=SCALE)), open(ROLES, "w", encoding="utf8"), indent=1)
    print("saved", OUT, f"{os.path.getsize(OUT)/1e6:.1f} MB", f"canvas {W}x{H}")

if __name__ == "__main__":
    main()

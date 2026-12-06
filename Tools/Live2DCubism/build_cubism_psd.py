"""
Merakit PSD khusus Cubism/PSD2Live dari layer PNG karakter Ethrakidz.

- Memakai layer hasil export Assets/Design/Live2D/Testing.psd-assets (+ tambalan di Underlay)
- Menamai layer sesuai tag PSD2Live (lihat docs PSD_LAYER_SPEC): "left/right" = sisi karakter, jadi
  sisi LAYAR kiri = karakter KANAN ("-r"), sisi LAYAR kanan = karakter KIRI ("-l").
- Menggabungkan Iris + Pupil + Highlight menjadi satu layer "irides" (iris utuh, termasuk bagian di bawah kelopak).
- Tidak menyertakan Back_Hair (sudah diputuskan dihapus).

Jalankan dari root project:  python Tools/Live2DCubism/build_cubism_psd.py
"""
import json, os, sys
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ASSETS = os.path.join(ROOT, "Assets", "Design", "Live2D", "Testing.psd-assets")
UNDER = os.path.join(ROOT, "Assets", "Design", "Live2D", "Underlay")
STRUCT = os.path.join(ROOT, "Assets", "Design", "Live2D", "Testing.psd-structure.json")
OUT = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "Ethrakidz_Cubism.psd")

OX, OY = 665, 7            # offset CHARACTER di PSD asli
SCALE = float(os.environ.get("L2D_SCALE", "0.6667"))   # kecilkan semua layer agar atlas 4096 cukup (aslinya 2170x4606)
W, H = round(2170 * SCALE), round(4606 * SCALE)       # kanvas karakter

J = json.load(open(STRUCT))
lay = {}
def walk(n):
    for c in n.get("children", []):
        if c["type"] == "png":
            lay[c["name"]] = dict(path=os.path.join(ASSETS, c["relativePath"].replace("/", os.sep) + ".png"),
                                  x=c["offset"]["left"] - OX, y=c["offset"]["top"] - OY)
        walk(c)
walk(J)
# tambalan hasil kerja sebelumnya
lay["Collar_Front"] = dict(path=os.path.join(UNDER, "Collar_Front.png"), x=822, y=879)
lay["Mouth_Closed"] = dict(path=os.path.join(UNDER, "Mouth_Closed.png"), x=935, y=795)

def _scaled(img):
    if SCALE == 1.0: return img
    return img.resize((max(1, round(img.width * SCALE)), max(1, round(img.height * SCALE))), Image.LANCZOS)

def load(n):
    return Image.open(lay[n]["path"]).convert("RGBA")

def trim_neck(img, x, y):
    """Hapus bagian Neck yang tersembunyi jauh di balik wajah+telinga (baris atas dagu). Disisakan tumpang-tindih ~14 px
    di tepi wajah agar tidak ada celah. Tanpa ini sudut atas panel rahang menyembul sebagai serpihan saat kepala miring."""
    import numpy as np, cv2
    mask = np.zeros((4606, 2170), np.uint8)
    for n in ("Face", "Ear_L", "Ear_R"):
        im = np.array(load(n)); h, w = im.shape[:2]
        m = im[..., 3] > 200
        mask[lay[n]["y"]:lay[n]["y"] + h, lay[n]["x"]:lay[n]["x"] + w][m] = 255
    inner = cv2.erode(mask, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (29, 29)))
    arr = np.array(img)
    h, w = arr.shape[:2]
    sub = inner[y:y + h, x:x + w] > 0
    rows = (np.arange(y, y + h)[:, None] < 900).repeat(w, axis=1)
    cut = sub & rows
    arr[..., 3][cut] = 0
    print(f"  (Neck dipangkas {int(cut.sum())} piksel yang tersembunyi di balik wajah)")
    return Image.fromarray(arr, "RGBA")

def merge(names):
    """Gabungkan beberapa layer menjadi satu RGBA kecil + posisi kiri-atasnya."""
    x0 = min(lay[n]["x"] for n in names); y0 = min(lay[n]["y"] for n in names)
    x1 = max(lay[n]["x"] + load(n).width for n in names); y1 = max(lay[n]["y"] + load(n).height for n in names)
    can = Image.new("RGBA", (x1 - x0, y1 - y0), (0, 0, 0, 0))
    for n in names:
        can.alpha_composite(load(n), (lay[n]["x"] - x0, lay[n]["y"] - y0))
    return can, x0, y0

# (nama di PSD, sumber) dari BAWAH ke ATAS. sumber: nama layer, atau list nama yang digabung.
# Sisi layar-kiri = "_L" di data kita = karakter KANAN => "-r".
TAIL_Y = 1034          # baris (koordinat karakter) tempat ekor-V Neck mulai menyempit
TAIL_OVERLAP = 14

def split_neck():
    """Pisahkan Neck: bagian atas (armor + panel rahang) ikut wajah; ekor-V di bawah terkunci ke badan (tumpang-tindih 14 px)."""
    import numpy as np
    img = trim_neck(load("Neck"), lay["Neck"]["x"], lay["Neck"]["y"])
    arr = np.array(img)
    rows = (np.arange(arr.shape[0]) + lay["Neck"]["y"])[:, None].repeat(arr.shape[1], 1)
    upper = arr.copy(); upper[..., 3][rows >= TAIL_Y] = 0
    tail = arr.copy();  tail[..., 3][rows < TAIL_Y - TAIL_OVERLAP] = 0
    return Image.fromarray(upper, "RGBA"), Image.fromarray(tail, "RGBA")

# (nama di PSD, sumber) dari BAWAH ke ATAS.
# Sisi layar-kiri = "_L" di data kita = karakter KANAN => "-r".
STACK = [
    ("topwear",            "Clothes"),
    ("objects",            "Ribbon"),
    ("neckwear 1",         "Collar"),
    ("handwear-r 1",       "Sleeve_L"),  ("handwear-r 2", "Arm_L"),  ("handwear-r 3", "Hand_L"),
    ("handwear-l 1",       "Sleeve_R"),  ("handwear-l 2", "Arm_R"),  ("handwear-l 3", "Hand_R"),
    ("neckwear 3",         "@NeckTail"),      # ekor-V leher: terkunci ke badan (seperti kerah)
    ("facedetail-r 2",     "Side_Hair_L"),    # helai rambut samping: ikut wajah, pangkal tersembunyi di balik panel rahang
    ("facedetail-l 2",     "Side_Hair_R"),
    ("facedetail",         "@NeckUpper"),     # armor leher + panel besi rahang: SATU gerak dengan wajah
    ("neckwear 2",         "Collar_Front"),
    ("facedetail-r 3",     "Ear_L"),
    ("facedetail-l 3",     "Ear_R"),
    ("face",               "Face"),
    ("eyewhite-r",         "Eye_White_L"),
    ("irides-r",           ["Iris_L", "Pupil_L", "Eye_Highlight_L"]),
    ("eye close-r",        "Eye_Closed_L"),
    ("facedetail-r",       "Eyelid_Lower_L"),
    ("eyelash-r",          "Eyelid_Upper_L"),
    ("eyewhite-l",         "Eye_White_R"),
    ("irides-l",           ["Iris_R", "Pupil_R", "Eye_Highlight_R"]),
    ("eye close-l",        "Eye_Closed_R"),
    ("facedetail-l",       "Eyelid_Lower_R"),
    ("eyelash-l",          "Eyelid_Upper_R"),
    ("mouth open",         "Mouth_Inner_Open"),
    ("mouth close",        "Mouth_Closed"),
    ("eyebrow-r",          "Eyebrow_L"),
    ("eyebrow-l",          "Eyebrow_R"),
    ("facedetail 2",       "Front_Hair"),     # kaku: hanya ikut kepala (Front_Hair statis, menyatu dengan rambut kepala)
    ("facedetail 3",       "Bangs"),
    ("facedetail 4",       "Hair_Strands"),
    ("facedetail 5",       "Hair_Accessory"),  # kaku: tersangkut di kepala
]

def main():
    # Mode RGBA agar alpha tiap layer tersimpan sebagai saluran transparansi layer biasa (bukan layer mask).
    psd = PSDImage.new("RGBA", (W, H))
    upper, tail = split_neck()
    nx, ny = lay["Neck"]["x"], lay["Neck"]["y"]
    for name, src in STACK:
        if isinstance(src, list):
            img, x, y = merge(src)
        elif src == "@NeckUpper":
            img, x, y = upper, nx, ny
        elif src == "@NeckTail":
            img, x, y = tail, nx, ny
        else:
            img, x, y = load(src), lay[src]["x"], lay[src]["y"]
        img = _scaled(img); x = round(x * SCALE); y = round(y * SCALE)
        layer = PixelLayer.frompil(img, psd, name, top=y, left=x)
        psd.append(layer)
        print(f"  + {name:14s} <- {src}  ({img.width}x{img.height} @ {x},{y})")
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    psd.save(OUT)
    print("saved", OUT, f"{os.path.getsize(OUT)/1e6:.1f} MB")
    chk = PSDImage.open(OUT)
    print("verifikasi:", chk.size, len(list(chk)), "layer")

if __name__ == "__main__":
    main()

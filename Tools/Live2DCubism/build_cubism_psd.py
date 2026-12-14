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

# MATA KIRI-LAYAR = SALINAN CERMIN MATA KANAN-LAYAR (permintaan pengguna: kedua mata aslinya tidak identik - bulu mata, putih, iris).
# Kelopak, putih mata & gambar mata tertutup dicerminkan terhadap sumbu wajah; iris/pupil/kilap hanya DIGESER (tidak dibalik) supaya
# kilap tetap di sisi yang sama pada kedua mata (arah cahaya sama). Set L2D_EYE_MIRROR=0 untuk kembali ke mata kiri asli.
EYE_MIRROR = os.environ.get("L2D_EYE_MIRROR", "1") != "0"
EYE_AXIS2 = 2069           # 2 x sumbu cermin (pusat iris kiri 900 + pusat iris kanan 1169)
EYE_DY = 5                 # mata kiri-layar aslinya 4-6 px lebih rendah
if EYE_MIRROR:
    for _n in ("Eye_White", "Eyelid_Upper", "Eyelid_Lower", "Eye_Closed"):
        _r = lay[_n + "_R"]; _w = Image.open(_r["path"]).width
        lay[_n + "_L"] = dict(path=_r["path"], x=EYE_AXIS2 - _r["x"] - _w, y=_r["y"] + EYE_DY, flip=True)
    for _n in ("Iris", "Pupil", "Eye_Highlight"):
        _r = lay[_n + "_R"]
        lay[_n + "_L"] = dict(path=_r["path"], x=_r["x"] - 269, y=_r["y"] + EYE_DY)

def load(n):
    im = Image.open(lay[n]["path"]).convert("RGBA")
    return im.transpose(Image.FLIP_LEFT_RIGHT) if lay[n].get("flip") else im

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

def mouth_upper():
    """Garis bibir atas tanpa pinggiran terang tembus pandang di bawah garis gelapnya (sisa anti-alias gigi/kilap dari gambar mulut
    terbuka): saat mulut rapat pinggiran itu tampak sebagai garis putih kebiruan di bawah bibir."""
    import numpy as np
    img, x, y = _L("Upper_Lip"); a = np.array(img).astype(np.float32)
    lum = _lum(a); dark = (a[..., 3] > 120) & (lum < 80)
    for c in range(a.shape[1]):
        r = np.where(dark[:, c])[0]
        if not len(r): continue
        b = r.max(); a[b + 1:, c, :3] = a[b, c, :3]; a[b + 3:, c, 3] = 0       # anti-alias bawah memakai warna garis, bukan putih
    a[..., 3][(a[..., 3] < 30) & (lum > 150)] = 0                               # bintik terang lepas di sekitar bibir
    return _crop(a, x, y)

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

# ----------------------------------------------------------------------------------------------- mata & mulut (jalur baru, seperti Used#3)
# Dulu: mata ditutup dengan memipihkan goresan kelopak (jadi garis kusut saat tertawa) dan mulut = gambar mulut terbuka yang diskalakan
# (tepi bergerigi, tak bisa tersenyum). Sekarang: kedip memakai gambar mata tertutup, mulut = rongga yang membuka dari garis bibir atas.
def _lum(a): return 0.3 * a[..., 0] + 0.59 * a[..., 1] + 0.11 * a[..., 2]

def _L(n): return load(n), lay[n]["x"], lay[n]["y"]

def _grid(img, x, y, w, h, x0, y0):
    import numpy as np
    out = np.zeros((h, w, 4), np.float32); a = np.array(img).astype(np.float32)
    xa, ya = max(x, x0), max(y, y0); xb, yb = min(x + a.shape[1], x0 + w), min(y + a.shape[0], y0 + h)
    if xb > xa and yb > ya: out[ya - y0:yb - y0, xa - x0:xb - x0] = a[ya - y:yb - y, xa - x:xb - x]
    return out

def _crop(a, x, y):
    import numpy as np
    ys, xs = np.where(a[..., 3] > 4)
    return Image.fromarray(np.clip(a[ys.min():ys.max() + 1, xs.min():xs.max() + 1], 0, 255).astype(np.uint8), "RGBA"), x + int(xs.min()), y + int(ys.min())

EYE_TAPER = 0.8          # kemiringan runcing ujung putih mata (px naik per px menjauhi ujung)
def eye_white_full(side):
    """Putih mata diperluas sampai ke balik goresan kelopak atas & bawah di seluruh bukaan mata (putih aslinya lebih kecil dari bukaan:
    ada baji warna kulit di sudut dan iris terpotong sebelum mencapai kelopak)."""
    import numpy as np, cv2
    parts = [_L(f"Eye_White_{side}"), _L(f"Eyelid_Upper_{side}"), _L(f"Eyelid_Lower_{side}")]
    x0 = min(p[1] for p in parts) - 6; y0 = min(p[2] for p in parts) - 6
    w = max(p[1] + p[0].width for p in parts) + 6 - x0; h = max(p[2] + p[0].height for p in parts) + 6 - y0
    wh, up, lo = [_grid(*p, w, h, x0, y0) for p in parts]
    Wm = wh[..., 3] > 128; iu = (up[..., 3] > 120) & (_lum(up) < 110); il = (lo[..., 3] > 120) & (_lum(lo) < 110)
    rows = np.arange(h)[:, None]; cols = np.arange(w)
    ub = np.where(iu.any(0), h - 1 - iu[::-1].argmax(0), -1); lt = np.where(il.any(0), il.argmax(0), -1)
    wx = np.where(Wm.any(0))[0]
    okc = (ub >= 0) & (lt >= 0) & (lt - ub > 1) & (cols >= wx.min() - 5) & (cols <= wx.max() + 5)
    fill = okc[None, :] & (rows >= ub[None, :] - 2) & (rows <= lt[None, :] + 2)
    wtop = np.where(Wm.any(0), Wm.argmax(0), 10 ** 6); wbot = np.where(Wm.any(0), h - 1 - Wm[::-1].argmax(0), -1)
    fill |= (ub >= 0)[None, :] & Wm.any(0)[None, :] & (rows >= ub[None, :] - 2) & (rows <= wtop[None, :]) & ((wtop - ub) < 9)[None, :]
    fill |= (lt >= 0)[None, :] & Wm.any(0)[None, :] & (rows <= lt[None, :] + 2) & (rows >= wbot[None, :]) & ((lt - wbot) < 9)[None, :]
    # perluasan TIDAK boleh keluar dari bentuk putih mata asli (selubung cembungnya + 2 px): di sudut dalam goresan kelopak tipis/terputus,
    # sehingga isian antar-kelopak menyembul ke kulit di luar mata
    core = (Wm & (_lum(wh) > 150)).astype(np.uint8)          # lapis putih asli juga memuat tepi berwarna kulit/gelap: itu bukan putih mata
    hull = np.zeros((h, w), np.uint8); pts = cv2.findNonZero(core); cv2.fillConvexPoly(hull, cv2.convexHull(pts), 1)
    # di luar bentuk putih asli, perluasan hanya boleh berada DI BALIK tinta kelopak (tak pernah tampak di kulit)
    # ...KECUALI ke atas: di bawah bulu mata atas putih (termasuk bayangan abu-abunya) harus penuh sampai ke balik tinta, kalau tidak
    # iris terpotong sebelum mencapai bulu mata dan tampak 'ditimpa' pita terang
    hcol = hull.any(0); htop = np.where(hcol, hull.argmax(0), -1)
    # di kedua ujung, perluasan ke atas MERUNCING (makin dekat ujung makin pendek): tanpa ini ujung putih di sudut mata jadi dinding tegak (kotak)
    hc = np.where(hcol)[0]; dend = np.minimum(cols - hc.min(), hc.max() - cols).astype(np.float32)
    allow = (hull > 0) | iu | il | (hcol[None, :] & (rows <= htop[None, :]) & (rows >= htop[None, :] - EYE_TAPER * dend[None, :]))
    fill &= allow; Wm = Wm & allow
    full = cv2.morphologyEx((Wm | fill).astype(np.uint8), cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5)))
    nf, labf, stf, _c = cv2.connectedComponentsWithStats(full, 8)
    full = (labf == 1 + int(np.argmax(stf[1:, 4]))) if nf > 1 else full > 0
    # warna: putih asli punya tepi gelap bersudut (poligon) -> hanya bagian terangnya yang dipakai sebagai acuan, sisanya diisi halus
    good = Wm & (_lum(wh) > 150)
    rgb = cv2.inpaint(np.clip(wh[..., :3], 0, 255).astype(np.uint8), (~good).astype(np.uint8), 4, cv2.INPAINT_TELEA).astype(np.float32)
    rgb = cv2.GaussianBlur(rgb, (0, 0), 1.5)
    al = cv2.GaussianBlur(full.astype(np.float32), (0, 0), 0.6) * 255.0 * full
    return _crop(np.dstack([rgb, al]), x0, y0)

def eye_closed_clean(side):
    """Mata tertutup: hanya goresan bulu mata gelapnya. Guratan pucat di sekelilingnya dibuang (lipatan kelopak sudah ada di Face)."""
    import numpy as np, cv2
    img, x, y = _L(f"Eye_Closed_{side}"); a = np.array(img).astype(np.float32)
    a[..., 3] *= np.clip((120.0 - _lum(a)) / 35.0, 0, 1)
    n, lab, st, _c = cv2.connectedComponentsWithStats((a[..., 3] > 60).astype(np.uint8), 8)
    if n > 2:
        big = st[1:, 4].max(); keep = np.zeros(lab.shape, bool)
        for k in range(1, n):
            if st[k, 4] >= 0.12 * big: keep |= lab == k
        a[..., 3] *= cv2.dilate(keep.astype(np.uint8), np.ones((5, 5), np.uint8))
    return _crop(a, x, y)

def _lip_line_bottom():
    """Tepi bawah garis gelap bibir atas (Upper_Lip) per kolom, koordinat karakter -> (array, x0)."""
    import numpy as np
    img, x, y = _L("Upper_Lip"); a = np.array(img).astype(np.float32)
    dark = (a[..., 3] > 120) & (_lum(a) < 80)
    bottom = np.full(a.shape[1], np.nan)
    for c in range(a.shape[1]):
        r = np.where(dark[:, c])[0]
        if len(r): bottom[c] = y + r.max() + 1.0
    idx = np.arange(a.shape[1]); ok = ~np.isnan(bottom)
    return np.interp(idx, idx[ok], bottom[ok]), x

def mouth_cavity():
    """Rongga mulut terbuka (gigi, lidah, garis tepi) dari gambar artist; bagian di atas garis bibir atas disembunyikan supaya di atas
    mulut hanya ada SATU garis dan tepi atas rongga tak pernah menyembul."""
    import numpy as np
    img, x, y = _L("Mouth_Inner_Open"); a = np.array(img).astype(np.float32)
    bottom, lx = _lip_line_bottom()
    rows = (np.arange(a.shape[0]) + y)[:, None]; k = np.clip(np.arange(a.shape[1]) + x - lx, 0, len(bottom) - 1)
    a[..., 3] *= np.clip(rows - bottom[k][None, :] + 2.0, 0, 1)
    return _crop(a, x, y)

def mouth_lower():
    """Bayangan bawah bibir (turun saat mulut membuka). Garis gelap bibir bawah DIBUANG: saat tertutup garis itu jadi garis kedua di bawah
    garis bibir atas; saat terbuka tepi bawah sudah digambar oleh rongga."""
    import numpy as np
    img, x, y = _L("Lower_Lip"); a = np.array(img).astype(np.float32)
    dark = (a[..., 3] > 100) & (_lum(a) < 90); top = dark[: a.shape[0] // 2]
    r = np.where(top.any(axis=1))[0]; cut = (r.max() if len(r) else 0) + 3
    a[..., 3] *= np.clip((np.arange(a.shape[0])[:, None] - cut) / 6.0, 0, 1)
    return _crop(a, x, y)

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
    ("eyewhite-r",         (lambda: eye_white_full("L"))),
    ("irides-r",           ["Iris_L", "Pupil_L", "Eye_Highlight_L"]),
    ("eyelash-r",          ["Eyelid_Lower_L", "Eyelid_Upper_L"]),      # cincin tinta mata (kelopak bawah + atas) - dipipihkan Fx saat berkedip
    ("facedetail-r 6",     (lambda: eye_closed_clean("L"))),           # gambar mata tertutup: dimunculkan Fx di akhir kedip
    ("eyewhite-l",         (lambda: eye_white_full("R"))),
    ("irides-l",           ["Iris_R", "Pupil_R", "Eye_Highlight_R"]),
    ("eyelash-l",          ["Eyelid_Lower_R", "Eyelid_Upper_R"]),
    ("facedetail-l 6",     (lambda: eye_closed_clean("R"))),
    ("facedetail 6",       mouth_cavity),                              # rongga: membuka dari garis bibir atas
    ("facedetail 7",       mouth_lower),                               # bayangan bawah bibir: turun saat membuka
    ("facedetail 8",       mouth_upper),                               # bibir + garis atas: acuan mulut (statis)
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
        if callable(src):
            img, x, y = src()
        elif isinstance(src, list):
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
        print(f"  + {name:14s} <- {src if not callable(src) else 'fungsi'}  ({img.width}x{img.height} @ {x},{y})")
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    psd.save(OUT)
    print("saved", OUT, f"{os.path.getsize(OUT)/1e6:.1f} MB")
    chk = PSDImage.open(OUT)
    print("verifikasi:", chk.size, len(list(chk)), "layer")

if __name__ == "__main__":
    main()

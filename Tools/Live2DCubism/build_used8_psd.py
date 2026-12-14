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

# Bulu mata yang sudah di-ACC pengguna (diedit manual): PNG berkanvas kotak mata (kiri-atas = OVR_XY di koordinat kanvas rakitan).
OVR = os.path.join(ROOT, "Tools", "Live2DCubism", "overrides", "used8"); OVR_XY = (740, 540)
for _n in ("Eyelid_Upper_R", "Eyelid_Lower_R"):
    _p = os.path.join(OVR, _n + ".png")
    if os.path.exists(_p): lay[_n] = dict(path=_p, x=OVR_XY[0], y=OVR_XY[1], approved=True)

# Mata KIRI-layar = cermin mata KANAN-layar (permintaan pengguna: kedua mata identik). Putih mata, kelopak, bayangan & mata tertutup dibalik;
# iris/pupil/kilap hanya dipindah (tidak dibalik) supaya kilap tetap di sisi yang sama. Set L2D_EYE_MIRROR=0 untuk kembali ke mata kiri asli.
EYE_MIRROR = os.environ.get("L2D_EYE_MIRROR", "1") != "0"
EYE_AXIS2 = 1998           # 2 x sumbu cermin (jumlah pusat-x kelopak/putih mata kiri + kanan asli: 1997..2000); beda tinggi kedua mata ~0 px
if EYE_MIRROR:
    for _n in ("Eye_White", "Eyelid_Upper", "Eyelid_Lower", "Eye_Closed", "Eye_Shadow"):
        _r = lay[_n + "_R"]; _w = Image.open(_r["path"]).width
        lay[_n + "_L"] = dict(_r, x=EYE_AXIS2 - _r["x"] - _w, flip=True)
    _ir = lay["Iris_R"]; _dx = (EYE_AXIS2 - _ir["x"] - Image.open(_ir["path"]).width) - _ir["x"]
    for _n in ("Iris", "Pupil", "Eye_Highlight"):
        _r = lay[_n + "_R"]; lay[_n + "_L"] = dict(_r, x=_r["x"] + _dx)

def load(n):
    im = Image.open(lay[n]["path"]).convert("RGBA")
    return im.transpose(Image.FLIP_LEFT_RIGHT) if lay[n].get("flip") else im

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

def _lum(a): return 0.3 * a[..., 0] + 0.59 * a[..., 1] + 0.11 * a[..., 2]

def _L(n): return load(n), lay[n]["x"], lay[n]["y"]

def _grid(img, x, y, w, h, x0, y0):
    out = np.zeros((h, w, 4), np.float32); a = np.array(img).astype(np.float32)
    xa, ya = max(x, x0), max(y, y0); xb, yb = min(x + a.shape[1], x0 + w), min(y + a.shape[0], y0 + h)
    if xb > xa and yb > ya: out[ya - y0:yb - y0, xa - x0:xb - x0] = a[ya - y:yb - y, xa - x:xb - x]
    return out

def _crop(a, x, y):
    ys, xs = np.where(a[..., 3] > 4)
    return Image.fromarray(np.clip(a[ys.min():ys.max() + 1, xs.min():xs.max() + 1], 0, 255).astype(np.uint8), "RGBA"), x + int(xs.min()), y + int(ys.min())

EYE_WHITE_TOP = 0.90     # kecerahan putih mata di tepi atas (1 = rata)
EYE_TAPER = 0.8          # kemiringan runcing ujung putih mata (px naik per px menjauhi ujung)
def eye_white_full(side):
    """Putih mata diperluas sampai ke balik goresan kelopak atas & bawah di seluruh bukaan mata (putih aslinya lebih kecil dari bukaan:
    ada baji warna kulit di sudut dan iris terpotong sebelum mencapai kelopak)."""
    import cv2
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
    # warna: lapis putih asli memuat kotak terang di bekas tempat iris + sisi abu-abu bersudut. Begitu iris bergeser, kotak itu tampak sebagai
    # 'kornea' yang menempel di iris. Diganti SATU warna putih dengan gradasi halus (sedikit lebih gelap ke atas, di bawah kelopak).
    good = Wm & (_lum(wh) > 150)
    px = wh[..., :3][good]; base = np.median(px[_lum(px) >= np.percentile(_lum(px), 60)], axis=0)
    fr = np.where(full.any(1))[0]; t = np.clip((rows - fr.min()) / max(1.0, fr.max() - fr.min()), 0, 1).astype(np.float32)
    rgb = np.broadcast_to(base[None, None, :] * (EYE_WHITE_TOP + (1.0 - EYE_WHITE_TOP) * np.clip(t / 0.6, 0, 1))[..., None], (h, w, 3)).astype(np.float32)
    al = cv2.GaussianBlur(full.astype(np.float32), (0, 0), 0.6) * 255.0 * full
    return _crop(np.dstack([rgb, al]), x0, y0)

def eye_closed_clean(side):
    """Mata tertutup: hanya goresan bulu mata gelapnya. Guratan pucat di sekelilingnya dibuang (lipatan kelopak sudah ada di Face)."""
    import cv2
    img, x, y = _L(f"Eye_Closed_{side}"); a = np.array(img).astype(np.float32)
    a[..., 3] *= np.clip((120.0 - _lum(a)) / 35.0, 0, 1)
    n, lab, st, _c = cv2.connectedComponentsWithStats((a[..., 3] > 60).astype(np.uint8), 8)
    if n > 2:
        big = st[1:, 4].max(); keep = np.zeros(lab.shape, bool)
        for k in range(1, n):
            if st[k, 4] >= 0.12 * big: keep |= lab == k
        a[..., 3] *= cv2.dilate(keep.astype(np.uint8), np.ones((5, 5), np.uint8))
    return _crop(a, x, y)


def _debright(img, lo=170.0, hi=205.0):
    """Buang piksel terang (kilap/serat putih) dari lapis tinta: di atas kulit pucat tak tampak, tetapi begitu lapis bergerak ke atas bayangan
    atau putih mata ia jadi serpihan putih."""
    a = np.array(img).astype(np.float32); a[..., 3] *= np.clip((hi - _lum(a)) / (hi - lo), 0, 1)
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")

def brow_clean(side):
    n = f"Eyebrow_{side}"; return _debright(load(n)), lay[n]["x"], lay[n]["y"]

EYE_SHADOW_ALPHA = 58.0  # kepekatan bayangan kelopak di atas putih mata/iris (0..255)
def eye_shadow_clean(side):
    """Bayangan kelopak: lapis aslinya bersekat-sekat (garis pemisah gelap + bulatan yang dicocokkan ke posisi iris diam). Saat iris bergerak
    atau mengecil, sekat & bulatan itu tampak sebagai bintik hitam/abu di putih mata. Diganti SATU pita rata bertepi lembut, warna sama."""
    import cv2
    img, x, y = _L(f"Eye_Shadow_{side}"); a = np.array(img).astype(np.float32); P = 8
    al = np.pad(a[..., 3], P); m = (al > 12).astype(np.uint8)
    m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (11, 11)))
    m = cv2.morphologyEx(m, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5)))
    col = np.median(a[a[..., 3] > 40][:, :3], axis=0)
    o = np.zeros(m.shape + (4,), np.float32); o[..., :3] = col; o[..., 3] = cv2.GaussianBlur(m.astype(np.float32), (0, 0), 1.6) * EYE_SHADOW_ALPHA
    return Image.fromarray(np.clip(o, 0, 255).astype(np.uint8), "RGBA"), x - P, y - P

def eye_lash_clean(side):
    """Cincin tinta mata = kelopak bawah + bayangan (bersih) + kelopak atas, tanpa serpihan putih."""
    def lid(n):          # versi yang di-ACC pengguna dipakai apa adanya
        return (load(n) if lay[n].get("approved") else _debright(load(n))), lay[n]["x"], lay[n]["y"]
    parts = [lid(f"Eyelid_Lower_{side}"), eye_shadow_clean(side), lid(f"Eyelid_Upper_{side}")]
    x0 = min(p[1] for p in parts); y0 = min(p[2] for p in parts)
    x1 = max(p[1] + p[0].width for p in parts); y1 = max(p[2] + p[0].height for p in parts)
    can = Image.new("RGBA", (x1 - x0, y1 - y0), (0, 0, 0, 0))
    for im, x, y in parts: can.alpha_composite(im, (x - x0, y - y0))
    return can, x0, y0

BROW_FILL_GROW = 7       # px: isian kulit di balik alis melebar sebesar ini dari tapak alis
def face_refill():
    """Kulit di BALIK alis diisi ulang. Di Face, tapak alis berisi sisa pemisahan (baji abu-abu gelap mengikuti bentuk alis); begitu alis naik/miring
    sisa itu tampak. Diisi dengan gradasi halus dari kulit sekelilingnya; garis panel wajah yang melintas di balik alis dipertahankan."""
    import cv2
    img, fx, fy = _L("Face"); a = np.array(img); rgb = np.ascontiguousarray(a[..., :3])
    mask = np.zeros(a.shape[:2], np.uint8)
    for s in ("L", "R"):
        b, bx, by = _L(f"Eyebrow_{s}"); ba = (np.array(b)[..., 3] > 10).astype(np.uint8)
        ox, oy = bx - fx, by - fy; hh, ww = ba.shape
        ya, xa = max(0, oy), max(0, ox); yb, xb = min(mask.shape[0], oy + hh), min(mask.shape[1], ox + ww)
        mask[ya:yb, xa:xb] |= ba[ya - oy:yb - oy, xa - ox:xb - ox]
    k = 2 * BROW_FILL_GROW + 1; mask = cv2.dilate(mask, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (k, k)))
    zone = cv2.dilate(mask, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (31, 31)))
    gray = cv2.cvtColor(rgb, cv2.COLOR_RGB2GRAY)
    bh = cv2.morphologyEx(gray, cv2.MORPH_BLACKHAT, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9)))      # garis tipis gelap
    line = (np.clip((bh.astype(np.float32) - 22.0) / 30.0, 0, 1)) * (zone > 0)
    hole = ((mask > 0) | (cv2.dilate((line > 0.05).astype(np.uint8), np.ones((5, 5), np.uint8)) > 0)) & (zone > 0) & (a[..., 3] > 0)
    # isian harmonik bertingkat (konvolusi ternormalisasi): tiap piksel lubang = rata-rata tertimbang kulit sah terdekat
    known = ((~hole) & (a[..., 3] > 200)).astype(np.float32); src = rgb.astype(np.float32) * known[..., None]
    fill = np.zeros_like(src); done = np.zeros(known.shape, bool)
    for sg in (3, 6, 12, 24, 48):
        w = cv2.GaussianBlur(known, (0, 0), sg); c = cv2.GaussianBlur(src, (0, 0), sg)
        ok = (w > 0.08) & ~done; fill[ok] = c[ok] / w[ok][:, None]; done |= ok
    fill[~done] = rgb.astype(np.float32)[~done]
    fill = cv2.GaussianBlur(fill, (0, 0), 3.0)
    soft = cv2.GaussianBlur((mask > 0).astype(np.float32), (0, 0), 2.0)[..., None] * done[..., None]           # tepi isian membaur
    keep = (line * (mask > 0))[..., None]                                                                       # garis panel dipertahankan
    out = rgb.astype(np.float32) * (1 - soft) + fill * soft
    out = out * (1 - keep) + rgb.astype(np.float32) * keep
    a[..., :3] = np.clip(out, 0, 255).astype(np.uint8)
    return Image.fromarray(a, "RGBA"), fx, fy

def _lip_line_bottom():
    """Tepi bawah garis gelap bibir atas (Mouth_Upper_Lip) per kolom -> (array, x0, kolom-yang-bergaris)."""
    img, x, y = _L("Mouth_Upper_Lip"); a = np.array(img).astype(np.float32)
    dark = (a[..., 3] > 120) & (_lum(a) < 95)
    bottom = np.full(a.shape[1], np.nan)
    for c in range(a.shape[1]):
        r = np.where(dark[:, c])[0]
        if len(r): bottom[c] = y + r.max() + 1.0
    idx = np.arange(a.shape[1]); ok = ~np.isnan(bottom)
    return np.interp(idx, idx[ok], bottom[ok]), x, ok

MOUTH_WIDTH = 0.94       # lebar rongga terhadap panjang garis bibir: ujung garis bibir melewati rongga (rongga selebar garis = sabit runcing 'joker')
MOUTH_LIP = 14.0          # tebal bibir bawah (px PSD asli) yang membingkai dasar rongga
MOUTH_DEPTH = 33.0       # kedalaman bukaan penuh di tengah mulut (px PSD asli); gambar terbuka artist tingginya 36 px
def mouth_cavity():
    """Rongga mulut DIGAMBAR ULANG dengan warna gambar terbuka artist (gigi, rongga, lidah, garis tepi). Gambar aslinya membuka ke atas dan
    ke bawah dari garis bibir dengan tepi atas melengkung; kalau diluruskan ke garis bibir, gigi & tepi bawahnya jadi 'V' runcing.
    Di sini: tepi atas tepat di balik garis bibir (diam = rongga menciut habis, mulut RAPAT, satu garis saja), gigi atas RATA, tepi bawah membulat."""
    import cv2
    img, x, y = _L("Mouth_Inner"); a = np.array(img).astype(np.float32); l = _lum(a); op = a[..., 3] > 200
    red = op & (a[..., 0] > a[..., 1] + 35)
    dark = np.median(a[red & (l < 80)][:, :3], axis=0); tongue = np.median(a[red & (l >= 80)][:, :3], axis=0)
    teeth = np.median(a[op & (l > 205)][:, :3], axis=0); edge = dark * 0.55
    bottom, lx, ok = _lip_line_bottom(); lc = np.where(ok)[0]
    line = cv2.GaussianBlur(bottom.astype(np.float32).reshape(1, -1), (0, 0), 2.5).ravel()
    S_ = 4; xa, xb = lx + int(lc.min()) + 2, lx + int(lc.max()) - 1; hw = 0.5 * (xb - xa) * MOUTH_WIDTH
    x0, x1 = int(round(0.5 * (xa + xb) - hw)), int(round(0.5 * (xa + xb) + hw)); y0 = int(line.min()) - 6; y1 = int(line.max() + MOUTH_DEPTH + MOUTH_LIP) + 6
    xs = x0 + (np.arange((x1 - x0) * S_) + 0.5) / S_; ys = (y0 + (np.arange((y1 - y0) * S_) + 0.5) / S_)[:, None]
    top = np.interp(xs, lx + np.arange(len(line)), line) - 2.0
    u = (xs - 0.5 * (x0 + x1)) / (0.5 * (x1 - x0)); # bentuk seperti Used#1/#3: sisi miring, dasar hampir RATA bersudut bulat (bukan sabit/lancip)
    d = MOUTH_DEPTH * np.clip(1.0 - np.abs(u) ** 2.2, 0, 1) ** 0.72        # busur halus dari sudut ke sudut (bukan kotak, bukan lancip)
    # dasar rongga diukur dari garis bibir yang DIRATAKAN (parabola), bukan dari lekuk 'M' garis bibir: kalau ikut lekuk, takik tengah bibir atas
    # terbawa ke bibir bawah dan jadi sudut tajam di titik terbawah
    tfit = np.polyval(np.polyfit(xs, top, 2), xs); d = np.maximum(tfit + d - top, 0.0) * (d > 0)
    cover = np.clip((ys - top[None, :]) * S_ / 2, 0, 1) * np.clip((top[None, :] + d[None, :] - ys) * S_ / 2, 0, 1) * (d > 0.6)[None, :]
    t = np.clip((ys - top[None, :]) / np.maximum(d[None, :], 1e-3), 0, 1); dep = ys - top[None, :]
    tw = np.clip((t - (0.74 + 0.9 * u * u)[None, :]) / 0.07, 0, 1) * (np.abs(u) < 0.55)[None, :]   # lidah: gundukan KECIL di dasar-tengah
    rgb = dark[None, None, :] * (1 - tw[..., None]) + tongue[None, None, :] * tw[..., None]
    th = (0.30 * MOUTH_DEPTH * np.clip(1.0 - np.abs(u) ** 4, 0, 1))[None, :]                # gigi atas: pita rata jelas, menipis ke sudut
    tk = np.clip((th - dep) / 0.8, 0, 1) * (np.abs(u) < 0.90)[None, :] * (d[None, :] > th * 1.4)
    rgb = rgb * (1 - tk[..., None]) + (teeth[None, None, :] * (1.0 - 0.10 * np.clip(dep / np.maximum(th, 1e-3), 0, 1))[..., None]) * tk[..., None]
    # BIBIR BAWAH = garis bibir atas itu sendiri (goresan, warna, tebal & ujung meruncing yang sama), dibalik tegak dan dipasang mengikuti dasar rongga
    # dari sudut ke sudut. Tebalnya sedikit dilebihkan karena rongga dimampatkan tegak saat mulut hanya setengah terbuka.
    LIPK = 1.3
    uimg, _ux, uy = _L("Mouth_Upper_Lip"); A = np.array(uimg).astype(np.float32); A[..., :3] *= A[..., 3:4] / 255.0                 # garis bibir atas, premultiplied
    below = ys - (top[None, :] + d[None, :])                                                # > 0 = di bawah dasar rongga
    xsrc = (0.5 * (xa + xb) + u * 0.5 * (xb - xa)) - lx                                     # kolom sumber: seluruh panjang garis -> lebar rongga
    ybs = np.interp(xsrc, np.arange(len(line)), line) - uy                                  # tepi bawah goresan gelap (baris lokal sumber)
    mx = np.broadcast_to(xsrc[None, :], below.shape).astype(np.float32)
    my = (ybs[None, :] - 1.0 - below / LIPK).astype(np.float32)
    Lw = cv2.remap(A, mx, my, cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=0)
    Lw *= ((np.abs(u) < 1.0) & (d > 0.3))[None, :, None]
    La = Lw[..., 3] / 255.0
    P = rgb * cover[..., None] * (1 - La[..., None]) + Lw[..., :3]
    cover = La + cover * (1 - La)
    o = np.dstack([P, cover * 255.0]).astype(np.float32)
    o = cv2.resize(o, (x1 - x0, y1 - y0), interpolation=cv2.INTER_AREA)
    al = o[..., 3:4]; o[..., :3] = np.where(al > 0.5, o[..., :3] * 255.0 / np.maximum(al, 0.5), 0)
    return _crop(o, x0, y0)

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
    ("face",             (lambda: face_refill()), "face"),
    # mata karakter-kanan (layar kiri)
    ("eyewhite-r",       (lambda: eye_white_full("L")), "eyeWhiteR"),
    ("irides-r",         ["Iris_L", "Pupil_L", "Eye_Highlight_L"], "irisR"),
    ("eyelash-r",        (lambda: eye_lash_clean("L")), "lashR"),     # cincin tinta mata: dipipihkan Fx saat berkedip
    ("facedetail-r 6",   (lambda: eye_closed_clean("L")), "closedR"),              # gambar mata tertutup: dimunculkan Fx di akhir kedip
    # mata karakter-kiri (layar kanan)
    ("eyewhite-l",       (lambda: eye_white_full("R")), "eyeWhiteL"),
    ("irides-l",         ["Iris_R", "Pupil_R", "Eye_Highlight_R"], "irisL"),
    ("eyelash-l",        (lambda: eye_lash_clean("R")), "lashL"),
    ("facedetail-l 6",   (lambda: eye_closed_clean("R")), "closedL"),
    # mulut
    # mulut jalur baru: rongga membuka ke bawah dari garis bibir atas (diam = rapat); bibir bawah turun; garis bibir atas = acuan
    ("facedetail 11",    mouth_cavity,       "mouthCavity"),
    ("facedetail 5",     "Mouth_Lower_Lip",  "mouthLower"),
    ("facedetail 12",    "Mouth_Upper_Lip",  "mouthRef"),
    ("eyebrow-r",        (lambda: brow_clean("L")), None),
    ("eyebrow-l",        (lambda: brow_clean("R")), None),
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
        if callable(src): img, x, y = src()
        elif src == "@mouth_closed": img, x, y = mouth_closed()
        elif isinstance(src, list): img, x, y = merge(src)
        else: img, x, y = load(src), lay[src]["x"], lay[src]["y"]
        img = scaled(img); x = round(x * SCALE); y = round(y * SCALE)
        psd.append(PixelLayer.frompil(img, psd, name, top=y, left=x))
        if role: roles.setdefault(role, []).append(name)
        print(f"  + {name:16s} <- {(str(src) if not callable(src) else 'fungsi'):28s} ({img.width}x{img.height} @ {x},{y})")
    # urutan lengan: sleeve (atas) dulu -> tangan, agar parts[0] = lengan atas
    for k in ("armR", "armL"): roles[k] = list(reversed(roles[k]))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    psd.save(OUT)
    json.dump(dict(roles=roles, canvas=dict(w=W, h=H, scale=SCALE)), open(ROLES, "w", encoding="utf8"), indent=1)
    print("saved", OUT, f"{os.path.getsize(OUT)/1e6:.1f} MB", f"canvas {W}x{H}")

if __name__ == "__main__":
    main()

"""
Merakit PSD khusus Cubism/PSD2Live untuk karakter "Used#3" (Assets/Design/Live2D/Used#3/Used#3.psd) - konsep sama dengan Ethrakidz/Used#8.
 - Layer dibaca langsung dari PSD (psd-tools) dan di-cache sebagai PNG di Tools/Live2DCubism/work/used3 (di luar Assets).
 - nama layer = tag PSD2Live; data "_L" (layar kiri) = karakter KANAN ("-r"), "_R" = karakter KIRI ("-l").
 - telinga, rambut, hiasan kepala, leher dsb. = `facedetail` (satu deformer dengan wajah).
 - MATA DIPERBAIKI: putih mata (yang jadi mask iris) diperluas ke bawah garis kelopak/bulu mata (bagian yang tertutup goresan kelopak),
   sehingga iris tidak terpotong tepi poligon putih mata yang aneh dan tidak muncul celah saat bergerak. Bayangan mata digabung ke kelopak atas.
 - mulut terbuka (rongga + gigi) disintesis; mulut tertutup = Mouth_Open + garis bibir atas.
 - kanvas dipotong 2091x4700 px (rasio = 590x1326) lalu diskala (L2D_SCALE, default 0.6667) agar atlas 4096 cukup.
Hasil: out/Used3_Cubism.psd dan out/Used3_roles.json.
"""
import json, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Design", "Live2D", "Used#3", "Used#3.psd")
WORK = os.path.join(ROOT, "Tools", "Live2DCubism", "work", "used3")
OUT = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "Used3_Cubism.psd")
ROLES = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "Used3_roles.json")

CX, CY, CW, CH = 700, 88, 2091, 4700               # kotak potong di koordinat PSD asli (3500x7000); rasio CW:CH = 590:1326
SCALE = float(os.environ.get("L2D_SCALE", "0.6667"))
W, H = round(CW * SCALE), round(CH * SCALE)

def export_layers():
    """Ekspor tiap layer piksel ke PNG + layers.json (hanya bila PSD lebih baru dari cache)."""
    meta_path = os.path.join(WORK, "layers.json")
    if os.path.isfile(meta_path) and os.path.getmtime(meta_path) > os.path.getmtime(SRC):
        return json.load(open(meta_path))
    os.makedirs(WORK, exist_ok=True)
    for f in os.listdir(WORK):
        if f.endswith(".png"): os.remove(os.path.join(WORK, f))     # buang sisa layer lama
    psd = PSDImage.open(SRC); meta = {}
    def walk(g):
        for l in g:
            if l.is_group(): walk(l); continue
            im = l.topil()
            if im is None: continue
            im = im.convert("RGBA"); b = l.bbox
            nm = l.name.replace("=PNG", "").strip()      # user menamai layer 'Nama=PNG' (plugin export) -> nama bersih
            im.save(os.path.join(WORK, nm + ".png"))
            meta[nm] = dict(x=b[0], y=b[1], w=im.width, h=im.height, order=len(meta))
    walk(psd)
    json.dump(meta, open(meta_path, "w"), indent=1)
    return meta

META = export_layers()
lay = {n: dict(path=os.path.join(WORK, n + ".png"), x=m["x"] - CX, y=m["y"] - CY) for n, m in META.items()}
def load(n): return Image.open(lay[n]["path"]).convert("RGBA")

def merge(names):
    x0 = min(lay[n]["x"] for n in names); y0 = min(lay[n]["y"] for n in names)
    x1 = max(lay[n]["x"] + load(n).width for n in names); y1 = max(lay[n]["y"] + load(n).height for n in names)
    can = Image.new("RGBA", (x1 - x0, y1 - y0), (0, 0, 0, 0))
    for n in names: can.alpha_composite(load(n), (lay[n]["x"] - x0, lay[n]["y"] - y0))
    return can, x0, y0

# ----------------------------------------------------------------------------------------------- mata
def eye_white_extended(side):
    """
    Putih mata + perluasan yang TERSEMBUNYI di bawah goresan kelopak (Eyelid_Upper/Lower/Eye_Shadow).
    Tampilan diam tidak berubah, tetapi batas putih mata (= mask iris) kini jatuh di bawah goresan kelopak, bukan di tengah mata.
    """
    ew, ex, ey = load(f"Eye_White_{side}"), lay[f"Eye_White_{side}"]["x"], lay[f"Eye_White_{side}"]["y"]
    pad = 16
    x0, y0 = ex - pad, ey - pad; w, h = ew.width + 2 * pad, ew.height + 2 * pad
    base = Image.new("RGBA", (w, h), (0, 0, 0, 0)); base.alpha_composite(ew, (pad, pad))
    cover = Image.new("RGBA", (w, h), (0, 0, 0, 0))             # gabungan goresan kelopak yang menutup mata
    for n in (f"Eyelid_Upper_{side}", f"Eyelid_Lower_{side}", f"Eye_Shadow_{side}"):
        im = load(n); cover.alpha_composite(im, (lay[n]["x"] - x0, lay[n]["y"] - y0))
    a_w = np.array(base)[..., 3] > 20
    a_c = np.array(cover)[..., 3] > 150                          # piksel yang pasti tertutup goresan
    import cv2
    k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (13, 13))
    grown = cv2.dilate(a_w.astype(np.uint8), k) > 0              # putih mata dibesarkan ~6 px
    # perluasan hanya di tempat yang tertutup goresan (tidak terlihat), ditambah isi lubang kecil di dalam
    ext = grown & (a_c | a_w)
    ext = cv2.morphologyEx(ext.astype(np.uint8), cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9))) > 0
    # bentuk dibulatkan (tanpa sudut poligon AI), tetap mencakup bentuk asli
    soft = cv2.GaussianBlur(ext.astype(np.float32), (0, 0), 3.0) > 0.5
    ext = ext | soft | a_w
    # WARNA DIBUAT ULANG: sclera asli punya kotak abu-abu bersudut tajam (artefak gambar) yang terlihat saat iris bergeser.
    # Diganti gradasi halus: putih-hangat di bawah, bayangan lembut di bawah kelopak atas, sudut luar sedikit gelap.
    ys, xs = np.where(ext)
    ya, yb, xa, xb = ys.min(), ys.max(), xs.min(), xs.max()
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    v = np.clip((yy - ya) / max(1, yb - ya), 0, 1); u = np.clip((xx - xa) / max(1, xb - xa), 0, 1)
    def sm(e0, e1, t):
        t = np.clip((t - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)
    base = np.array([250, 239, 233], np.float32); top = np.array([206, 190, 188], np.float32); corner = np.array([196, 176, 172], np.float32)
    top_w = 1.0 - sm(0.0, 0.62, v)                                  # bayangan di bawah kelopak atas
    outer = u if side == "R" else 1.0 - u                            # sisi luar mata: R-layar = kanan, L-layar = kiri
    inner = 1.0 - outer
    cor_w = np.maximum(sm(0.72, 1.0, outer) * 0.9, sm(0.82, 1.0, inner) * 0.35)
    col = base[None, None, :] * (1 - top_w[..., None] * 0.9) + top[None, None, :] * (top_w[..., None] * 0.9)
    col = col * (1 - cor_w[..., None]) + corner[None, None, :] * cor_w[..., None]
    col = cv2.GaussianBlur(col, (0, 0), 1.2)
    out = np.dstack([np.clip(col, 0, 255).astype(np.uint8), (ext * 255).astype(np.uint8)])
    alpha = Image.fromarray(out[..., 3], "L").filter(ImageFilter.GaussianBlur(0.9))
    o = Image.fromarray(out[..., :3], "RGB").convert("RGBA"); o.putalpha(alpha)
    return o, x0, y0


def _lum(a): return 0.3 * a[..., 0] + 0.59 * a[..., 1] + 0.11 * a[..., 2]

def split_dark(img, lo=95.0, hi=150.0):
    """Pisahkan layer jadi (gelap, terang) dengan mask halus; gelap + terang = aslinya (tanpa tepi bergerigi)."""
    a = np.array(img).astype(np.float32)
    m = np.clip((hi - _lum(a)) / (hi - lo), 0, 1)
    d = a.copy(); l = a.copy()
    d[..., 3] = a[..., 3] * m; l[..., 3] = a[..., 3] * (1 - m)
    return Image.fromarray(d.astype(np.uint8), "RGBA"), Image.fromarray(l.astype(np.uint8), "RGBA")

def paste_at(parts):
    """parts: [(img, x, y)] -> (kanvas gabungan, x0, y0)"""
    x0 = min(p[1] for p in parts); y0 = min(p[2] for p in parts)
    x1 = max(p[1] + p[0].width for p in parts); y1 = max(p[2] + p[0].height for p in parts)
    can = Image.new("RGBA", (x1 - x0, y1 - y0), (0, 0, 0, 0))
    for im, x, y in parts: can.alpha_composite(im, (x - x0, y - y0))
    return can, x0, y0

def eye_parts(side):
    """Semua bagian mata satu sisi, sudah dipisah supaya tiap lapis berperilaku benar saat kedip."""
    L = lambda n: (load(n), lay[n]["x"], lay[n]["y"])
    up, upx, upy = L(f"Eyelid_Upper_{side}"); lo, lox, loy = L(f"Eyelid_Lower_{side}"); cl, clx, cly = L(f"Eye_Closed_{side}")
    up_d, up_l = split_dark(up, 95, 150)          # garis bulu mata utama (gelap) | lipatan kelopak + kilau pucat (statis)
    lo_d, lo_l = split_dark(lo, 105, 160)         # garis kelopak bawah (gelap)  | bulan sabit putih garis air (ikut putih mata)
    cl_d, _ = split_dark(cl, 110, 150)            # mata tertutup: HANYA garis gelap utama (guratan pucat dobel dibuang)
    # buang serpihan gelap kecil pada mata tertutup (hanya komponen terbesar + yang menyentuhnya)
    import cv2
    a = np.array(cl_d); m = (a[..., 3] > 40).astype(np.uint8)
    n, lab, st, _c = cv2.connectedComponentsWithStats(m, 8)
    if n > 1:
        big = 1 + int(np.argmax(st[1:, 4])); keep = np.isin(lab, [i for i in range(1, n) if st[i, 4] >= 0.12 * st[big, 4]])
        a[..., 3] = np.where(keep, a[..., 3], 0); cl_d = Image.fromarray(a, "RGBA")
    ew, ewx, ewy = eye_white_extended(side)
    white, wx, wy = paste_at([(ew, ewx, ewy), (lo_l, lox, loy)])
    shadow = (load(f"Eye_Shadow_{side}"), lay[f"Eye_Shadow_{side}"]["x"], lay[f"Eye_Shadow_{side}"]["y"])
    lash, lx, ly = paste_at([shadow, (up_d, upx, upy)])
    return dict(white=(white, wx, wy), lid=(lo_d, lox, loy), lash=(lash, lx, ly), crease=(up_l, upx, upy), closed=(cl_d, clx, cly))

def _L(n): return load(n), lay[n]["x"], lay[n]["y"]

def _grid(img, x, y, w, h, x0, y0):
    out = np.zeros((h, w, 4), np.float32); a = np.array(img).astype(np.float32)
    xa, ya = max(x, x0), max(y, y0); xb, yb = min(x + a.shape[1], x0 + w), min(y + a.shape[0], y0 + h)
    if xb > xa and yb > ya: out[ya - y0:yb - y0, xa - x0:xb - x0] = a[ya - y:yb - y, xa - x:xb - x]
    return out

def eye_white_full(side):
    """Putih mata user, DIPERLUAS sampai ke balik goresan kelopak atas & bawah di seluruh bukaan mata. Putih aslinya lebih kecil dari
    bukaan, jadi ada baji warna kulit di antara putih mata dan bulu mata (terutama di sudut) dan iris terpotong sebelum mencapai kelopak."""
    import cv2
    parts = [_L(f"Eye_White_{side}"), _L(f"Eyelid_Upper_{side}"), _L(f"Eyelid_Lower_{side}")]
    x0 = min(p[1] for p in parts) - 6; y0 = min(p[2] for p in parts) - 6
    w = max(p[1] + p[0].width for p in parts) + 6 - x0; h = max(p[2] + p[0].height for p in parts) + 6 - y0
    wh, up, lo = [_grid(*p, w, h, x0, y0) for p in parts]
    W = wh[..., 3] > 128; iu = (up[..., 3] > 120) & (_lum(up) < 140); il = (lo[..., 3] > 120) & (_lum(lo) < 150)
    rows = np.arange(h)[:, None]; cols = np.arange(w)
    ub = np.where(iu.any(0), h - 1 - iu[::-1].argmax(0), -1); lt = np.where(il.any(0), il.argmax(0), -1)
    wx = np.where(W.any(0))[0]
    okc = (ub >= 0) & (lt >= 0) & (lt - ub > 1) & (cols >= wx.min() - 5) & (cols <= wx.max() + 5)
    fill = okc[None, :] & (rows >= ub[None, :] - 2) & (rows <= lt[None, :] + 2)
    # di kolom yang punya putih asli: sambungkan putih ke goresan terdekat di atas/bawahnya (celah tipis warna kulit)
    wtop = np.where(W.any(0), W.argmax(0), 10 ** 6); wbot = np.where(W.any(0), h - 1 - W[::-1].argmax(0), -1)
    fill |= (ub >= 0)[None, :] & W.any(0)[None, :] & (rows >= ub[None, :] - 2) & (rows <= wtop[None, :]) & ((wtop - ub) < 9)[None, :]
    fill |= (lt >= 0)[None, :] & W.any(0)[None, :] & (rows <= lt[None, :] + 2) & (rows >= wbot[None, :]) & ((lt - wbot) < 9)[None, :]
    full = W | fill
    # serpihan putih di luar sudut mata (di antara goresan sayap) dibuang: bukaan morfologi lalu komponen terbesar
    full = cv2.morphologyEx(full.astype(np.uint8), cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5)))
    nf, labf, stf, _c = cv2.connectedComponentsWithStats(full, 8)
    full = (labf == 1 + int(np.argmax(stf[1:, 4]))) if nf > 1 else full > 0
    rgb = cv2.inpaint(np.clip(wh[..., :3], 0, 255).astype(np.uint8), (~W).astype(np.uint8), 4, cv2.INPAINT_TELEA).astype(np.float32)
    near = cv2.dilate(full.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    al = np.maximum(wh[..., 3] * near, cv2.GaussianBlur(full.astype(np.float32), (0, 0), 0.6) * 255.0 * full)
    out = np.dstack([rgb, al]); ys, xs = np.where(al > 4)
    return Image.fromarray(np.clip(out[ys.min():ys.max() + 1, xs.min():xs.max() + 1], 0, 255).astype(np.uint8), "RGBA"), x0 + int(xs.min()), y0 + int(ys.min())

def eye_closed_clean(side):
    """Mata tertutup: hanya goresan bulu mata utama. Guratan tipis terputus-putus di sekitarnya (lipatan dobel) dibuang - lipatan kelopak
    sudah ada di lapis Eyelid_Crease, jadi guratan itu membuat mata terpejam tampak berantakan."""
    import cv2
    img, x, y = _L(f"Eye_Closed_{side}"); a = np.array(img)
    n, lab, st, _c = cv2.connectedComponentsWithStats((a[..., 3] > 40).astype(np.uint8), 8)
    if n > 2:
        big = 1 + int(np.argmax(st[1:, 4])); keep = cv2.dilate((lab == big).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
        a[..., 3] = np.where(keep, a[..., 3], 0)
    ys, xs = np.where(a[..., 3] > 4)
    return Image.fromarray(a[ys.min():ys.max() + 1, xs.min():xs.max() + 1], "RGBA"), x + int(xs.min()), y + int(ys.min())

def crease_clean(side):
    """Lipatan kelopak: hanya goresan utamanya. Goresan pendek lepas di ujung dalam mata terbaca sebagai garis nyasar."""
    import cv2
    img, x, y = _L(f"Eyelid_Crease_{side}"); a = np.array(img)
    n, lab, st, _c = cv2.connectedComponentsWithStats((a[..., 3] > 40).astype(np.uint8), 8)
    if n > 2:
        big = st[1:, 4].max(); keep = np.zeros(lab.shape, bool)
        for k in range(1, n):
            if st[k, 4] >= 0.13 * big: keep |= lab == k
        a[..., 3] = np.where(cv2.dilate(keep.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0, a[..., 3], 0)
    ys, xs = np.where(a[..., 3] > 4)
    return Image.fromarray(a[ys.min():ys.max() + 1, xs.min():xs.max() + 1], "RGBA"), x + int(xs.min()), y + int(ys.min())

def eyebrow_clean(name):
    """Alis: hanya pigmen gelapnya. Lapis asli membawa bidang kulit di sekeliling alis yang ikut bergerak dan terlihat sebagai tambalan."""
    import cv2
    img, x, y = _L(name); a = np.array(img).astype(np.float32)
    a[..., 3] *= np.clip((150.0 - _lum(a)) / 40.0, 0, 1)
    n, lab, st, _c = cv2.connectedComponentsWithStats((a[..., 3] > 40).astype(np.uint8), 8)
    if n > 2:
        big = st[1:, 4].max(); keep = np.zeros(lab.shape, bool)
        for k in range(1, n):
            if st[k, 4] >= 0.05 * big: keep |= lab == k
        a[..., 3] *= cv2.dilate(keep.astype(np.uint8), np.ones((3, 3), np.uint8))
    ys, xs = np.where(a[..., 3] > 4)
    return Image.fromarray(np.clip(a[ys.min():ys.max() + 1, xs.min():xs.max() + 1], 0, 255).astype(np.uint8), "RGBA"), x + int(xs.min()), y + int(ys.min())

def face_clean():
    """Wajah: sisa guratan gelap tipis di rongga mata (bekas garis kelopak pada gambar dasar) dihapus -> kulit kelopak bersih saat terpejam."""
    import cv2
    img, x, y = _L("Face"); a = np.array(img); rgb = a[..., :3].copy(); lum = _lum(rgb.astype(np.float32))
    mask = np.zeros(lum.shape, np.uint8)
    for side in ("L", "R"):
        ns = [f"Eyelid_Upper_{side}", f"Eyelid_Lower_{side}", f"Eye_Closed_{side}", f"Eye_White_{side}"]
        bx0 = min(lay[n]["x"] for n in ns) - x - 8; by0 = min(lay[n]["y"] for n in ns) - y + 4
        bx1 = max(lay[n]["x"] + load(n).width for n in ns) - x + 8; by1 = max(lay[n]["y"] + load(n).height for n in ns) - y + 2
        sub = lum[by0:by1, bx0:bx1]; ref = cv2.GaussianBlur(sub, (0, 0), 7.0)
        mask[by0:by1, bx0:bx1] = cv2.dilate(((ref - sub) > 7.0).astype(np.uint8), np.ones((3, 3), np.uint8))
    a[..., :3] = cv2.inpaint(rgb, mask, 4, cv2.INPAINT_TELEA)
    return Image.fromarray(a, "RGBA"), x, y

def teeth_band():
    """Gigi atas sebagai PITA yang menempel langsung di tepi atas rongga (di balik garis bibir atas), menipis ke sudut. Gigi aslinya hanya
    serpihan 3 px berlekuk V: saat mulut terbuka lebar (tertawa) serpihan itu melorot dan terlihat terlepas dari bibir atas."""
    import cv2
    img, x, y = cut_above_line(load("Mouth_Inner"), lay["Mouth_Inner"]["x"], lay["Mouth_Inner"]["y"])
    a = np.array(img).astype(np.float32); h, w = a.shape[:2]; al = a[..., 3]
    has = (al > 128).any(0); top = np.where(has, (al > 128).argmax(0), 0).astype(np.float32)
    xs = np.where(has)[0]; cx = 0.5 * (xs.min() + xs.max()); half = 0.5 * (xs.max() - xs.min())
    u = np.clip(np.abs(np.arange(w) - cx) / (0.90 * half), 0, 1); th = 8.0 * (1.0 - u ** 2.6)
    # tepi BAWAH gigi = lengkung mulus (parabola), tidak ikut lekuk V bibir atas -> tak ada ujung runcing di tengah
    smooth = np.polyval(np.polyfit(xs.astype(np.float32), top[xs], 2), np.arange(w)); bot = smooth + th
    rows = np.arange(h)[:, None]; d = rows - top[None, :]
    ta = np.clip(bot[None, :] - rows, 0, 1) * (d >= -0.5) * has[None, :] * (al / 255.0)
    shade = np.clip((rows - (bot[None, :] - 2.2)) / 2.2, 0, 1)[..., None]
    col = np.array([244, 236, 230], np.float32) * (1 - shade) + np.array([214, 196, 192], np.float32) * shade
    out = np.dstack([np.broadcast_to(col, (h, w, 3)), ta * 255.0]); ys, xx = np.where(out[..., 3] > 4)
    return Image.fromarray(np.clip(out[ys.min():ys.max() + 1, xx.min():xx.max() + 1], 0, 255).astype(np.uint8), "RGBA"), x + int(xx.min()), y + int(ys.min())

# ----------------------------------------------------------------------------------------------- mulut
def mouth_lips_only():
    """Mulut tertutup: bibir saja. Latar kulit Mouth_Open dihapus (selisih warna thd kulit sekitar) -> tak ada tepi kotak/poligon."""
    im = load("Mouth_Open"); a = np.array(im).astype(np.float32)
    al = a[..., 3] > 200
    ys, xs = np.where(al)
    # kulit acuan: median piksel di tepi poligon (lingkar 6 px terluar)
    import cv2
    er = cv2.erode(al.astype(np.uint8), np.ones((13, 13), np.uint8)) > 0
    ring = al & ~er
    skin = np.median(a[..., :3][ring], axis=0)
    dist = np.sqrt(((a[..., :3] - skin) ** 2).sum(axis=2))
    k = np.clip((dist - 14.0) / 26.0, 0, 1)
    k = cv2.GaussianBlur(k, (0, 0), 0.7)
    a[..., 3] = a[..., 3] * k
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"), lay["Mouth_Open"]["x"], lay["Mouth_Open"]["y"]

def mouth_open_inner():
    """Rongga mulut terbuka berbentuk lensa (sudut lancip seperti bibir asli): gigi atas, rongga gelap, lidah. Garis bibirnya dibuat PSD2Live."""
    lips, lx, ly = mouth_lips_only()
    a = np.array(lips)[..., 3] > 60
    ys, xs = np.where(a)
    x0, x1 = xs.min(), xs.max()
    # garis tengah bibir = baris tergelap rata-rata
    rgb = np.array(lips)[..., :3].astype(np.float32); lum = _lum(rgb)
    prof = np.where(a, lum, 255).mean(axis=1); cy = int(np.argmin(prof))
    cx = (x0 + x1) // 2; half_w = int((x1 - x0) * 0.40); h = 25                 # tinggi bukaan penuh (piksel PSD asli)
    S = 4; pad = 6
    W_, H_ = (2 * half_w + 2 * pad) * S, (2 * h + 2 * pad) * S
    ox, oy = W_ // 2, H_ // 2
    xx = (np.arange(W_) - ox) / S; yy = (np.arange(H_) - oy) / S
    X, Y = np.meshgrid(xx, yy)
    t = np.clip(np.abs(X) / half_w, 0, 1)
    prof_ = (1 - t ** 1.6)                                                        # lensa: lancip di sudut
    top = -0.55 * h * prof_; bot = 0.62 * h * prof_                               # atas lebih dangkal dari bawah
    inside = (Y >= top) & (Y <= bot) & (np.abs(X) <= half_w)
    v = np.clip((Y - top) / np.maximum(1e-3, bot - top), 0, 1)                   # 0 = atas, 1 = bawah
    cav = np.array([112, 36, 44], np.float32); tongue = np.array([158, 64, 74], np.float32); teeth = np.array([238, 228, 222], np.float32)
    col = np.tile(cav, (H_, W_, 1))
    tw = np.clip((v - 0.52) / 0.3, 0, 1) * np.clip(1 - np.abs(X) / (half_w * 0.62), 0, 1)       # lidah di bawah-tengah
    col = col * (1 - tw[..., None]) + tongue * tw[..., None]
    gw = np.clip(1 - (v - 0.08) / 0.40, 0, 1) ** 0.6 * np.clip(1 - np.abs(X) / (half_w * 0.9), 0, 1) ** 0.5   # gigi atas
    col = col * (1 - gw[..., None] * 0.97) + teeth * gw[..., None] * 0.97
    img = Image.fromarray(np.dstack([np.clip(col, 0, 255), inside * 255]).astype(np.uint8), "RGBA")
    img = img.resize((W_ // S, H_ // S), Image.LANCZOS)
    return img, lx + cx - (half_w + pad), ly + cy - (h + pad)

# ----------------------------------------------------------------------------------------------- susunan
EYE_CACHE = {}
REF = {}
def ref_layers():
    """Mata & mulut dari gambar acuan user (Downloads), diekstrak jadi lapisan oleh ref_art.py (koordinat PSD asli)."""
    if REF: return REF
    import ref_art as ra
    from register_ref import register
    ra._prepare_tiles()
    box_e = (1700, 590, 2060, 790); box_m = (1400, 760, 2100, 1150)
    ro = register(os.path.join(ra.R, "eye_0.png"), box_e, [3.26]); rc = register(os.path.join(ra.R, "eye_5.png"), box_e, [3.26])
    e = ra.build_eye_right(ro, rc); e.pop("_debug", None)
    # mata kiri-layar = cermin mata kanan-layar terhadap garis tengah antara pusat kedua mata asli
    cR = lay["Eye_White_R"]["x"] + load("Eye_White_R").width / 2 + CX
    cL = lay["Eye_White_L"]["x"] + load("Eye_White_L").width / 2 + CX
    axis = (cR + cL) / 2
    REF["R"] = e
    REF["L"] = {k: (ra.mirror_layer(v[0], v[1], v[2], axis)[0], ra.mirror_layer(v[0], v[1], v[2], axis)[1], v[2]) for k, v in e.items()}
    mr = [x / 100 for x in range(150, 200, 2)]
    m = ra.build_mouth(register(os.path.join(ra.R, "mouth2_0.png"), box_m, mr), register(os.path.join(ra.R, "mouth1_4.png"), box_m, mr))
    REF["mouth"] = m
    return REF

def Eyes(side, tag):
    # Lapisan MATA dari PSD user (sudah berlapis rapi): putih -> iris(+pupil+kilau) -> cincin tinta (bayangan + bulu mata atas + garis bawah)
    # -> lipatan kelopak (statis) -> mata tertutup (paling atas; dimunculkan Live2DCubismFx di akhir kedip lewat skala geometri, bukan alpha).
    return [
        (f"eyewhite-{tag}", (lambda: eye_white_full(side)), f"eyeWhite{tag.upper()}"),
        (f"irides-{tag}", [f"Iris_{side}", f"Pupil_{side}", f"Eye_Highlight_{side}"], f"iris{tag.upper()}"),
        (f"eyelash-{tag}", [f"Eye_Shadow_{side}", f"Eyelid_Lower_{side}", f"Eyelid_Upper_{side}"], f"lash{tag.upper()}"),
        (f"facedetail-{tag} 5", (lambda: crease_clean(side)), None),
        (f"facedetail-{tag} 6", (lambda: eye_closed_clean(side)), f"closed{tag.upper()}"),    # tag facedetail (bukan eye_close: tag itu dikunci PSD2Live ke opasitas ParamEyeOpen)
    ]

def Arm(side, tag, parts):
    return [(f"handwear-{tag} {i + 1}", n, f"arm{tag.upper()}") for i, n in enumerate(parts)]

STACK = (
    [("facedetail 2", "Hair_Back", "hairBack"),
     ("neckwear 1", "Collar_Back", None),
     ("facedetail 3", "Neck", "neck"),
     ("topwear", "Clothes", "clothes"),
     ("facedetail 4", "Hairpin_L1", None), ("facedetail 5", "Hairpin_L2", None),
     ("facedetail 6", "Hairpin_R_Dangle", "dangle"), ("facedetail 7", "Hairpin_R1", None), ("facedetail 8", "Hairpin_R2", None),
     ("facedetail 9", "Headband_Back", None),
     ("facedetail-r 2", "Ear_L", None), ("facedetail-l 2", "Ear_R", None),
     ("face", face_clean, "face")]
    + Eyes("L", "r") + Eyes("R", "l")
    + [("facedetail 11", "@cut:Mouth_Inner", "mouthCavity"),       # sudah di-bake ke PSD (bake_mouth_into_psd.py): rongga ditarik ke garis bibir          # mulut dari PSD user: rongga -> gigi -> lidah -> garis bawah (semua dikecilkan/dibesarkan sebagai satu kesatuan)
       ("facedetail 12", teeth_band, "mouthCavity"),       # di-bake: dimask ke rongga
       ("facedetail 13", "@cut:Mouth_Tongue", "mouthCavity"),     # di-bake: dimask ke rongga
       ("facedetail 14", "@cut:Mouth_Line_Lower", "mouthCavity"),
       ("facedetail 25", "Mouth_Lower_Lip_Closed", "mouthLower"),   # bibir bawah: turun saat membuka
       ("facedetail 26", "Mouth_Line_Upper", "mouthRef"),                  # garis & bibir atas: statis
       ("eyebrow-r", (lambda: eyebrow_clean("Eyebrow_L")), None), ("eyebrow-l", (lambda: eyebrow_clean("Eyebrow_R")), None),
       ("facedetail-r 3", "Sideburn_L", None), ("facedetail-l 3", "Sideburn_R", None),
       ("facedetail-r 4", "Hair_Side_L", "hairSide"), ("facedetail-l 4", "Hair_Side_R", "hairSide"),
       ("facedetail 21", "Hair_Top", None),
       ("facedetail 22", "Hair_Top_Swoop", "hair"), ("facedetail 23", "Hair_Front_Lock", "hair"),
       ("facedetail 24", "Hair_Spikes", "hairUp")]
    + Arm("L", "r", ["Arm_Upper_L", "Forearm_L", "Arm_Lower_L", "Hand_L", "Fingers_L", "Thumb_L", "Bracelet_L"])
    + Arm("R", "l", ["Arm_Upper_R", "Forearm_R", "Arm_Lower_R", "Hand_R", "Thumb_R", "Fingers_R", "Watch_R"])
    + [("facedetail 15", "Headband_Front", None), ("facedetail 16", "Hair_Ornament", None),
       ("facedetail 17", "Earring_Dangle", "dangle"), ("facedetail 18", "Lotus_Ornament", None)]
)

def _clip_to_inner(layer_name, extra_erode=0.0):
    """'Mask' yang dipanggang: layer (gigi/lidah) hanya terlihat DI DALAM siluet Mouth_Inner. Karena rongga, gigi & lidah selalu diskala sebagai
    satu kelompok yang sama, hasilnya identik dengan clipping mask Live2D - tidak ada yang bisa keluar dari rongga atau menyembul di belakang bibir."""
    import cv2
    im = load(layer_name); a = np.array(im)
    inner = load("Mouth_Inner"); ia = np.array(inner)[..., 3]
    ox, oy = lay["Mouth_Inner"]["x"], lay["Mouth_Inner"]["y"]; tx, ty = lay[layer_name]["x"], lay[layer_name]["y"]
    sil = np.zeros(a.shape[:2], np.float32)
    ys, xs = np.mgrid[0:inner.height, 0:inner.width]
    gy, gx = ys + oy - ty, xs + ox - tx
    ok = (gy >= 0) & (gy < a.shape[0]) & (gx >= 0) & (gx < a.shape[1])
    sil[gy[ok], gx[ok]] = ia[ok] / 255.0
    sil = cv2.GaussianBlur(sil, (0, 0), 0.6)
    a[..., 3] = (a[..., 3].astype(np.float32) * sil).astype(np.uint8)
    ys_, xs_ = np.where(a[..., 3] > 4)
    x0, x1, y0, y1 = xs_.min(), xs_.max() + 1, ys_.min(), ys_.max() + 1
    return Image.fromarray(a[y0:y1, x0:x1], "RGBA"), tx + int(x0), ty + int(y0)

def clean_teeth():
    return _clip_to_inner("Mouth_Teeth")

def clean_tongue():
    return _clip_to_inner("Mouth_Tongue")

def snap_top_to_line(img, x, y, line="Mouth_Line_Upper", under=2.0):
    """Tarik tepi atas layer rongga per-kolom agar tepat berada DI BAWAH garis bibir atas (di bawah ketebalannya) -> tak ada dua garis/bentuk."""
    a = np.array(img).astype(np.float32); h, w = a.shape[:2]
    L = np.array(load(line))[..., 3].astype(np.float32); lx, ly = lay[line]["x"], lay[line]["y"]
    pm = a.copy(); pm[..., :3] *= pm[..., 3:4] / 255.0
    pad = 8; out = np.zeros((h + pad, w, 4), np.float32)
    for c in range(w):
        X = x + c; k = X - lx
        col = a[:, c, 3]; nz = np.where(col > 60)[0]
        if not len(nz): continue
        yt = y + nz[0]; yb = y + nz[-1]
        if 0 <= k < L.shape[1] and L[:, k].sum() > 200:
            wts = L[:, k]; yl = float((wts * (np.arange(L.shape[0]) + ly)).sum() / wts.sum()) + under
        else:
            yl = float(yt)
        rows_out = np.arange(h + pad) + (y - pad)
        m = (rows_out >= yl - 1) & (rows_out <= yb + 1)
        t = np.clip((rows_out - yl) / max(1e-3, yb - yl), 0, 1)
        src = (yt - y) + t * (yb - yt)
        for ch in range(4):
            v = np.interp(src, np.arange(h), pm[:, c, ch])
            out[:, c, ch] = np.where(m, v, 0)
    al = out[..., 3:4]; out[..., :3] = np.where(al > 1, out[..., :3] * 255.0 / np.maximum(al, 1), 0)
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA"), x, y - pad

def cut_above_line(img, x, y, line="Mouth_Line_Upper"):
    """Semua bagian mulut TERBUKA (rongga, gigi, lidah, garis bawah) yang berada di atas tepi bawah garis bibir tertutup disembunyikan
    -> yang terlihat di atas mulut hanya satu garis (garis bibir atas); tepi atas rongga tak pernah menimpa/menyembul. Idempoten."""
    a = np.array(img).astype(np.float32); h, w = a.shape[:2]
    L = np.array(load(line))[..., 3]; lx, ly = lay[line]["x"], lay[line]["y"]
    bottom = np.full(L.shape[1], np.nan)
    for k in range(L.shape[1]):
        rows = np.where(L[:, k] > 60)[0]
        if len(rows): bottom[k] = ly + rows.max() + 1.0
    idx = np.arange(L.shape[1]); good = ~np.isnan(bottom)
    bottom = np.interp(idx, idx[good], bottom[good])              # kolom tanpa garis (ujung) memakai tepi terdekat
    rows_abs = (np.arange(h) + y)[:, None]
    for c in range(w):
        k = int(np.clip(x + c - lx, 0, L.shape[1] - 1))
        keep = np.clip(rows_abs[:, 0] - bottom[k] + 2.0, 0, 1)    # piksel di atas tepi bawah garis -> 0, dengan peralihan 1 px
        a[:, c, 3] *= keep
    ys_, xs_ = np.where(a[..., 3] > 4)
    x0, x1, y0, y1 = xs_.min(), xs_.max() + 1, ys_.min(), ys_.max() + 1
    return Image.fromarray(np.clip(a[y0:y1, x0:x1], 0, 255).astype(np.uint8), "RGBA"), x + int(x0), y + int(y0)

def scaled(img):
    if SCALE == 1.0: return img
    return img.resize((max(1, round(img.width * SCALE)), max(1, round(img.height * SCALE))), Image.LANCZOS)

def main():
    psd = PSDImage.new("RGBA", (W, H))     # mode RGBA wajib (RGB mengubah alpha jadi mask layer)
    roles = {}
    for name, src, role in STACK:
        if callable(src): img, x, y = src()
        elif isinstance(src, str) and src.startswith("@cut:"):
            nm = src[5:]; img, x, y = cut_above_line(load(nm), lay[nm]["x"], lay[nm]["y"])
        elif src == "@teeth": img, x, y = snap_top_to_line(*clean_teeth())
        elif src == "@tongue": img, x, y = clean_tongue()
        elif src == "@inner": img, x, y = snap_top_to_line(load("Mouth_Inner"), lay["Mouth_Inner"]["x"], lay["Mouth_Inner"]["y"])
        elif isinstance(src, list): img, x, y = merge(src)
        else: img, x, y = load(src), lay[src]["x"], lay[src]["y"]
        img = scaled(img); x = round(x * SCALE); y = round(y * SCALE)
        psd.append(PixelLayer.frompil(img, psd, name, top=y, left=x))
        if role: roles.setdefault(role, []).append(name)
        print(f"  + {name:16s} <- {str(src):34s} ({img.width}x{img.height} @ {x},{y})")
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    psd.save(OUT)
    pivots = {"facedetail 6": [0.763, 0.27], "facedetail 17": [0.46, 0.02]}      # (x, y) pecahan dari kiri/atas layer
    json.dump(dict(roles=roles, pivots=pivots, canvas=dict(w=W, h=H, scale=SCALE)), open(ROLES, "w", encoding="utf8"), indent=1)
    print("saved", OUT, f"{os.path.getsize(OUT)/1e6:.1f} MB", f"canvas {W}x{H}")

if __name__ == "__main__":
    main()

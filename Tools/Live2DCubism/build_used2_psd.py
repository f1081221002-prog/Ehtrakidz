"""
Merakit PSD khusus Cubism/PSD2Live untuk karakter "Used#2" (Assets/Design/Live2D/Used#2/Used#2.psd) - konsep sama dengan Used#1.
 - Layer dibaca langsung dari PSD user (TIDAK diubah; layer mask ikut diterapkan) dan di-cache sebagai PNG di Tools/Live2DCubism/work/used2.
 - nama layer = tag PSD2Live; data "_L" (layar kiri) = karakter KANAN ("-r"), "_R" = karakter KIRI ("-l"). Bagian kepala = `facedetail`.
 - Mata: putih (tonjolan tipis dibuang) -> iris+pupil+kilau -> cincin tinta -> lipatan -> mata tertutup (hanya bulu mata gelap).
 - Mulut (bibir penuh, layer aslinya semi-transparan): bibir atas & bawah dijadikan PADAT (digabung dgn Face) agar menutupi rongga saat bergerak;
   rongga/lidah/gigi di-clip ke siluet rongga dan dipotong di tengah garis bibir. Mouth_Line_Lower & Mouth_Lower_Lip (versi terbuka) tak dipakai.
 - Kepang: bagian bawah Hair_Side_L + Hair_Braid_L digabung jadi satu lapis (pangkal ikut kepala, bawah ikut badan, ujung berayun - di Unity);
   salinan kepang pada Hair_Back dibuang agar tidak dobel saat berayun.
 - Kanvas 2920x5400 px (rasio = 684x1265, skala kepala sama dengan Used#1), diskala L2D_SCALE.
Hasil: out/Used2_Cubism.psd dan out/Used2_roles.json.
"""
import json, os
import cv2
import functools
import numpy as np
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

import neck_blend

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Design", "Live2D", "Used#2", "Used#2.psd")
WORK = os.path.join(ROOT, "Tools", "Live2DCubism", "work", "used2")
OUT = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "Used2_Cubism.psd")
ROLES = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "Used2_roles.json")

CX, CY, CW, CH = -62, -60, 2920, 5400              # kotak di koordinat PSD asli (2796x5340); badan di tengah (x=1398). Rasio = 684:1265
SCALE = float(os.environ.get("L2D_SCALE", "0.55"))
W, H = round(CW * SCALE), round(CH * SCALE)
CHIN_ROW = 1080                                    # di atas baris ini salinan wajah pada Neck tersembunyi di balik Face
BRAID_ROW = 900                                    # Hair_Side_L: di atas = rambut kepala, di bawah = bagian kepang

# sendi lengan (px PSD asli): bahu, siku, pergelangan, ujung jari. Kunci = sisi PSD (L = layar kiri).
JOINTS = {"L": [820, 1470, 665, 2330, 880, 2620, 1330, 2990],
          "R": [1990, 1470, 2155, 2330, 1885, 2600, 1420, 2990]}
# gantungan anting: titik gantung (pecahan dari kiri/atas layer)
PIVOTS = {"facedetail-r 7": [0.50, 0.04]}
# baris kepang (px PSD asli): penuh ikut kepala di atas FACE, penuh ikut badan di bawah FREE, ujung di TIP
BRAID_ROWS = [980, 1520, 2064]


def export_layers():
    """Ekspor tiap layer piksel (termasuk yang hidden, mask diterapkan) ke PNG + layers.json bila PSD lebih baru dari cache."""
    meta_path = os.path.join(WORK, "layers.json")
    if os.path.isfile(meta_path) and os.path.getmtime(meta_path) > os.path.getmtime(SRC):
        return json.load(open(meta_path))
    os.makedirs(WORK, exist_ok=True)
    for f in os.listdir(WORK):
        if f.endswith(".png"): os.remove(os.path.join(WORK, f))
    psd = PSDImage.open(SRC); meta = {}
    def walk(g):
        for l in g:
            if l.is_group(): walk(l); continue
            im = l.topil()
            if im is None: continue
            a = np.array(im.convert("RGBA")).astype(np.float32); x, y = l.bbox[0], l.bbox[1]
            if l.has_mask() and not l.mask.disabled:
                m = l.mask; mi = m.topil(); full = np.full(a.shape[:2], m.background_color, np.float32)
                if mi is not None:
                    mm = np.array(mi.convert("L")).astype(np.float32); mx, my = m.bbox[0], m.bbox[1]
                    x0, y0 = max(x, mx), max(y, my); x1, y1 = min(x + a.shape[1], mx + mm.shape[1]), min(y + a.shape[0], my + mm.shape[0])
                    if x1 > x0 and y1 > y0: full[y0 - y:y1 - y, x0 - x:x1 - x] = mm[y0 - my:y1 - my, x0 - mx:x1 - mx]
                a[..., 3] *= full / 255.0
            name = l.name.replace("=PNG", "").strip()
            Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA").save(os.path.join(WORK, name + ".png"))
            meta[name] = dict(x=x, y=y, w=a.shape[1], h=a.shape[0])
    walk(psd)
    json.dump(meta, open(meta_path, "w"), indent=1)
    return meta


META = export_layers()
lay = {n: dict(path=os.path.join(WORK, n + ".png"), x=m["x"], y=m["y"]) for n, m in META.items()}
def load(n): return Image.open(lay[n]["path"]).convert("RGBA")
def L(n): return load(n), lay[n]["x"], lay[n]["y"]


def paste_at(parts):
    """parts: [(img, x, y)] urut bawah->atas -> (kanvas gabungan, x0, y0)"""
    x0 = min(p[1] for p in parts); y0 = min(p[2] for p in parts)
    x1 = max(p[1] + p[0].width for p in parts); y1 = max(p[2] + p[0].height for p in parts)
    can = Image.new("RGBA", (x1 - x0, y1 - y0), (0, 0, 0, 0))
    for im, x, y in parts: can.alpha_composite(im, (x - x0, y - y0))
    return can, x0, y0


def on_grid(src, sx, sy, w, h, x, y):
    """Salin array 'src' (di sx,sy) ke kisi berukuran w x h di (x,y)."""
    out = np.zeros((h, w) + src.shape[2:], np.float32)
    x0, y0 = max(x, sx), max(y, sy); x1, y1 = min(x + w, sx + src.shape[1]), min(y + h, sy + src.shape[0])
    if x1 > x0 and y1 > y0: out[y0 - y:y1 - y, x0 - x:x1 - x] = src[y0 - sy:y1 - sy, x0 - sx:x1 - sx]
    return out


def alpha_on(name, canvas_like, x, y):
    src = np.array(load(name))[..., 3].astype(np.float32)
    return on_grid(src, lay[name]["x"], lay[name]["y"], canvas_like.width, canvas_like.height, x, y) / 255.0


def crop_visible(a, x, y):
    ys, xs = np.where(a[..., 3] > 4)
    x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    return Image.fromarray(np.clip(a[y0:y1, x0:x1], 0, 255).astype(np.uint8), "RGBA"), x + int(x0), y + int(y0)


def keep_components(a, min_frac=1.0, near=0):
    """Sisakan komponen alfa terbesar (dan yang luasnya >= min_frac x terbesar, atau berjarak <= near px darinya)."""
    m = (a[..., 3] > 30).astype(np.uint8)
    n, lab, st, _ = cv2.connectedComponentsWithStats(m, 8)
    if n <= 2: return a
    big = 1 + int(np.argmax(st[1:, 4])); keep = lab == big
    if near:
        grow = cv2.dilate(keep.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (near * 2 + 1,) * 2)) > 0
        for i in range(1, n):
            if (grow & (lab == i)).any(): keep |= lab == i
    for i in range(1, n):
        if st[i, 4] >= min_frac * st[big, 4]: keep |= lab == i
    soft = cv2.dilate(keep.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
    a = a.copy(); a[..., 3] = np.where(soft, a[..., 3], 0)
    return a


def lum(a): return 0.3 * a[..., 0] + 0.59 * a[..., 1] + 0.11 * a[..., 2]


# ----------------------------------------------------------------------------------------------- mata
MANUAL = os.path.join(os.path.dirname(os.path.abspath(__file__)), "manual", "used2")


def manual_layer(name):
    """Lapis yang diperbaiki TANGAN oleh user di Photoshop (manual/used2/<name>.png + positions.json) -> (img, x, y) atau None.
    Bila ada, dipakai menggantikan hasil otomatis fungsi yang bersangkutan."""
    f = os.path.join(MANUAL, name + ".png"); pj = os.path.join(MANUAL, "positions.json")
    if not (os.path.exists(f) and os.path.exists(pj)): return None
    pos = json.load(open(pj))
    if name not in pos: return None
    return crop_visible(np.array(Image.open(f).convert("RGBA")).astype(np.float32), int(pos[name][0]), int(pos[name][1]))


def lower_top(side):
    """TEPI ATAS goresan utama kelopak bawah per kolom -> (kurva baris PSD, x0, kolom_valid)."""
    img, x, y = L(f"Eyelid_Lower_{side}"); a = np.array(img).astype(np.float32)
    ink = (a[..., 3] > 150) & (lum(a) < 110.0)
    n, lab, st, _ = cv2.connectedComponentsWithStats(ink.astype(np.uint8), 8)
    ink = lab == 1 + int(np.argmax(st[1:, 4]))
    ok = ink.any(axis=0); idx = np.arange(a.shape[1])
    c = np.interp(idx, idx[ok], (ink.argmax(axis=0) + y)[ok].astype(np.float32))
    return c.astype(np.float32), x, ok


@functools.lru_cache(maxsize=None)
def eye_white(side):
    """Putih mata: buang kait/garis tipis di tepi (menyembul saat kelopak bergerak), tutup lubang kecil, lalu tambahkan
    Eye_Shadow di atasnya (di PSD user bayangan ini DI BAWAH iris dan di-clip ke putih mata)."""
    m_ = manual_layer(f"eye_white_{side}")
    if m_ is not None: return m_
    img, x, y = L(f"Eye_White_{side}")
    a = np.pad(np.array(img).astype(np.float32), ((20, 20), (20, 20), (0, 0))); x -= 20; y -= 20      # bantalan: morfologi tak 'menempel' ke tepi
    m = (a[..., 3] > 60).astype(np.uint8)
    m = cv2.morphologyEx(m, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (15, 15)))
    n, lab, st, _ = cv2.connectedComponentsWithStats(m, 8)
    big = (lab == 1 + int(np.argmax(st[1:, 4]))).astype(np.uint8)
    closed = cv2.morphologyEx(big, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (11, 11)))
    cnt, _ = cv2.findContours(big, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    cv2.drawContours(big, cnt, -1, 1, -1)                                    # isi lubang
    lid = paste_at([L(f"Eyelid_Lower_{side}"), L(f"Eyelid_Upper_{side}")])
    cover = on_grid(np.array(lid[0])[..., 3].astype(np.float32), lid[1], lid[2], a.shape[1], a.shape[0], x, y) > 215
    big = big | (closed & cover.astype(np.uint8))                            # tambalan tepi hanya di balik kelopak (putih tak menyembul)
    # putih mata PENUH di seluruh bukaan: dari balik goresan kelopak atas sampai balik goresan kelopak bawah, dari sudut dalam ke sudut luar.
    # (bentuk asli putihnya membulat sebelum sudut luar-atas -> ada sabit warna kulit di antara putih mata dan bulu mata)
    gcols = np.arange(a.shape[1]) + x; grows = np.arange(a.shape[0])[:, None] + y
    gup, gux = upper_bottom(side); glt, glx, gok = lower_top(side)
    topc = gup[np.clip(gcols - gux, 0, len(gup) - 1)]; botc = glt[np.clip(gcols - glx, 0, len(glt) - 1)]
    valid = (gcols >= gux) & (gcols < gux + len(gup)) & (gcols >= glx) & (gcols < glx + len(glt)) & gok[np.clip(gcols - glx, 0, len(gok) - 1)]
    opn = valid & (botc - topc > 2.0)
    runs, _lab = cv2.connectedComponents(opn.astype(np.uint8).reshape(1, -1)); _lab = _lab.ravel()
    cxw = int(np.round(np.where(big.any(axis=0))[0].mean()))
    opn = (_lab == _lab[cxw]) & opn if _lab[cxw] > 0 else opn
    bx_ = np.where(big.any(axis=0))[0]                                       # hanya selebar putih asli (+4 px): di luar sudut mata bukan bukaan
    opn = opn & (np.arange(len(opn)) >= bx_.min() - 4) & (np.arange(len(opn)) <= bx_.max() + 4)
    big = big | (opn[None, :] & (grows >= topc[None, :] - 7.0) & (grows <= botc[None, :] + 1.5)).astype(np.uint8)
    soft = np.clip(cv2.GaussianBlur(big.astype(np.float32), (0, 0), 1.2) * 1.4, 0, 1)
    hole = (big > 0) & (a[..., 3] < 200)
    a[..., :3][hole] = np.median(a[..., :3][a[..., 3] > 240], axis=0)
    a[..., 3] = np.where(big > 0, 255.0, a[..., 3]) * soft
    white = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")
    # bayangan kelopak: di PSD bentuknya bersudut/patah (tepinya terbaca sebagai garis tak rapi di bawah bulu mata). Diganti pita lembut
    # yang mengikuti lengkung kelopak atas dan memudar ke bawah (warna & kekuatan diambil dari Eye_Shadow asli).
    sh, sx, sy = L(f"Eye_Shadow_{side}"); s_ = np.array(sh).astype(np.float32)
    scol = np.median(s_[..., :3][s_[..., 3] > 60], axis=0); smax = min(0.7, float(np.percentile(s_[..., 3][s_[..., 3] > 60], 90)) / 255.0)
    depth = 0.55 * float(np.median((botc - topc)[opn])) if opn.any() else 20.0
    sal = smax * np.clip(1.0 - (grows - topc[None, :] - 2.0) / depth, 0, 1) ** 1.4
    w0 = np.array(white).astype(np.float32); w0[..., :3] = w0[..., :3] * (1 - sal[..., None]) + scol * sal[..., None]
    white = Image.fromarray(np.clip(w0, 0, 255).astype(np.uint8), "RGBA")
    # putih mata HANYA di bukaan: dari sedikit di balik goresan kelopak atas sampai tengah garis kelopak bawah (tak ada putih menyembul)
    w_ = np.array(white).astype(np.float32); cols = np.arange(w_.shape[1]) + x; rows = np.arange(w_.shape[0])[:, None] + y
    up, ux = upper_bottom(side); lo, lx = lid_curve(f"Eyelid_Lower_{side}", lambda r: np.median(r), 110.0)
    top = up[np.clip(cols - ux, 0, len(up) - 1)] - 9.0
    li = np.clip(cols - lx, 0, len(lo) - 1); bot = lo[li] + 5.0
    bot = np.where((cols >= lx) & (cols < lx + len(lo)), bot, 1e9)
    w_[..., 3] *= np.clip(rows - top[None, :] + 0.5, 0, 1) * np.clip(bot[None, :] - rows + 0.5, 0, 1)
    return crop_visible(w_, x, y)


def lid_curve(name, pick, thresh=60.0):
    """Baris (koordinat PSD) goresan gelap sebuah kelopak per kolom -> (kurva, x0)."""
    img, x, y = L(name); a = np.array(img).astype(np.float32)
    return column_curve((a[..., 3] > 150) & (lum(a) < thresh), y, pick), x


def upper_bottom(side):
    """Tepi bawah goresan kelopak atas tanpa juluran tinta tepi iris -> (kurva baris PSD, x0).
    Di sekitar iris dipasang lengkung halus yang MENGABAIKAN titik-titik yang menjulur ke bawah; di luar itu bentuk asli utuh."""
    c, x = lid_curve(f"Eyelid_Upper_{side}", lambda r: r.max(), 70.0)
    c = c.astype(np.float64)
    ix, iw = lay[f"Iris_{side}"]["x"], load(f"Iris_{side}").width
    cols = np.arange(len(c)) + x
    sel = (cols > ix - 8) & (cols < ix + iw + 8)
    t = (cols[sel] - (ix + iw / 2.0)) / (iw / 2.0); v = c[sel]; w = np.ones_like(v)
    for _ in range(12):                                            # kuadrat terkecil berbobot: titik di bawah lengkung hampir tak dihitung
        fit = np.polyval(np.polyfit(t, v, 4, w=w), t)
        w = np.where(v - fit > 1.0, 0.03, 1.0)
    out = c.copy(); out[sel] = np.minimum(v, fit + 0.5)
    blend = np.clip((cols - (ix - 8)) / 6.0, 0, 1) * np.clip((ix + iw + 8 - cols) / 6.0, 0, 1)
    out = c * (1 - blend) + out * blend
    pad = np.pad(out, 12, mode="edge")                                       # juluran tinta sempit (<~12 px) ke bawah di mana pun: ikut median sekitarnya
    med = np.median(np.lib.stride_tricks.sliding_window_view(pad, 25), axis=1)
    out = np.minimum(out, med)
    return cv2.GaussianBlur(out.astype(np.float32).reshape(1, -1), (0, 0), 1.0).ravel(), x


def eye_upper(side):
    """Bulu mata + kelopak ATAS. Pinggiran pucat semi-transparan dan sisa tinta tepi iris yang menjulur turun dari goresan
    (jadi serpihan saat mata melirik/berkedip) dibuang."""
    m_ = manual_layer(f"eye_upper_{side}")
    if m_ is not None: return m_
    img, x, y = L(f"Eyelid_Upper_{side}")
    a = np.array(img).astype(np.float32)
    a[..., 3] *= np.clip((175.0 - lum(a)) / 55.0, 0, 1)
    bottom, bx = upper_bottom(side)
    rows = np.arange(a.shape[0])[:, None] + y
    cols = np.arange(a.shape[1]) + x
    a[..., 3] *= np.clip(bottom[np.clip(cols - bx, 0, len(bottom) - 1)][None, :] + 0.6 - rows, 0, 1)   # tepi bawah rapat: tanpa gerigi/pinggiran pucat
    # sambungan sudut mata: di PSD goresan sayap terbelah mendatar antara lapis kelopak atas & bawah -> saat kedua lapis bergeser beda
    # (paralaks) tampak garis putus. Tinta kelopak bawah di dekat sambungan disalin juga ke lapis ini (tumpang-tindih, diam = identik).
    limg, lx, ly = L(f"Eyelid_Lower_{side}"); lo = np.array(limg).astype(np.float32)
    lo[..., 3] *= np.clip((100.0 - lum(lo)) / 30.0, 0, 1)
    x0 = min(x, lx); y0 = min(y, ly); w = max(x + a.shape[1], lx + lo.shape[1]) - x0; h = max(y + a.shape[0], ly + lo.shape[0]) - y0
    A = on_grid(a, x, y, w, h, x0, y0); B = on_grid(lo, lx, ly, w, h, x0, y0)
    near = cv2.dilate((A[..., 3] > 128).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (37, 37)))
    B[..., 3] *= cv2.GaussianBlur(near.astype(np.float32), (0, 0), 3.0)
    out = Image.fromarray(np.clip(B, 0, 255).astype(np.uint8), "RGBA"); out.alpha_composite(Image.fromarray(np.clip(A, 0, 255).astype(np.uint8), "RGBA"))
    o = np.array(out).astype(np.float32)
    al = o[..., 3]; closed = cv2.morphologyEx(al, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7)))
    fill = closed > al + 20.0                                                  # celah tipis di sambungan (garis kosong 1-2 px): tutup dengan warna tinta
    if fill.any():
        o[..., :3][fill] = np.median(o[..., :3][(al > 220) & (lum(o) < 60.0)], axis=0); o[..., 3][fill] = closed[fill]
    o = keep_components(o, min_frac=0.05)                                      # bintik/sisa goresan lepas di sekitar bulu mata
    return crop_visible(o, x0, y0)


def eye_lower(side):
    """Kelopak BAWAH (diam; melebur di akhir kedip) + 'kulit penutup'. Lapis aslinya hanya goresan tipis + sapuan putih semi-transparan,
    jadi saat kepala/mata bergerak (paralaks lapis berbeda) putih mata menyembul di luar garis kelopak atau muncul celah, dan sapuan putih
    itu menimpa iris yang berada di dekat kelopak bawah. Di sini: (1) sapuan putih/pucat dibuang (di atas putih mata memang tak terlihat),
    (2) di BAWAH goresan ditambahkan pita kulit (piksel Face asli) di luar bukaan mata, memudar ke luar. Pose diam tampil identik."""
    img, lx0, ly0 = L(f"Eyelid_Lower_{side}"); wimg, wx, wy = eye_white(side); fimg, fx, fy = L("Face")
    P = 22
    x = min(lx0, wx) - P; y = min(ly0, wy) - P
    w = max(lx0 + img.width, wx + wimg.width) + P - x; h = max(ly0 + img.height, wy + wimg.height) + P - y
    lid = on_grid(np.array(img).astype(np.float32), lx0, ly0, w, h, x, y)
    wh = on_grid(np.array(wimg).astype(np.float32), wx, wy, w, h, x, y)
    face = on_grid(np.array(fimg).astype(np.float32), fx, fy, w, h, x, y)
    W = wh[..., 3] > 128
    cols = np.arange(w) + x; rows = np.arange(h)[:, None] + y
    ink = (lid[..., 3] > 150) & (lum(lid) < 110.0)
    n, lab, st, _ = cv2.connectedComponentsWithStats(ink.astype(np.uint8), 8)
    ink = lab == 1 + int(np.argmax(st[1:, 4]))                                    # goresan utama saja (bintik lepas tak ikut menentukan tepi)
    okc = ink.any(axis=0)
    ctop = np.where(okc, ink.argmax(axis=0) + y, np.nan).astype(np.float32)        # TEPI ATAS goresan per kolom (di sudut luar goresannya menanjak curam)
    ctop = np.interp(np.arange(w), np.arange(w)[okc], ctop[okc]).astype(np.float32)[None, :]
    inr = (np.cumsum(okc) > 0)[None, :] & (np.cumsum(okc[::-1])[::-1] > 0)[None, :]
    pale = lid[..., :3].min(axis=2)                                               # sapuan putih/lavender (bukan garis jingga, bukan tinta)
    lid[..., 3] *= np.clip((175.0 - pale) / 30.0, 0, 1)
    has = lid[..., 3] > 40
    n, lab, st, _ = cv2.connectedComponentsWithStats(has.astype(np.uint8), 8)     # bintik lepas di ATAS goresan
    for i in range(1, n):
        if st[i, 4] < 80 and (rows - ctop + np.zeros((h, w), np.float32))[lab == i].max() < -2.0: lid[..., 3][lab == i] = 0.0
    opening = W & ((rows < ctop + 2.0) | ~inr)                                    # bukaan mata = putih di atas tepi atas goresan kelopak bawah
    dist = cv2.distanceTransform((~W).astype(np.uint8), cv2.DIST_L2, 5)
    sa = np.clip((14.0 - dist) / 6.0, 0, 1) * (~opening)
    base = face.copy(); base[..., 3] = face[..., 3] * sa
    out = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8), "RGBA")
    out.alpha_composite(Image.fromarray(np.clip(lid, 0, 255).astype(np.uint8), "RGBA"))
    return crop_visible(np.array(out).astype(np.float32), x, y)


def iris_synced(side):
    """Iris dengan gradasi yang MENYATU dengan pupil (sama seperti Used1). Di gambar asli bayangan kelopak dilukis pada iris (pita gelap di
    atas, berlekuk mengitari pupil): saat mata melirik / iris mengecil, tepi bayangan itu ikut bergerak dan iris tampak terpotong. Warna
    iris disusun ulang konsentris terhadap pusat pupil (profil dari bagian bawah yang terang), lalu digelapkan halus ke atas tanpa tepi keras."""
    img, x, y = L(f"Iris_{side}"); a = np.array(img).astype(np.float32); h, w = a.shape[:2]
    pim, px, py = L(f"Pupil_{side}")
    pcx, pcy = px + pim.width / 2.0 - x, py + pim.height / 2.0 - y
    cx, cy, R = w / 2.0, h / 2.0, min(w, h) / 2.0
    rd = h - pcy
    n = int(np.ceil(rd)) + 1; prof = np.zeros((n, 3), np.float32)
    for r in range(n):
        th = np.deg2rad(np.linspace(-22, 22, 23)); xs = np.clip(np.round(pcx + r * np.sin(th)).astype(int), 0, w - 1); ys = np.clip(np.round(pcy + r * np.cos(th)).astype(int), 0, h - 1)
        ok = a[ys, xs, 3] > 200
        prof[r] = np.median(a[ys, xs, :3][ok], axis=0) if ok.any() else prof[r - 1]
    prof = cv2.GaussianBlur(prof.reshape(-1, 1, 3), (1, 0), 1.2, sigmaY=1.2).reshape(-1, 3)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); dx, dy = xx + 0.5 - pcx, yy + 0.5 - pcy
    d = np.sqrt(dx * dx + dy * dy) + 1e-6; ux, uy = dx / d, dy / d
    ox, oy = pcx - cx, pcy - cy; bq = ox * ux + oy * uy
    edge = -bq + np.sqrt(np.maximum(bq * bq - (ox * ox + oy * oy - R * R), 0))
    t = np.clip(d / np.maximum(edge, 1e-3), 0, 1) * (n - 1)
    i0 = np.floor(t).astype(int); i1 = np.minimum(i0 + 1, n - 1); f = (t - i0)[..., None]
    rgb = prof[i0] * (1 - f) + prof[i1] * f
    up = np.clip((pcy - (yy + 0.5)) / max(pcy, 1.0), 0, 1)
    rgb *= ((IRIS_BASE + (1.0 - IRIS_BASE) * np.clip(uy, 0, 1) ** 1.2) * (1.0 - IRIS_TOP * up ** 0.8))[..., None]
    out = np.dstack([rgb, a[..., 3]])
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA"), x, y


IRIS_BASE, IRIS_TOP = 0.66, 0.45


# ---- kedip bergambar: tiap tahap = "kulit kelopak" (piksel Face asli, menutupi bola mata di atas garis kelopak) + bulu mata yang
# diturunkan per kolom (di resolusi penuh, tajam). Putih mata & iris tak diubah bentuknya. Tahap terakhir = gambar mata tertutup artist.
BLINK_AT = [0.2, 0.42, 0.64, 0.83, 1.0]


def closed_lashes(side):
    """Hanya bulu mata gelap dari gambar mata tertutup (untuk menambal kulit kelopak)."""
    img, x, y = L(f"Eye_Closed_{side}")
    a = np.array(img).astype(np.float32)
    a[..., 3] *= np.clip((95.0 - lum(a)) / 40.0, 0, 1)
    a = keep_components(a, min_frac=0.5, near=4)
    return crop_visible(a, x, y)


def blink_parts(side):
    names = [f"Eyelid_Upper_{side}", f"Eyelid_Lower_{side}", f"Eyelid_Crease_{side}", f"Eye_Closed_{side}", f"Eye_White_{side}"]
    x0 = min(lay[n]["x"] for n in names) - 24; y0 = min(lay[n]["y"] for n in names) - 24
    x1 = max(lay[n]["x"] + load(n).width for n in names) + 24; y1 = max(lay[n]["y"] + load(n).height for n in names) + 40
    w, h = x1 - x0, y1 - y0
    def grid(img, x, y): return on_grid(np.array(img).astype(np.float32), x, y, w, h, x0, y0)
    return x0, y0, w, h, grid


def blink_frame(side, c):
    x0, y0, w, h, grid = blink_parts(side)
    face = grid(*L("Face"))
    cover = np.zeros((h, w), np.float32)                                        # semua piksel mata terbuka (putih, iris, kedua kelopak)
    for part in (eye_white(side), L(f"Eyelid_Upper_{side}"), L(f"Eyelid_Lower_{side}")):
        cover = np.maximum(cover, (grid(*part)[..., 3] > 8).astype(np.float32))
    closed = grid(*L(f"Eye_Closed_{side}"))
    cover = np.maximum(cover, (grid(*L(f"Eyelid_Crease_{side}"))[..., 3] > 8).astype(np.float32))
    skin = Image.fromarray(face.astype(np.uint8), "RGBA"); skin.alpha_composite(Image.fromarray(closed.astype(np.uint8), "RGBA"))
    skin = np.array(skin).astype(np.float32)
    if c >= 1.0:
        cover = np.maximum(cover, (closed[..., 3] > 3).astype(np.float32))
        over = None
    cover = cv2.dilate(cover, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (11, 11)))
    if c < 1.0:
        lashes = grid(*closed_lashes(side))[..., 3]
        hole = cv2.dilate((lashes > 25).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9)))
        skin[..., :3] = cv2.inpaint(skin[..., :3].astype(np.uint8), hole, 7, cv2.INPAINT_TELEA).astype(np.float32)
        cols = np.arange(x0, x0 + w)
        up, ux = upper_bottom(side); lo, lx = lid_curve(f"Eyelid_Lower_{side}", lambda r: np.median(r), 110.0)
        ub = up[np.clip(cols - ux, 0, len(up) - 1)]; lm = lo[np.clip(cols - lx, 0, len(lo) - 1)]
        wl = eye_white(side); wx0, wx1 = wl[1], wl[1] + wl[0].width
        mid = 0.5 * (wx0 + wx1); half = 0.5 * (wx1 - wx0)
        gap = float(np.percentile((lm - ub)[(cols > mid - 0.5 * half) & (cols < mid + 0.5 * half)], 85))
        u = np.clip((cols - mid) / (1.08 * half), -1, 1)
        drop = c * gap * np.clip(1.0 - u * u, 0, 1) ** 0.9                     # satu lengkung halus: bentuk bulu mata asli hanya melentur
        rows = np.arange(y0, y0 + h)[:, None]
        cover = cover * np.clip((ub + drop)[None, :] - rows, 0, 1)              # hanya di ATAS garis kelopak saat ini (tepinya di balik goresan)
        lash = grid(*eye_upper(side))
        edge = np.clip((rows - (ub[None, :] - 14.0)) / 6.0, 0, 1)                                    # tepi bawah: hanya tinta gelap
        edge = edge * ((cols > wx0 + 12) & (cols < wx1 - 12))[None, :]
        lash[..., 3] *= 1.0 - edge * (1.0 - np.clip((70.0 - lum(lash)) / 25.0, 0, 1))
        lash = keep_components(lash, min_frac=0.02)
        lash[..., :3] *= lash[..., 3:4] / 255.0
        mx = np.tile(np.arange(w, dtype=np.float32), (h, 1))
        my = np.arange(h, dtype=np.float32)[:, None] - drop.astype(np.float32)[None, :]
        over = cv2.remap(lash.astype(np.float32), mx, my.astype(np.float32), cv2.INTER_CUBIC, borderMode=cv2.BORDER_CONSTANT, borderValue=0)
        over = np.clip(over, 0, 255)
        over[..., :3] = np.where(over[..., 3:4] > 0.5, over[..., :3] * 255.0 / np.maximum(over[..., 3:4], 0.5), 0)
    patch = skin.copy(); patch[..., 3] = np.clip(cv2.GaussianBlur(cover, (0, 0), 0.8) * face[..., 3], 0, 255)
    out = Image.fromarray(np.clip(patch, 0, 255).astype(np.uint8), "RGBA")
    if over is not None: out.alpha_composite(Image.fromarray(np.clip(over, 0, 255).astype(np.uint8), "RGBA"))
    return crop_visible(np.array(out).astype(np.float32), x0, y0)


# ----------------------------------------------------------------------------------------------- mulut
def over_face(name, thresh=9.0):
    """Layer bibir semi-transparan -> warna gabungannya di atas Face + mask area yang benar-benar mengubah wajah."""
    img, x, y = L(name)
    face = on_grid(np.array(load("Face")).astype(np.float32), lay["Face"]["x"], lay["Face"]["y"], img.width, img.height, x, y)
    base = Image.fromarray(face.astype(np.uint8), "RGBA"); comp = base.copy(); comp.alpha_composite(img)
    c = np.array(comp).astype(np.float32)
    diff = cv2.GaussianBlur(np.abs(c[..., :3] - face[..., :3]).max(axis=2), (0, 0), 0.8)
    m = ((diff > thresh) & (np.array(img)[..., 3] > 6)).astype(np.uint8)
    m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9)))
    n, lab, st, _ = cv2.connectedComponentsWithStats(m, 8)
    big = st[1:, 4].max(); keep = np.zeros_like(m)
    for i in range(1, n):
        if st[i, 4] >= 0.02 * big: keep[lab == i] = 1
    cnt, _ = cv2.findContours(keep, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    cv2.drawContours(keep, cnt, -1, 1, -1)                      # isi lubang
    return c, keep.astype(np.float32), x, y


def column_curve(mask, y, pick):
    """Per kolom: baris (koordinat PSD) hasil pick(baris-baris True); kolom kosong diinterpolasi, lalu dihaluskan."""
    w = mask.shape[1]; v = np.full(w, np.nan)
    for c in range(w):
        r = np.where(mask[:, c])[0]
        if len(r): v[c] = y + pick(r)
    idx = np.arange(w); good = ~np.isnan(v)
    v = np.interp(idx, idx[good], v[good])
    return cv2.GaussianBlur(v.astype(np.float32).reshape(1, -1), (0, 0), 1.5).ravel()


def upper_lip():
    """Bibir atas padat, dipotong tepat di bawah goresan gelap garis bibir (kalau tidak, pinggiran pucat menutupi tepi rongga)."""
    c, m, x, y = over_face("Mouth_Line_Upper")
    dark = (lum(c) < 95) & (m > 0.5)
    bottom = column_curve(dark, y, lambda r: r.max())
    rows = np.arange(c.shape[0])[:, None] + y
    # potong TEPAT di tepi bawah goresan gelap: pinggiran pucat di bawahnya terlihat sebagai pita kulit di antara bibir atas dan rongga/gigi
    # saat mulut terbuka lebar (bibir atas seolah terlepas dari langit-langit mulut)
    m = m * np.clip(bottom[None, :] + 0.6 - rows, 0, 1)
    c[..., 3] = np.clip(cv2.GaussianBlur(m, (0, 0), 0.5) * 255.0, 0, 255)
    return crop_visible(c, x, y)


def line_mid():
    """Baris tengah goresan gelap bibir atas per kolom -> (kurva, x0)."""
    img, x, y = upper_lip(); a = np.array(img).astype(np.float32)
    dark = (a[..., 3] > 150) & (lum(a) < 70)
    return column_curve(dark, y, lambda r: r.mean()), x


def mid_for(x, w):
    mid, lx = line_mid()
    return mid[np.clip(np.arange(w) + x - lx, 0, len(mid) - 1)]


def lower_lip():
    """Bibir bawah padat (termasuk bayangan dagu), tepi atasnya tersembunyi di bawah garis bibir atas."""
    c, m, x, y = over_face("Mouth_Lower_Lip_Closed", thresh=6.0)
    soft = cv2.GaussianBlur(cv2.dilate(m, np.ones((5, 5), np.uint8)), (0, 0), 2.5)
    rows = np.arange(c.shape[0])[:, None] + y
    edge = cv2.GaussianBlur(mid_for(x, c.shape[1]).reshape(1, -1), (0, 0), 3).ravel() + 3.0     # di bawah pinggiran pucat goresan, masih tertutup bibir atas
    soft = soft * np.clip((rows - edge[None, :] + 1.0) / 2.0, 0, 1)
    for k in range(c.shape[1]):                       # tepi atas memakai warna bibir sedikit di bawahnya: tak ada garis pucat bergerigi saat terbuka
        r0 = int(np.floor(edge[k] - y)) - 2; src = r0 + 9
        if 0 <= src < c.shape[0] and r0 + 7 > 0: c[max(0, r0):r0 + 7, k, :3] = c[src, k, :3]
    c[..., :3] = np.where((rows - edge[None, :] < 7)[..., None], cv2.GaussianBlur(c[..., :3], (0, 0), 1.2), c[..., :3])
    c[..., 3] = np.clip(soft * 255.0, 0, 255)
    return crop_visible(c, x, y)


def clip_to_inner(name):
    """'Mask' dipanggang: gigi/lidah hanya terlihat di dalam siluet Mouth_Inner (sama dengan clipping di PSD)."""
    img, x, y = L(name)
    sil = cv2.GaussianBlur(alpha_on("Mouth_Inner", img, x, y), (0, 0), 0.6)
    a = np.array(img).astype(np.float32); a[..., 3] *= sil
    return crop_visible(a, x, y)


def snap_top_to_line(img, x, y):
    """Tarik tepi atas layer rongga per kolom agar berada di tengah garis bibir atas."""
    a = np.array(img).astype(np.float32); h, w = a.shape[:2]
    mid = mid_for(x, w)
    pm = a.copy(); pm[..., :3] *= pm[..., 3:4] / 255.0
    pad = 8; out = np.zeros((h + pad, w, 4), np.float32)
    for c in range(w):
        nz = np.where(a[:, c, 3] > 60)[0]
        if not len(nz): continue
        yt = y + nz[0]; yb = y + nz[-1]; yl = min(float(mid[c]), float(yb) - 1)
        rows = np.arange(h + pad) + (y - pad)
        mm = (rows >= yl - 1) & (rows <= yb + 1)
        t = np.clip((rows - yl) / max(1e-3, yb - yl), 0, 1)
        src = (yt - y) + t * (yb - yt)
        for ch in range(4):
            out[:, c, ch] = np.where(mm, np.interp(src, np.arange(h), pm[:, c, ch]), 0)
    al = out[..., 3:4]; out[..., :3] = np.where(al > 1, out[..., :3] * 255.0 / np.maximum(al, 1), 0)
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA"), x, y - pad


def cut_above_line(img, x, y):
    """Bagian mulut terbuka di atas tengah garis bibir atas disembunyikan: hanya satu garis, tepi rongga tersembunyi di balik goresan."""
    a = np.array(img).astype(np.float32); h, w = a.shape[:2]
    rows = np.arange(h)[:, None] + y
    a[..., 3] *= np.clip(rows - mid_for(x, w)[None, :] + 0.5, 0, 1)
    return crop_visible(a, x, y)


def mouth_open():
    """Rongga + lidah + gigi digabung jadi SATU lapis (gerakannya memang sama; gigi yang sangat tipis sebagai mesh terpisah berlubang)."""
    parts = [snap_top_to_line(*L("Mouth_Inner")), clip_to_inner("Mouth_Tongue")]               # gigi: lapis tersendiri (mouth_teeth)
    return cut_above_line(*paste_at(parts))


# ----------------------------------------------------------------------------------------------- rambut, leher, badan, lengan
def hair_back_trimmed():
    """Buang salinan kepang di Hair_Back (tertutup kepang depan / badan) supaya tidak muncul kepang kedua saat berayun."""
    img, x, y = L("Hair_Back"); a = np.array(img).astype(np.float32)
    rows = np.arange(a.shape[0])[:, None] + y; cols = np.arange(a.shape[1])[None, :] + x
    a[..., 3] *= 1.0 - np.clip((rows - 1060) / 50.0, 0, 1) * (cols < 1450)       # di bawah baris ini sisi kiri = kepang depan
    a[..., 3] *= np.clip((1330 - rows) / 40.0, 0, 1)
    return crop_visible(a, x, y)


def hair_fill():
    """Isian rambut gelap DIAM di lapis paling belakang (di atas Hair_Back), hanya pada area yang saat diam TERTUTUP leher/wajah/
    badan/kepang: tak terlihat saat diam, tampak sebagai rambut - bukan latar - bila celah terbuka karena kepala miring."""
    x0, y0, x1, y1 = 1120, 940, 1370, 1300
    cover = np.zeros((y1 - y0, x1 - x0), np.float32)
    for img, x, y in (L("Face"), neck_body(), clothes(), braid(), side_l_upper()):
        cover = np.maximum(cover, on_grid(np.array(img)[..., 3].astype(np.float32), x, y, x1 - x0, y1 - y0, x0, y0))
    m = cv2.erode((cover > 248).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5))).astype(np.float32)
    m = cv2.GaussianBlur(m, (0, 0), 1.2)
    rows = np.arange(y0, y1)[:, None]; cols = np.arange(x0, x1)[None, :]
    m *= np.clip((rows - 960) / 40.0, 0, 1) * np.clip((1290 - rows) / 40.0, 0, 1) * np.clip((cols - 1150) / 30.0, 0, 1) * np.clip((1350 - cols) / 30.0, 0, 1)
    b = np.array(load("Hair_Back")).astype(np.float32)
    a = np.zeros((y1 - y0, x1 - x0, 4), np.float32)
    a[..., :3] = np.median(b[..., :3][b[..., 3] > 250], axis=0); a[..., 3] = m * 255.0
    return crop_visible(a, x0, y0)


def neck_back_fill():
    """Isian gelap DIAM (ikut badan) di belakang leher, kiri & kanan bawah rahang: hanya pada area yang saat diam tertutup, sehingga
    celah yang terbuka saat kepala miring tampak sebagai rambut di belakang, bukan latar."""
    x0, y0, x1, y1 = 1180, 930, 1650, 1300
    cover = np.zeros((y1 - y0, x1 - x0), np.float32)
    for img, x, y in (L("Face"), neck_body(), clothes(), braid(), side_l_upper(), L("Hair_Side_R"), L("Hair_Lock_R")):
        cover = np.maximum(cover, on_grid(np.array(img)[..., 3].astype(np.float32), x, y, x1 - x0, y1 - y0, x0, y0))
    cover = np.maximum(cover, on_grid(np.array(load("Hair_Back"))[..., 3].astype(np.float32), lay["Hair_Back"]["x"], lay["Hair_Back"]["y"], x1 - x0, y1 - y0, x0, y0))
    m = cv2.erode((cover > 248).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5))).astype(np.float32)
    m = cv2.GaussianBlur(m, (0, 0), 1.0)
    rows = np.arange(y0, y1)[:, None]
    cols = np.arange(x0, x1)[None, :]
    m *= np.clip((rows - 950) / 40.0, 0, 1) * np.clip((1250 - rows) / 60.0, 0, 1)
    m *= np.clip((cols - 1215) / 30.0, 0, 1) * np.clip((1610 - cols) / 40.0, 0, 1)               # hanya sekitar leher
    b = np.array(load("Hair_Back")).astype(np.float32)
    a = np.zeros((y1 - y0, x1 - x0, 4), np.float32)
    a[..., :3] = np.median(b[..., :3][b[..., 3] > 250], axis=0); a[..., 3] = m * 255.0
    return crop_visible(a, x0, y0)


def side_l_upper():
    img, x, y = L("Hair_Side_L"); a = np.array(img).astype(np.float32)
    rows = np.arange(a.shape[0])[:, None] + y
    a[..., 3] *= np.clip((BRAID_ROW + 120 - rows) / 20.0, 0, 1)
    return crop_visible(a, x, y)


def braid():
    img, x, y = L("Hair_Side_L"); a = np.array(img).astype(np.float32)
    rows = np.arange(a.shape[0])[:, None] + y
    a[..., 3] *= np.clip((rows - BRAID_ROW) / 20.0, 0, 1)
    low = crop_visible(a, x, y)
    return paste_at([low, L("Hair_Braid_L")])


def neck_body():
    """Leher satu lapis (Neck + Neck_Inner), tanpa salinan garis rahang/wajah, diteruskan ke balik wajah."""
    img, x, y = L("Face")
    cols, jaw = neck_blend.jaw_from_alpha(img, x, y, 1255, 1580)
    out = neck_blend.make_neck((1180, 900, 1600, 1520), L("Face"), [L("Neck"), L("Neck_Inner")], cols, jaw, face_in_neck=False, extend=130)[0]
    a = np.array(out).astype(np.float32)
    rows = np.arange(a.shape[0])[:, None] + 900; xs = np.arange(a.shape[1]) + 1180
    j = np.interp(xs, cols, jaw)
    inner = on_grid(np.array(load("Neck_Inner")).astype(np.float32), lay["Neck_Inner"]["x"], lay["Neck_Inner"]["y"], a.shape[1], a.shape[0], 1180, 900)
    low = (rows > np.maximum(j[None, :] + 40, 1150))                      # jauh di bawah dagu: isian Neck_Inner utuh (tertutup kerah)
    a = np.where((low & (inner[..., 3] > a[..., 3]))[..., None], inner, a)
    a[..., 3] *= (np.clip((xs - 1292.0) / 5.0, 0, 1) * np.clip((1566.0 - xs) / 5.0, 0, 1))[None, :]      # selebar leher: tonjolan isian tak mengintip di kerah
    return crop_visible(a, 1180, 900)


def mouth_teeth():
    """Gigi atas RATA (sedikit melengkung seperti deretan gigi), tidak mengikuti lekuk bibir atas. Diam menempel di wajah; saat diam
    tertutup penuh oleh kedua bibir, saat mulut terbuka tersingkap oleh gerak bibir."""
    up, ux, uy = upper_lip(); ua = np.array(up)[..., 3]
    mid, lx = line_mid()
    base = np.median(np.array(load("Mouth_Teeth")).astype(np.float32)[..., :3][np.array(load("Mouth_Teeth"))[..., 3] > 250], axis=0)
    cx = lx + len(mid) / 2.0; half = 60.0
    x0, x1 = int(cx - half), int(cx + half); y0 = int(mid.min()) - 34; y1 = int(mid.max()) + 20; S_ = 4
    yb = float(np.interp(cx, np.arange(len(mid)) + lx, mid)) + 3.0
    xs = x0 + (np.arange((x1 - x0) * S_) + 0.5) / S_; ys = y0 + (np.arange((y1 - y0) * S_) + 0.5) / S_
    u = (xs - cx) / half
    bottom = yb - 4.0 * u * u - 5.0 * np.clip((np.abs(u) - 0.78) / 0.22, 0, 1) ** 2            # lengkung landai, ujung membulat
    top = np.empty_like(xs)
    for i, X in enumerate(xs):
        k = int(X - ux); r = np.where(ua[:, k] > 200)[0] if 0 <= k < ua.shape[1] else []
        lip_top = uy + r.min() if len(r) else yb - 20
        top[i] = max(lip_top + 7.0, float(np.interp(X, np.arange(len(mid)) + lx, mid)) - 24.0)
    cover = ((ys[:, None] >= top[None, :]) & (ys[:, None] <= bottom[None, :])).astype(np.float32)
    cover *= np.clip((1.0 - np.abs(u)) / 0.10, 0, 1)[None, :]
    d = np.clip((bottom[None, :] - ys[:, None]) / 14.0, 0, 1)                                    # 0 = tepi bawah, 1 = di bawah bayangan bibir
    shade = 1.0 - 0.20 * np.clip((d - 0.45) / 0.55, 0, 1) - 0.22 * np.clip((np.abs(u) - 0.45) / 0.55, 0, 1)[None, :]
    edge = np.clip(1.0 - (bottom[None, :] - ys[:, None]) / 1.6, 0, 1)                             # garis tipis lembut di tepi bawah gigi
    rgb = base[None, None, :] * shade[..., None]
    rgb = rgb * (1 - 0.22 * edge[..., None])
    a = np.dstack([rgb * cover[..., None], cover * 255.0])
    a = cv2.resize(a.astype(np.float32), (x1 - x0, y1 - y0), interpolation=cv2.INTER_AREA)
    al = a[..., 3:4]; a[..., :3] = np.where(al > 0.5, a[..., :3] * 255.0 / np.maximum(al, 0.5), 0)
    return crop_visible(a, x0, y0)


def clothes():
    """Clothes + 'Layer 1' (goresan kerah yang di-clip ke Clothes)."""
    img, x, y = L("Clothes")
    top, tx, ty = L("Layer 1")
    t = np.array(top).astype(np.float32)
    t[..., 3] *= on_grid(np.array(img)[..., 3].astype(np.float32), x, y, top.width, top.height, tx, ty) / 255.0
    can = img.copy(); can.alpha_composite(Image.fromarray(t.astype(np.uint8), "RGBA"), (tx - x, ty - y))
    return can, x, y


def face_clean():
    """Face dengan kulit HALUS di balik alis. Isian asli di situ berupa bidang terang/gelap bersudut tajam + garis lepas: begitu alis bergerak
    (marah, bingung, terkejut) bekas bentuk alis terlihat sebagai 'alis hantu'. Daerah tapak alis diganti gradasi kulit lembut (rata-rata
    berbobot dari kulit di sekitarnya), sehingga bayangan rongga mata tetap ada tetapi tanpa tepi keras."""
    img, x, y = L("Face"); a = np.array(img).astype(np.float32); h, w = a.shape[:2]
    m = np.zeros((h, w), np.float32)
    for n in ("Eyebrow_L", "Eyebrow_R"):
        b = np.array(load(n))[..., 3]; bx, by = lay[n]["x"] - x, lay[n]["y"] - y
        fp = np.zeros((h, w), np.uint8); fp[by:by + b.shape[0], bx:bx + b.shape[1]] = (b > 12)
        fp = cv2.dilate(fp, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (45, 45)))
        up = np.zeros_like(fp); up[:-16] = fp[16:]; dn = np.zeros_like(fp); dn[14:] = fp[:-14]     # ruang gerak alis ke atas & sedikit ke bawah
        m = np.maximum(m, np.maximum(fp, np.maximum(up, dn)).astype(np.float32))
    inner = cv2.erode(((a[..., 3] > 250) & (lum(a) > 95)).astype(np.uint8), np.ones((9, 9), np.uint8)).astype(np.float32)   # bukan garis tepi wajah
    m = cv2.GaussianBlur(m * inner, (0, 0), 6)
    acc = np.zeros((h, w, 3), np.float32); wsum = np.zeros((h, w), np.float32)
    for sg, wt in ((10.0, 0.5), (22.0, 0.5)):                                # gradasi lembut: bentuk bayangan besar tetap, tepi keras & garis hilang
        ws = cv2.GaussianBlur(inner, (0, 0), sg); col = cv2.GaussianBlur(a[..., :3] * inner[..., None], (0, 0), sg) / np.maximum(ws, 1e-6)[..., None]
        acc += col * wt; wsum += wt * (ws > 0.02)
    k = (m * (wsum > 0.99))[..., None]
    a[..., :3] = a[..., :3] * (1 - k) + acc * k
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"), x, y


def eyebrow(name):
    """Alis: hanya pigmen gelapnya. Layer asli membawa bidang kulit terang bergaris tepi di sekeliling alis; bidang itu ikut bergerak bersama
    alis dan terlihat sebagai tambalan di dahi/kelopak."""
    img, x, y = L(name); a = np.array(img).astype(np.float32)
    a[..., 3] *= np.clip((132.0 - lum(a)) / 34.0, 0, 1)
    a = keep_components(a, min_frac=0.05)
    return crop_visible(a, x, y)


def cleaned(name):
    img, x, y = L(name)
    return crop_visible(keep_components(np.array(img).astype(np.float32), min_frac=0.03), x, y)


# ----------------------------------------------------------------------------------------------- susunan (bawah -> atas)
def eyes(side, tag):
    return [
        (f"eyewhite-{tag}", lambda: eye_white(side), f"eyeWhite{tag.upper()}"),
        (f"irides-{tag}", lambda: paste_at([iris_synced(side), L(f"Pupil_{side}"), L(f"Eye_Highlight_{side}")]), f"iris{tag.upper()}"),
        (f"facedetail-{tag} 4", lambda: eye_lower(side), f"lidLow{tag.upper()}"),
        (f"eyelash-{tag}", lambda: eye_upper(side), f"lash{tag.upper()}"),
        (f"facedetail-{tag} 5", lambda: L(f"Eyelid_Crease_{side}"), None),
    ] + [(f"facedetail-{tag} {11 + i}" if c < 1.0 else f"facedetail-{tag} 6", (lambda c=c: blink_frame(side, c)), f"blink{tag.upper()}")
         for i, c in enumerate(BLINK_AT)]


def arm(side, tag):
    names = [f"Arm_Upper_{side}", f"Arm_Lower_{side}", f"Hand_{side}"]       # urutan tumpuk PSD: tangan paling atas
    return [(f"handwear-{tag} {i + 1}", (lambda n=n: cleaned(n)), f"arm{tag.upper()}") for i, n in enumerate(names)]


def S(name, src, role=None):
    return (name, (lambda: L(src)), role)


STACK = (
    [("topwear 4", neck_back_fill, None),                     # paling belakang: hanya terlihat bila ada celah
     ("facedetail 2", hair_back_trimmed, None),
     ("facedetail 1", hair_fill, None),
     ("topwear 3", neck_body, "neckBend"),
     ("topwear 1", clothes, "clothes"),
     S("facedetail-l 2", "Ear_R"), S("facedetail-r 2", "Ear_L"),
     ("face", face_clean, "face")]
    + eyes("R", "l") + eyes("L", "r")
    + [("facedetail 11", mouth_open, "mouthCavity"),
       ("facedetail 14", mouth_teeth, "mouthTeeth"),
       ("facedetail 15", lower_lip, "mouthLower"),
       ("facedetail 16", upper_lip, "mouthRef"),
       ("eyebrow-l", lambda: eyebrow("Eyebrow_R"), None), ("eyebrow-r", lambda: eyebrow("Eyebrow_L"), None),
       S("facedetail-l 3", "Hair_Side_R"), ("facedetail-r 3", side_l_upper, "braidAnchor"),
       S("facedetail 21", "Hair_Top"),
       S("facedetail 23", "Hair_Lock_R"),
       ("topwear 2", braid, "braid")]
    + arm("R", "l") + arm("L", "r")
    + [S("facedetail 30", "Tiara"),
       S("facedetail-r 7", "Earring_L", "dangle")]
)


def scaled(img):
    if SCALE == 1.0: return img
    return img.resize((max(1, round(img.width * SCALE)), max(1, round(img.height * SCALE))), Image.LANCZOS)


def main():
    psd = PSDImage.new("RGBA", (W, H))     # mode RGBA wajib (RGB mengubah alpha jadi mask layer)
    roles = {}
    for name, make, role in STACK:
        img, x, y = make()
        x -= CX; y -= CY
        img = scaled(img); x = round(x * SCALE); y = round(y * SCALE)
        psd.append(PixelLayer.frompil(img, psd, name, top=y, left=x))
        if role: roles.setdefault(role, []).append(name)
        print(f"  + {name:16s} ({img.width}x{img.height} @ {x},{y}) {role or ''}")
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    psd.save(OUT)
    # joints disimpan menurut tag: PSD "R" -> handwear-l (armL), PSD "L" -> handwear-r (armR)
    json.dump(dict(roles=roles, canvas=dict(w=W, h=H, scale=SCALE), crop=[CX, CY, CW, CH], pivots=PIVOTS,
                   joints={"armL": JOINTS["R"], "armR": JOINTS["L"]}, braidRows=BRAID_ROWS, blinkAt=BLINK_AT),
              open(ROLES, "w", encoding="utf8"), indent=1)
    print("saved", OUT, f"{os.path.getsize(OUT)/1e6:.1f} MB", f"canvas {W}x{H}")


if __name__ == "__main__":
    main()

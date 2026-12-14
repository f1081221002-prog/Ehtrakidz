import os
"""
Merakit PSD khusus Cubism/PSD2Live untuk karakter "Used#4" (Assets/Design/Live2D/Used#4/Used#4.psd) - standar sama dengan Used#2:
 - Layer dibaca langsung dari PSD user (TIDAK diubah) dan di-cache sebagai PNG di Tools/Live2DCubism/work/used4.
 - nama layer = tag PSD2Live; data "_L" (layar kiri) = karakter KANAN ("-r"), "_R" = karakter KIRI ("-l"). Bagian kepala = `facedetail`.
 - Mata: kedip bergambar (tahap digambar utuh). Mulut: dua bibir padat bergerak, garis atas yang terputus disambung, gigi RATA terpisah.
 - Leher satu lapis (neck_blend.py), garis rahang hanya milik wajah.
 - Topi dipisah: bulu (berayun halus) di balik badan topi. Lengan layar-kiri bersendi (bergestur); tangan di pinggang diam.
 - Kanvas 2702x5400 px (rasio = 633x1265, skala kepala sama dengan Used#1/#2), diskala L2D_SCALE.
Hasil: out/Used4_Cubism.psd dan out/Used4_roles.json.
"""
import json, os
import cv2
import numpy as np
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

import neck_blend

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Design", "Live2D", "Used#4", "Used#4.psd")
WORK = os.path.join(ROOT, "Tools", "Live2DCubism", "work", "used4")
OUT = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "Used4_Cubism.psd")
ROLES = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "Used4_roles.json")

CX, CY, CW, CH = 49, -60, 2702, 5400               # kotak di koordinat PSD asli (2796x5340); badan di tengah (x=1400)
SCALE = float(os.environ.get("L2D_SCALE", "0.55"))
W, H = round(CW * SCALE), round(CH * SCALE)
TEETH_HALF = 46.0                                  # setengah lebar gigi (px PSD)
# terusan helai samping ke balik leher: (lapis, rentang kolom ujung helai, arah aliran)
HAIR_TAILS = (("Hair_Side_R", (1190, 1290), (0.85, 0.53)), ("Hair_Side_L", (1535, 1640), (-0.85, 0.53)))
HAIR_TAIL_LEN = 90
COLLAR_TIP = ((1259, 1640), (1296, 1640), (1296, 1668), (1268, 1668), (1259, 1665))     # ujung runcing kerah kiri
MOUTH_EDGE = (86.0, 36.0, 38.0); MOUTH_EDGE_W = 2.8          # warna & tebal garis tepi bawah rongga
JAW_STUBS = ((1264, 1286), (1546, 1566))        # rentang kolom juluran garis leher di bawah rahang
LIP_SAMPLE = 8                               # baris (di bawah tengah garis) sumber warna terusan bibir bawah
USER_LASH_OVERLAP = 5.0; LOWER_PALE = 212.0; WHITE_UP = 6.0; WHITE_DOWN = 1.0; WHITE_SHADE = 0.55
LID_LUM = 135.0                                    # bulu mata karakter ini bergradasi terang: apa pun di bawah kecerahan ini = tinta kelopak

# sendi lengan yang bergestur (layar kiri): bahu, siku, pergelangan, ujung jari (px PSD), lalu tekukan siku terbesar (derajat).
# Lengan layar kanan (tangan di pinggang) sengaja tidak digerakkan agar tangannya tetap menempel.
JOINTS = {"L": [1000, 2080, 700, 3220, 425, 4060, 365, 4660, 74]}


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
FIXED = {}                                         # layer yang diperbaiki di memori (PSD user tidak diubah)
def load(n): return FIXED[n].copy() if n in FIXED else Image.open(lay[n]["path"]).convert("RGBA")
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


def _clean_face_eyes():
    """Face: sisa garis mata putus-putus di rongga mata (bekas garis kelopak pada gambar dasar) dihapus. Garis itu muncul sebagai cincin
    samar di sekeliling mata saat terpejam (tertawa/kedip), karena kulit kelopak penutup diambil dari piksel Face ini."""
    img = Image.open(lay["Face"]["path"]).convert("RGBA"); fx, fy = lay["Face"]["x"], lay["Face"]["y"]
    a = np.array(img); rgb = a[..., :3].copy(); lm = lum(rgb.astype(np.float32)); mask = np.zeros(lm.shape, np.uint8)
    hard = cv2.dilate(((lm < 150) | (a[..., 3] < 250)).astype(np.uint8), np.ones((9, 9), np.uint8)) > 0       # garis tepi wajah/hidung tetap
    for side in ("L", "R"):
        ns = [f"Eyelid_Upper_{side}", f"Eyelid_Lower_{side}", f"Eyelid_Crease_{side}", f"Eye_Closed_{side}", f"Eye_White_{side}"]
        x0 = max(0, min(lay[n]["x"] for n in ns) - 30 - fx); y0 = max(0, min(lay[n]["y"] for n in ns) - 30 - fy)
        x1 = min(lm.shape[1], max(lay[n]["x"] + META[n]["w"] for n in ns) + 30 - fx); y1 = min(lm.shape[0], max(lay[n]["y"] + META[n]["h"] for n in ns) + 46 - fy)
        sub = lm[y0:y1, x0:x1]; ref = cv2.GaussianBlur(sub, (0, 0), 9.0)
        thin = ((np.abs(ref - sub) > 3.0) & ~hard[y0:y1, x0:x1]).astype(np.uint8)
        mask[y0:y1, x0:x1] = cv2.dilate(thin, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5)))
    a[..., :3] = cv2.inpaint(rgb, mask, 5, cv2.INPAINT_TELEA)
    return Image.fromarray(a, "RGBA")

FIXED["Face"] = _clean_face_eyes()


# ----------------------------------------------------------------------------------------------- mata
def eye_white_old(side):
    """Putih mata: buang kait/garis tipis di tepi (menyembul saat kelopak bergerak), tutup lubang kecil, lalu tambahkan
    Eye_Shadow di atasnya (di PSD user bayangan ini DI BAWAH iris dan di-clip ke putih mata)."""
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
    soft = np.clip(cv2.GaussianBlur(big.astype(np.float32), (0, 0), 1.2) * 1.4, 0, 1)
    hole = (big > 0) & (a[..., 3] < 200)
    a[..., :3][hole] = np.median(a[..., :3][a[..., 3] > 240], axis=0)
    a[..., 3] = np.where(big > 0, 255.0, a[..., 3]) * soft
    white = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")
    sh, sx, sy = L(f"Eye_Shadow_{side}")
    s_ = np.array(sh).astype(np.float32); s_[..., 3] *= on_grid(a[..., 3], x, y, sh.width, sh.height, sx, sy) / 255.0
    white.alpha_composite(Image.fromarray(s_.astype(np.uint8), "RGBA").crop((max(0, x - sx), max(0, y - sy), sh.width, sh.height)),
                          (max(0, sx - x), max(0, sy - y)))
    # putih mata HANYA di bukaan: dari sedikit di balik goresan kelopak atas sampai tengah garis kelopak bawah (tak ada putih menyembul)
    w_ = np.array(white).astype(np.float32); cols = np.arange(w_.shape[1]) + x; rows = np.arange(w_.shape[0])[:, None] + y
    # bayangan pucat kelopak atas (dibuang dari lapis bulu mata agar tak jadi serpihan saat berkedip) dipanggang ke putih mata: tanpa itu
    # sudut luar mata berupa putih terang bertepi tegak -> bulu mata atas & bawah tampak terputus di sudut
    ur = on_grid(np.array(load(f"Eyelid_Upper_{side}")).astype(np.float32), lay[f"Eyelid_Upper_{side}"]["x"], lay[f"Eyelid_Upper_{side}"]["y"], w_.shape[1], w_.shape[0], x, y)
    pa = (ur[..., 3] / 255.0 * np.clip((lum(ur) - 182.0) / 30.0, 0, 1))[..., None]
    w_[..., :3] = w_[..., :3] * (1 - pa) + ur[..., :3] * pa
    wc = np.where((w_[..., 3] > 128).any(axis=0))[0]; ci = np.arange(w_.shape[1])
    w_[..., 3] *= (np.clip((ci - wc.min() + 1) / 6.0, 0, 1) * np.clip((wc.max() - ci + 1) / 6.0, 0, 1))[None, :]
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
    c, x = lid_curve(f"Eyelid_Upper_{side}", lambda r: r.max(), LID_LUM)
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
    return cv2.GaussianBlur(out.astype(np.float32).reshape(1, -1), (0, 0), 1.0).ravel(), x


def eye_upper_auto(side):
    """Bulu mata + kelopak ATAS. Pinggiran pucat semi-transparan dan sisa tinta tepi iris yang menjulur turun dari goresan
    (jadi serpihan saat mata melirik/berkedip) dibuang."""
    img, x, y = L(f"Eyelid_Upper_{side}")
    a = np.array(img).astype(np.float32)
    PAD = 12
    a = np.concatenate([a, np.zeros((PAD,) + a.shape[1:], np.float32)], axis=0)
    a[..., 3] *= np.clip((212.0 - lum(a)) / 30.0, 0, 1)
    bottom, bx = upper_bottom(side)
    rows = np.arange(a.shape[0])[:, None] + y
    cols = np.arange(a.shape[1]) + x
    a[..., 3] *= np.clip(bottom[np.clip(cols - bx, 0, len(bottom) - 1)][None, :] + 2.5 - rows, 0, 1)
    # di PSD sayap bulu mata di sudut mata terbelah MENDATAR di batas lapis kelopak atas/bawah: di antara keduanya ada 1-3 baris yang
    # tak padat (garis terang mendatar). Di kolom tempat kelopak bawah mulai tepat di bawah tepi lapis ini, warna baris padat terakhir
    # diteruskan turun sampai menumpang 3 px di atas kelopak bawah -> sayap menyatu, juga saat kedua lapis bergerak sedikit berbeda.
    lo = on_grid(np.array(load(f"Eyelid_Lower_{side}")).astype(np.float32), lay[f"Eyelid_Lower_{side}"]["x"], lay[f"Eyelid_Lower_{side}"]["y"], a.shape[1], a.shape[0], x, y)
    for c in range(a.shape[1]):
        ru = np.where(a[:, c, 3] > 200)[0]
        if not len(ru): continue
        ru = ru[-1]; rl = np.where(lo[ru + 1:ru + 9, c, 3] > 200)[0]
        if not len(rl) or lum(lo[ru + 1 + rl[0]:ru + 2 + rl[0], c:c + 1])[0, 0] > 150: continue
        e = min(ru + 1 + rl[0] + 3, a.shape[0])
        rs = max(ru - 3, 0)                                            # baris terbawah lapis ini sendiri lebih terang (tepi potongan) -> ikut ditimpa
        if a[rs, c, 3] < 200: continue
        a[rs + 1:e, c, :3] = a[rs, c, :3]; a[rs + 1:e, c, 3] = 255
    return crop_visible(a, x, y)


def eye_lower_auto(side):
    """Kelopak BAWAH (diam; melebur di akhir kedip). Piksel putih mata yang ikut menempel di lapis ini dibuang: kalau tidak,
    pita putih itu menutupi iris saat mata melirik ke bawah."""
    img, x, y = L(f"Eyelid_Lower_{side}")
    a = np.array(img).astype(np.float32)
    lm = lum(a); sat = a[..., :3].max(axis=2) - a[..., :3].min(axis=2)
    a[..., 3] *= np.clip((LOWER_PALE - lm) / 30.0, 0, 1)
    # abu-abu/putih tak berwarna (putih mata & bayangannya) juga dibuang; tinta bulu mata (gelap) dan rona kulit merah muda tetap
    # ... hanya di rentang gerak iris; di sudut luar garis tepi pucat itu justru batas rapi putih mata dengan kulit
    ix, iw = lay[f"Iris_{side}"]["x"], load(f"Iris_{side}").width; cols = np.arange(a.shape[1]) + x
    reach = (np.clip((cols - (ix - 0.3 * iw)) / 10.0, 0, 1) * np.clip((ix + 1.3 * iw - cols) / 10.0, 0, 1))[None, :]
    keep = np.maximum(np.clip((125.0 - lm) / 25.0, 0, 1), np.clip((sat - 22.0) / 14.0, 0, 1))
    a[..., 3] *= 1.0 - reach * (1.0 - keep)
    return crop_visible(a, x, y)


def eye_white(side):
    """Putih mata utuh & polos. (1) BENTUK: seluruh bukaan mata di antara goresan kelopak atas dan bawah terisi (putih asli tak mengisi
    sudut-sudutnya -> kulit terlihat di dalam mata saat iris/kelopak bergerak). (2) WARNA: gambar asli punya tiga nada bertepi keras
    (putih terang di sudut, abu-abu 'bayangan iris' di tengah) yang DIAM ketika iris bergerak, sehingga iris, abu-abu dan putih tampak
    sebagai tiga potongan. Diganti satu gradasi halus: bayangan kelopak di atas -> putih di bawah, dari warna gambar aslinya."""
    img, ox, oy = eye_white_old(side); o = np.array(img).astype(np.float32)
    up, ux = upper_bottom(side); lo, lx = lid_curve(f"Eyelid_Lower_{side}", lambda r: np.median(r), 110.0)
    lo = cv2.GaussianBlur(lo.reshape(1, -1), (0, 0), 3.0).ravel()
    oc = np.where((o[..., 3] > 128).any(axis=0))[0] + ox
    c0, c1 = max(ux, lx), min(ux + len(up), lx + len(lo))
    if side == "L": c1 = min(c1, oc.max() + 3)                       # sudut DALAM mata terbuka (tak ada goresan penutup) -> tak diperluas ke sana
    else: c0 = max(c0, oc.min() - 3)
    x = min(ox, c0) - 4; y = int(min(oy, up.min() - 12)); w = max(ox + o.shape[1], c1) + 4 - x; h = int(max(oy + o.shape[0], lo.max() + 10)) - y
    a = on_grid(o, ox, oy, w, h, x, y)
    cols = np.arange(w) + x; rows = (np.arange(h) + y)[:, None].astype(np.float32)
    upc = up[np.clip(cols - ux, 0, len(up) - 1)][None, :]; loc = lo[np.clip(cols - lx, 0, len(lo) - 1)][None, :]
    colf = (np.clip((cols - c0 - 1) / 4.0, 0, 1) * np.clip((c1 - 2 - cols) / 4.0, 0, 1))[None, :]
    inside = np.clip(rows - (upc - WHITE_UP) + 0.5, 0, 1) * np.clip((loc + WHITE_DOWN) - rows + 0.5, 0, 1) * colf
    op = o[o[..., 3] > 240]; lv = lum(op)
    W = np.median(op[lv >= np.percentile(lv, 80)][:, :3], axis=0); S = np.median(op[lv <= np.percentile(lv, 30)][:, :3], axis=0)
    depth = np.maximum((loc - upc) * WHITE_SHADE, 10.0)
    t = np.clip((rows - upc) / depth, 0, 1); t = t * t * (3 - 2 * t)
    a[..., :3] = S[None, None, :] + (W - S)[None, None, :] * t[..., None]
    near = cv2.dilate((a[..., 3] > 128).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (41, 41))).astype(np.float32)
    near = cv2.GaussianBlur(near, (0, 0), 3.0)
    inner = np.clip((oc.max() - 8 - cols) / 45.0, 0, 1) if side == "L" else np.clip((cols - oc.min() - 8) / 45.0, 0, 1)
    add = cv2.GaussianBlur(inside * near * inner[None, :], (0, 0), 0.8)     # ke arah sudut dalam, bentuk asli (meruncing lembut) dipertahankan
    a[..., 3] = np.maximum(a[..., 3], 255.0 * add)
    # tepi bawah: putih berhenti di TENGAH goresan kelopak bawah (bukan melewatinya) -> tak ada putih menyembul di bawah bulu mata tipis
    inlo = ((cols >= lx) & (cols < lx + len(lo)))[None, :]
    a[..., 3] *= np.where(inlo, np.clip(loc - 1.0 - rows + 0.5, 0, 1), 1.0)
    return crop_visible(a, x, y)


# ---- bulu mata hasil SUNTINGAN TANGAN pengguna (user_edits/used4_lash_{L,R}.png: kelopak atas+bawah di atas hijau, skala 3x).
# Pengguna menyatukan sayap bulu mata atas & bawah di sudut mata dan membuang sisa putih. Gambar itu dipakai apa adanya, lalu dibagi
# lagi jadi lapis atas (ikut berkedip) dan bawah (diam) menurut lapis otomatis terdekat; lapis atas menumpang beberapa px di atas
# lapis bawah dengan piksel yang SAMA, jadi tak ada sambungan saat diam.
_USER_LASH = {}


def user_lash(side):
    if side in _USER_LASH: return _USER_LASH[side]
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "user_edits", f"used4_lash_{side}.png")
    ns = [f"Eye_White_{side}", f"Eye_Shadow_{side}", f"Iris_{side}", f"Eyelid_Lower_{side}", f"Eyelid_Upper_{side}", f"Eyelid_Crease_{side}"]
    ps = [L(n) for n in ns]
    x0 = min(q[1] for q in ps) - 30; y0 = min(q[2] for q in ps) - 30
    w = max(q[1] + q[0].width for q in ps) + 30 - x0; h = max(q[2] + q[0].height for q in ps) + 50 - y0
    u = np.array(Image.open(path).convert("RGB")).astype(np.float32)
    assert u.shape[1] == w * 3 and u.shape[0] == h * 3, (u.shape, w, h)
    al = 1.0 - np.clip((u[..., 1] - np.maximum(u[..., 0], u[..., 2])) / 255.0, 0, 1)        # lepas kunci hijau (0,255,0)
    al = np.where(al < 0.08, 0.0, al)
    col = (u - (1.0 - al)[..., None] * np.array([0, 255, 0], np.float32)) / np.maximum(al, 1e-3)[..., None]
    pm = np.dstack([np.clip(col, 0, 255) * al[..., None], al * 255.0])
    pm = cv2.resize(pm, (w, h), interpolation=cv2.INTER_AREA)
    a = pm.copy(); a[..., :3] = pm[..., :3] / np.maximum(pm[..., 3:4] / 255.0, 1e-3)
    a = np.clip(a, 0, 255)
    a[..., 1] = np.minimum(a[..., 1], (a[..., 0] + a[..., 2]) / 2.0)                         # buang sisa rona hijau di tepi
    # Hanya piksel yang BENAR-BENAR diubah pengguna yang diambil dari gambar itu; sisanya memakai lapis otomatis apa adanya
    # (warna & transparansi persis - bagian merah muda tembus pandang tak bisa dipulihkan utuh dari gambar berlatar hijau).
    cv = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for im_, lx_, ly_ in (L(f"Eyelid_Lower_{side}"), eye_upper_auto(side)): cv.alpha_composite(im_, (lx_ - x0, ly_ - y0))
    ref = Image.new("RGBA", (w, h), (0, 255, 0, 255)); ref.alpha_composite(cv)
    ref = np.array(ref.convert("RGB").resize((w * 3, h * 3), Image.LANCZOS)).astype(np.float32)
    ch = (np.abs(ref - u).sum(axis=2) > 40).astype(np.float32)
    ch = cv2.resize(cv2.dilate(ch, np.ones((5, 5), np.uint8)), (w, h), interpolation=cv2.INTER_AREA)
    k = np.clip(cv2.GaussianBlur(ch, (0, 0), 0.8) * 3.0, 0, 1)[..., None]
    au = np.array(cv).astype(np.float32)
    pa, pu = au[..., 3:4] / 255.0, a[..., 3:4] / 255.0
    rgb = au[..., :3] * pa * (1 - k) + a[..., :3] * pu * k; al2 = pa * (1 - k) + pu * k
    a = np.dstack([rgb / np.maximum(al2, 1e-3), al2 * 255.0]); a = np.clip(a, 0, 255)
    # pembagian atas/bawah: jarak ke lapis otomatis masing-masing
    um = on_grid(np.array(eye_upper_auto(side)[0]).astype(np.float32), *eye_upper_auto(side)[1:], w, h, x0, y0)[..., 3] > 128
    lm = on_grid(np.array(eye_lower_auto(side)[0]).astype(np.float32), *eye_lower_auto(side)[1:], w, h, x0, y0)[..., 3] > 128
    du = cv2.distanceTransform((~um).astype(np.uint8), cv2.DIST_L2, 5); dl = cv2.distanceTransform((~lm).astype(np.uint8), cv2.DIST_L2, 5)
    wu = np.clip((dl - du + USER_LASH_OVERLAP) / 2.0, 0, 1)                                 # 1 = milik lapis atas (menumpang ke bawah)
    wl = np.clip((du - dl + 1.0) / 2.0, 0, 1)
    up = a.copy(); up[..., 3] *= wu; lo = a.copy(); lo[..., 3] *= wl
    _USER_LASH[side] = (crop_visible(up, x0, y0), crop_visible(lo, x0, y0))
    return _USER_LASH[side]


def eye_upper(side): return user_lash(side)[0]


def eye_lower(side): return user_lash(side)[1]


# ---- kedip bergambar: tiap tahap = "kulit kelopak" (piksel Face asli, menutupi bola mata di atas garis kelopak) + bulu mata yang
# diturunkan per kolom (di resolusi penuh, tajam). Putih mata & iris tak diubah bentuknya. Tahap terakhir = gambar mata tertutup artist.
BLINK_AT = [0.2, 0.42, 0.64, 0.83, 1.0]


def closed_lashes(side):
    """Hanya bulu mata gelap dari gambar mata tertutup (untuk menambal kulit kelopak)."""
    img, x, y = L(f"Eye_Closed_{side}")
    a = np.array(img).astype(np.float32)
    a[..., 3] *= np.clip((LID_LUM - lum(a)) / 35.0, 0, 1)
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
        dark = (closed[..., 3] > 25) & (lum(skin) < 178)
        hole = cv2.dilate(dark.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9)))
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
        lash[..., 3] *= 1.0 - edge * (1.0 - np.clip((LID_LUM + 15.0 - lum(lash)) / 30.0, 0, 1))
        core = cv2.morphologyEx((lash[..., 3] > 140).astype(np.uint8), cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7)))
        n_, lab_, st_, _c = cv2.connectedComponentsWithStats(core, 8)
        core = (lab_ == 1 + int(np.argmax(st_[1:, 4]))).astype(np.uint8)
        near = cv2.dilate(core, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (31, 31)))               # ujung-ujung runcing tetap ikut
        lash[..., 3] *= cv2.GaussianBlur(near.astype(np.float32), (0, 0), 1.0)
        lash[..., :3] *= lash[..., 3:4] / 255.0
        mx = np.tile(np.arange(w, dtype=np.float32), (h, 1))
        my = np.arange(h, dtype=np.float32)[:, None] - drop.astype(np.float32)[None, :]
        over = cv2.remap(lash.astype(np.float32), mx, my.astype(np.float32), cv2.INTER_CUBIC, borderMode=cv2.BORDER_CONSTANT, borderValue=0)
        over = np.clip(over, 0, 255)
        over[..., :3] = np.where(over[..., 3:4] > 0.5, over[..., :3] * 255.0 / np.maximum(over[..., 3:4], 0.5), 0)
    patch = skin.copy(); patch[..., 3] = np.clip(cv2.GaussianBlur(cover, (0, 0), 0.8) * face[..., 3], 0, 255)
    out = Image.fromarray(np.clip(patch, 0, 255).astype(np.uint8), "RGBA")
    if over is not None:
        crease = grid(*L(f"Eyelid_Crease_{side}")); crease[..., 3] *= patch[..., 3] / 255.0
        out.alpha_composite(Image.fromarray(np.clip(crease, 0, 255).astype(np.uint8), "RGBA"))
        out.alpha_composite(Image.fromarray(np.clip(over, 0, 255).astype(np.uint8), "RGBA"))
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
    dark = (lum(c) < 70) & (m > 0.5)
    bottom = column_curve(dark, y, lambda r: r.max())
    rows = np.arange(c.shape[0])[:, None] + y
    m = m * np.clip(bottom[None, :] + 1.5 - rows, 0, 1)
    c[..., 3] = np.clip(cv2.GaussianBlur(m, (0, 0), 0.9) * 255.0, 0, 255)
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
    """Bibir bawah padat (termasuk bayangan dagu). Saat diam = gambar asli; di balik garis bibir atas ia diteruskan ke atas dengan
    warna bibir, sehingga celah apa pun antara rongga dan bibir saat membuka tetap berwarna bibir (bukan kulit pucat)."""
    c, m, x, y = over_face("Mouth_Lower_Lip_Closed", thresh=6.0)
    soft = cv2.GaussianBlur(cv2.dilate(m, np.ones((5, 5), np.uint8)), (0, 0), 2.5)
    rows = np.arange(c.shape[0])[:, None] + y
    mid = cv2.GaussianBlur(mid_for(x, c.shape[1]).reshape(1, -1), (0, 0), 3).ravel()
    cols = np.where((m > 0.5).sum(axis=0) > 0)[0]; half = 0.5 * (cols.max() - cols.min()); cx = 0.5 * (cols.max() + cols.min())
    tone = np.zeros((1, c.shape[1], 3), np.float32); ea = np.zeros_like(soft)
    for k in range(c.shape[1]):
        src = min(max(int(round(mid[k] - y)) + LIP_SAMPLE, 0), c.shape[0] - 1)
        tone[0, k] = c[src, k, :3]; ea[:, k] = soft[src, k]
    tone = cv2.GaussianBlur(tone, (0, 0), 6.0)                            # rata antar kolom (tanpa garis-garis tegak)
    hid = np.clip((mid[None, :] + 3.0 - rows) / 2.0, 0, 1)[..., None]     # hanya baris yang tersembunyi di balik garis atas
    c[..., :3] = c[..., :3] * (1 - hid) + tone * hid
    up = np.clip((rows - (mid[None, :] - 6.0)) / 3.0, 0, 1)               # mulai 6 px di atas tengah garis (tertutup bibir atas)
    inner = np.clip((1.0 - np.abs(np.arange(c.shape[1]) - cx) / half) / 0.06, 0, 1)[None, :]      # ujung sudut tidak diperlebar
    below = np.clip((rows - mid[None, :]) / 3.0, 0, 1)
    soft = np.where(rows < mid[None, :] + 6.0, np.maximum(soft * below, ea * up * inner), soft)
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


def outline_bottom(img, x, y):
    """Garis tegas di tepi bawah rongga: saat mulut membuka/menutup yang terlihat bentuk yang membesar/mengecil, bukan bercak samar."""
    a = np.array(img).astype(np.float32); h, w = a.shape[:2]
    a[..., 3] = np.clip((a[..., 3] - 128.0) * 2.0 + 128.0, 0, 255)
    solid = a[..., 3] > 128
    bottom = np.array([np.where(solid[:, c])[0].max() if solid[:, c].any() else -100 for c in range(w)], np.float32)
    rows = np.arange(h, dtype=np.float32)[:, None]
    # tepi bawah MULUS: selubung bawah yang dihaluskan (tepi aslinya bergerigi; saat mulut terbuka lebar geriginya membesar)
    okc = bottom > -50
    if okc.sum() > 12:
        env = cv2.erode(np.where(okc, bottom, 1e4).reshape(1, -1).astype(np.float32), np.ones((1, 9), np.uint8)).ravel()
        env = np.minimum(cv2.GaussianBlur(np.where(okc, env, env[okc].min()).reshape(1, -1), (0, 0), 3.0).ravel(), bottom)
        bottom = np.where(okc, env, bottom)
        a[..., 3] *= np.clip(bottom[None, :] + 0.5 - rows, 0, 1)
        # bentuk akhir: SATU lengkung (parabola) dari sudut ke sudut - tepi aslinya berlekuk V runcing di tengah & bergelombang.
        # Kolom yang lebih pendek dari lengkung diteruskan ke bawah dengan warna dasarnya; yang lebih panjang dipotong.
        cc = np.where(okc)[0]; xa, xb = cc.min(), cc.max(); u = (np.arange(w) - 0.5 * (xa + xb)) / max(1.0, 0.5 * (xb - xa))
        topc = np.array([np.where(solid[:, c])[0].min() if solid[:, c].any() else 0 for c in range(w)], np.float32)
        ends = 0.5 * (bottom[xa] + bottom[xb]); depth = float(np.percentile(bottom[cc], 88)) - ends
        tgt = ends + depth * np.clip(1.0 - u * u, 0, 1)
        for c in cc:
            b0 = int(bottom[c]); t1 = int(np.ceil(tgt[c]))
            if t1 > b0 and b0 - 2 >= 0:
                t1 = min(t1, h - 1); a[b0 - 1:t1 + 1, c, :3] = a[max(b0 - 3, 0), c, :3]; a[b0 - 1:t1 + 1, c, 3] = 255.0
        a[..., 3] *= np.clip(tgt[None, :] + 0.5 - rows, 0, 1) * okc[None, :] * (rows >= topc[None, :] - 0.5)
        bottom = np.where(okc, np.maximum(tgt, topc + 1.0), bottom)
    line = np.clip((MOUTH_EDGE_W - (bottom[None, :] - rows)) / 1.5, 0, 1) * (a[..., 3] > 0)
    a[..., :3] = a[..., :3] * (1 - line[..., None]) + np.array(MOUTH_EDGE, np.float32) * line[..., None]
    return crop_visible(a, x, y)


def mouth_open():
    """Rongga + lidah + gigi digabung jadi SATU lapis (gerakannya memang sama; gigi yang sangat tipis sebagai mesh terpisah berlubang)."""
    parts = [snap_top_to_line(*L("Mouth_Inner")), clip_to_inner("Mouth_Tongue")]               # gigi: lapis tersendiri (mouth_teeth)
    return outline_bottom(*cut_above_line(*paste_at(parts)))


def mouth_teeth():
    """Gigi atas RATA (sedikit melengkung seperti deretan gigi), tidak mengikuti lekuk bibir atas. Diam menempel di wajah; saat diam
    tertutup penuh oleh kedua bibir, saat mulut terbuka tersingkap oleh gerak bibir."""
    up, ux, uy = upper_lip(); ua = np.array(up)[..., 3]
    mid, lx = line_mid()
    base = np.median(np.array(load("Mouth_Teeth")).astype(np.float32)[..., :3][np.array(load("Mouth_Teeth"))[..., 3] > 250], axis=0)
    cx = lx + len(mid) / 2.0; half = TEETH_HALF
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


# ----------------------------------------------------------------------------------------------- garis bibir, rambut, leher, topi
def bridge_upper_line():
    """Garis bibir atas di PSD terputus di tengah sehingga mulut tertutup tampak patah. Sambung dengan garis tipis sewarna ujungnya."""
    im = Image.open(lay["Mouth_Line_Upper"]["path"]).convert("RGBA"); a = np.array(im).astype(np.float32)
    dark = (a[..., 3] > 150) & (lum(a) < 100)
    has = dark.any(axis=0); w = im.width; mid = w // 2
    if has[mid]: return im
    xl = mid - int(np.argmax(has[:mid][::-1])) - 1; xr = mid + int(np.argmax(has[mid:]))
    x0, x1 = xl - 10, xr + 10
    yc = lambda x: float(np.where(dark[:, x])[0].mean())
    y0, y1 = yc(x0), yc(x1); ym = max(yc(xl), yc(xr)) + 0.8
    col = a[..., :3][dark & (np.abs(np.arange(w) - mid)[None, :] < (xr - xl))].mean(axis=0)
    S_ = 4; big = np.zeros((im.height * S_, w * S_), np.uint8)
    xs = np.linspace(x0, x1, 80); ys = np.interp(xs, [x0, xl, mid, xr, x1], [y0, yc(xl), ym, yc(xr), y1])
    cv2.polylines(big, [np.stack([xs * S_, (ys + 0.2) * S_], axis=1).astype(np.int32)], False, 255, int(2.4 * S_), cv2.LINE_AA)
    m = cv2.resize(big, (w, im.height), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
    out = a.copy(); out[..., :3] = a[..., :3] * (1 - m[..., None]) + col * m[..., None]; out[..., 3] = np.maximum(a[..., 3], m * 255.0)
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA")


FIXED["Mouth_Line_Upper"] = bridge_upper_line()

NECK_BOX = (1140, 1440, 1680, 1930)


def jaw_curve():
    img, x, y = L("Face")
    cols, j = neck_blend.jaw_from_alpha(img, x, y, 1232, 1600)
    pad = np.pad(j, 12, mode="edge")                                 # buang juluran kecil di tepi rahang
    j = np.array([np.median(pad[i:i + 25]) for i in range(len(j))], np.float32)
    return cols, cv2.GaussianBlur(j.reshape(1, -1), (0, 0), 2).ravel()


def face_head():
    """Face tanpa dua juluran kecil garis leher yang menggantung di bawah rahang (saat diam menimpa garis leher; saat kepala miring
    terlihat sebagai goresan). Tepi bawah di jendela itu disambung lurus dari rahang di kiri-kanannya."""
    img, x, y = L("Face"); a = np.array(img).astype(np.float32)
    rows = np.arange(a.shape[0])[:, None] + y
    for x0, x1 in JAW_STUBS:
        ends = [y + np.where(a[:, X - x, 3] > 128)[0].max() + 1.0 for X in (x0, x1)]
        cols = np.arange(x0, x1 + 1); line = np.interp(cols, (x0, x1), ends)
        a[:, x0 - x:x1 - x + 1, 3] *= 1.0 - np.clip(rows - (line[None, :] + 0.5), 0, 1)
    return crop_visible(a, x, y)


def neck_body():
    """Leher satu lapis tanpa salinan garis rahang, diteruskan ke balik wajah."""
    cols, jaw = jaw_curve()
    out = neck_blend.make_neck(NECK_BOX, L("Face"), [L("Neck")], cols, jaw, face_in_neck=False, extend=150)[0]
    return crop_visible(np.array(out).astype(np.float32), NECK_BOX[0], NECK_BOX[1])


def on_box(part, box):
    """(img,x,y) -> array RGBA premultiplied pada kotak PSD box."""
    img, x, y = part
    c = Image.new("RGBA", (box[2] - box[0], box[3] - box[1]), (0, 0, 0, 0)); c.paste(img, (x - box[0], y - box[1]))
    a = np.array(c).astype(np.float32); a[..., :3] *= a[..., 3:4] / 255.0
    return a


def under(top, bottom):
    """Komposit premultiplied: top di atas bottom."""
    return top + bottom * (1.0 - top[..., 3:4] / 255.0)


def unpremul(a):
    al = a[..., 3:4]; out = a.copy(); out[..., :3] = np.where(al > 0.5, a[..., :3] * 255.0 / np.maximum(al, 0.5), 0)
    return out


def slide(a, dx, dy):
    return cv2.warpAffine(a, np.float32([[1, 0, dx], [0, 1, dy]]), (a.shape[1], a.shape[0]), flags=cv2.INTER_LINEAR)


def hair_under_neck():
    """Hair_Back_Fill + terusan helai samping KE BALIK leher (searah aliran helai). Saat diam terusan tertutup leher; saat kepala
    miring ia ikut kepala, sehingga celah antara helai, rahang, dan leher terisi rambut (bukan latar atau bidang gelap yang diam)."""
    base_img, bx, by = L("Hair_Back_Fill")
    box = (min(bx, 1150), min(by, 1450), max(bx + base_img.width, 1680), max(by + base_img.height, 1760))
    base = on_box(L("Hair_Back_Fill"), box)
    H, W = base.shape[:2]; xs = np.arange(W)[None, :] + box[0]; ys = np.arange(H)[:, None] + box[1]
    ext = np.zeros_like(base)
    for src, (x0, x1), (dx, dy) in HAIR_TAILS:
        win = ((xs >= x0) & (xs < x1) & (ys >= 1540) & (ys < 1640)).astype(np.float32)[..., None]
        strand = under(on_box(L(src), box), base) * win
        for t in range(3, HAIR_TAIL_LEN + 1, 3): ext = under(ext, slide(strand, dx * t, dy * t))
    cover = on_box(neck_body(), box)[..., 3]
    for src, _w, _d in HAIR_TAILS: cover = np.maximum(cover, on_box(L(src), box)[..., 3])
    # penutup saat diam = leher + helai samping; celah sempit di antara keduanya ikut terisi agar terusan menyambung ke helai
    solid = cv2.morphologyEx((cover > 200).astype(np.uint8), cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (19, 19)))
    hidden = cv2.erode(solid, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (3, 3))).astype(np.float32)
    ext *= cv2.GaussianBlur(hidden, (0, 0), 0.8)[..., None]
    ext[..., :3] *= 0.88                                             # di balik leher: sedikit lebih gelap
    return crop_visible(unpremul(under(base, ext)), box[0], box[1])


def collar_tip_mask(box, grow=0):
    m = np.zeros((box[3] - box[1], box[2] - box[0]), np.uint8)
    pts = np.array([(px - box[0], py - box[1]) for px, py in COLLAR_TIP], np.int32)
    cv2.fillPoly(m, [pts], 255, cv2.LINE_AA)
    if grow: m = cv2.dilate(m, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * grow + 1, 2 * grow + 1)))
    return m.astype(np.float32) / 255.0


def collar_inside():
    """Neck_Shadow (rongga dalam kerah) diteruskan ke bawah di balik leher & kerah depan, supaya leher yang bergeser tidak
    menyingkap warna lapis di bawahnya."""
    img, x, y = L("Neck_Shadow")
    box = (x, y, x + img.width, y + img.height + 40)
    base = on_box((img, x, y), box); out = base
    for t in range(4, 37, 4): out = under(out, slide(base, 0.0, float(t)))
    cover = np.maximum(on_box(neck_body(), box)[..., 3], on_box(L("Clothes"), box)[..., 3])
    hidden = cv2.erode((cover > 248).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (3, 3))).astype(np.float32)
    ext = out * hidden[..., None]
    return crop_visible(unpremul(under(base, ext)), box[0], box[1])


def clothes_front():
    """Clothes tanpa ujung runcing kerah kiri yang menimpa leher (ujung itu dipindah ke balik leher: collar_tip)."""
    img, x, y = L("Clothes"); a = np.array(img).astype(np.float32)
    a[..., 3] *= 1.0 - collar_tip_mask((x, y, x + img.width, y + img.height))
    return crop_visible(a, x, y)


def collar_tip():
    """Ujung kerah kiri di BALIK leher, diteruskan sedikit searah lengkungnya: saat leher bergeser, bibir kerah tampak melingkar ke
    belakang leher (tidak menimpa leher dan tidak berujung melayang)."""
    box = (1220, 1610, 1350, 1700)
    tip = on_box(L("Clothes"), box) * collar_tip_mask(box, grow=4)[..., None]
    out = tip
    for t in range(2, 51, 2): out = under(out, slide(tip, 0.92 * t, -0.39 * t))
    return crop_visible(unpremul(out), box[0], box[1])


# bulu topi (di atas badan topi, di balik bidak): poligon px PSD
FEATHERS = [(1556, 352), (1640, 394), (1690, 468), (1732, 522), (1752, 570), (1748, 474), (1800, 496), (1832, 556), (1848, 654),
            (1844, 766), (1828, 798), (1802, 794), (1790, 768), (1772, 740), (1752, 706), (1738, 680), (1722, 664), (1690, 660),
            (1664, 632), (1638, 594), (1612, 550), (1580, 520), (1558, 478)]


def hat_masks():
    img, x, y = L("Hat")
    m = np.zeros((img.height * 4, img.width * 4), np.uint8)
    cv2.fillPoly(m, [np.array([((px - x) * 4, (py - y) * 4) for px, py in FEATHERS], np.int32)], 255, cv2.LINE_AA)
    return img, x, y, cv2.resize(m, (img.width, img.height), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0


def hat_feathers():
    img, x, y, m = hat_masks()
    a = np.array(img).astype(np.float32)
    rows = np.arange(a.shape[0])[:, None] + y
    grow = cv2.dilate((m > 0.5).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7))).astype(np.float32)
    root = ((rows > 600) & (rows < 830)).astype(np.float32) * cv2.dilate(grow, np.ones((25, 1), np.uint8))     # pangkal menyelip di bawah badan topi
    a[..., 3] *= np.maximum(grow, root)
    return crop_visible(a, x, y)


def hat_base():
    img, x, y, m = hat_masks()
    a = np.array(img).astype(np.float32)
    rows = np.arange(a.shape[0])[:, None] + y
    wide = np.clip(cv2.dilate(m, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7))) * 1.5, 0, 1)
    a[..., 3] *= 1.0 - wide * np.clip((782 - rows) / 6.0, 0, 1)      # di bawah baris ini bulu tetap bagian badan topi (pangkal)
    a = keep_components(a, min_frac=0.02)
    return crop_visible(a, x, y)


def strand_blend(name, under):
    """Helai rambut yang menumpang di atas potongan rambut lain: tepi kiri/kanannya dipotong lurus tanpa garis, jadi terlihat sebagai garis
    tegak di sambungan. Di daerah yang di bawahnya memang ada rambut, tepi itu dilebur lembut; bagian yang menggantung bebas tetap tegas."""
    img, x, y = L(name); a = np.array(img).astype(np.float32); h, w = a.shape[:2]
    cov = np.zeros((h, w), np.float32)
    for n in under:
        cov = np.maximum(cov, on_grid(np.array(load(n))[..., 3].astype(np.float32), lay[n]["x"], lay[n]["y"], w, h, x, y) / 255.0)
    cov = cv2.erode((cov > 0.9).astype(np.uint8), np.ones((15, 15), np.uint8)).astype(np.float32)       # hanya bila rambut di bawahnya penuh
    cov = cv2.GaussianBlur(cov, (0, 0), 8.0)
    solid = np.pad((a[..., 3] > 128).astype(np.uint8), 2)
    dist = cv2.distanceTransform(solid, cv2.DIST_L2, 5)[2:-2, 2:-2]
    feather = np.clip(dist / 12.0, 0, 1) ** 1.3
    a[..., 3] *= 1.0 - cov * (1.0 - feather)
    return crop_visible(a, x, y)


def cleaned(name):
    img, x, y = L(name)
    return crop_visible(keep_components(np.array(img).astype(np.float32), min_frac=0.03), x, y)


def iris_cap_weight(a):
    """1 pada kubah atas iris (saat diam tertutup kelopak), memudar ke 0 di sekitar 30-38% tinggi iris."""
    r = np.where((a[..., 3] > 128).any(axis=1))[0]
    rows = np.arange(a.shape[0], dtype=np.float32)[:, None]
    return np.clip((r.min() + 0.38 * (r.max() - r.min()) - rows) / (0.10 * (r.max() - r.min())), 0, 1)


IRIS_BASE, IRIS_TOP = 0.66, 0.45


def iris_synced(side):
    """Iris dengan gradasi yang MENYATU dengan pupil (prinsip sama seperti Used1/Used2). Di gambar asli bayangan kelopak dilukis pada iris
    (pita gelap di atas, berlekuk mengitari pupil): saat mata melirik / iris mengecil, tepi bayangan itu ikut bergerak dan iris tampak terpotong.
    Warna iris disusun ulang KONSENTRIS terhadap pusat pupil dari dua profil radial gambar aslinya - sisi (cokelat + cincin tepi gelap) dan
    bawah (kuning terang) - yang dibaur halus dari atas ke bawah, lalu digelapkan lembut ke atas. Tak ada tepi bayangan yang keras."""
    img, x, y = L(f"Iris_{side}"); a = np.array(img).astype(np.float32); h, w = a.shape[:2]
    pim, px, py = L(f"Pupil_{side}")
    pcx, pcy = px + pim.width / 2.0 - x, py + pim.height / 2.0 - y
    cx, cy, R = w / 2.0, h / 2.0, min(w, h) / 2.0
    NP = 72
    def profile(angles, rmax):
        prof = np.zeros((NP, 3), np.float32); th = np.deg2rad(np.asarray(angles, np.float32))
        for i in range(NP):
            r = rmax * i / (NP - 1.0); xf = pcx + r * np.sin(th); yf = pcy + r * np.cos(th)
            inb = (xf >= 0) & (xf < w) & (yf >= 0) & (yf < h)
            xs = np.clip(np.round(xf).astype(int), 0, w - 1); ys = np.clip(np.round(yf).astype(int), 0, h - 1)
            ok = inb & (a[ys, xs, 3] > 200)
            prof[i] = np.median(a[ys, xs, :3][ok], axis=0) if ok.any() else prof[i - 1]
        return cv2.GaussianBlur(prof.reshape(-1, 1, 3), (1, 0), 1.6, sigmaY=1.6).reshape(-1, 3)
    side_p = profile(np.concatenate([np.linspace(72, 104, 17), np.linspace(-104, -72, 17)]), max(pcx, w - pcx))
    low_p = profile(np.linspace(-22, 22, 23), h - pcy)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); dx, dy = xx + 0.5 - pcx, yy + 0.5 - pcy
    d = np.sqrt(dx * dx + dy * dy) + 1e-6; ux, uy = dx / d, dy / d
    ox, oy = pcx - cx, pcy - cy; bq = ox * ux + oy * uy
    edge = -bq + np.sqrt(np.maximum(bq * bq - (ox * ox + oy * oy - R * R), 0))
    t01 = np.clip(d / np.maximum(edge, 1e-3), 0, 1); t = t01 * (NP - 1)
    i0 = np.floor(t).astype(int); i1 = np.minimum(i0 + 1, NP - 1); f = (t - i0)[..., None]
    cs = side_p[i0] * (1 - f) + side_p[i1] * f; cl = low_p[i0] * (1 - f) + low_p[i1] * f
    v = (yy + 0.5 - pcy) / R                                         # -1 atas .. +1 bawah
    g = np.clip((v + 0.10) / 0.85, 0, 1) ** 1.15 * (1.0 - np.clip((t01 - 0.80) / 0.14, 0, 1))      # cincin tepi selalu dari profil sisi
    rgb = cs * (1 - g[..., None]) + cl * g[..., None]
    rgb *= (1.0 - 0.28 * np.clip(-v, 0, 1) ** 0.8)[..., None]
    out = np.dstack([rgb, a[..., 3]])
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA"), x, y


def iris(side):
    return paste_at([iris_synced(side), L(f"Pupil_{side}"), L(f"Eye_Highlight_{side}")])


def iris_old(side):
    """Iris + pupil + kilap. Kubah atas (baru terlihat saat melirik ke bawah) diberi warna yang sama untuk kedua mata dan cincin
    tepi gelap seperti sisi iris, supaya tidak tampak sebagai tudung polos yang berbeda kiri-kanan."""
    img, x, y = paste_at([L(f"Iris_{side}"), L(f"Pupil_{side}"), L(f"Eye_Highlight_{side}")])
    a = np.array(img).astype(np.float32); w = iris_cap_weight(a)
    ref = np.array(L("Iris_L")[0]).astype(np.float32)               # acuan warna kubah: mata layar kiri (cokelat kemerahan)
    rw = iris_cap_weight(ref) * (ref[..., 3] > 250); aw = w * (a[..., 3] > 250) * (lum(a) < 150)
    shift = (ref[..., :3] * rw[..., None]).sum((0, 1)) / rw.sum() - (a[..., :3] * aw[..., None]).sum((0, 1)) / aw.sum()
    a[..., :3] = np.clip(a[..., :3] + shift * (w * (lum(a) < 150))[..., None], 0, 255)
    inner = np.pad((a[..., 3] > 128).astype(np.uint8), 2)
    dist = cv2.distanceTransform(inner, cv2.DIST_L2, 5)[2:-2, 2:-2]
    ring = np.clip((11.0 - dist) / 7.0, 0, 1) * w * 0.8
    a[..., :3] = a[..., :3] * (1 - ring[..., None]) + np.array((44.0, 22.0, 18.0), np.float32) * ring[..., None]
    return crop_visible(a, x, y)


# ----------------------------------------------------------------------------------------------- susunan (bawah -> atas)
def eyes(side, tag):
    return [
        (f"eyewhite-{tag}", lambda: eye_white(side), f"eyeWhite{tag.upper()}"),
        (f"irides-{tag}", lambda: iris(side), f"iris{tag.upper()}"),
        (f"facedetail-{tag} 4", lambda: eye_lower(side), None),
        (f"eyelash-{tag}", lambda: eye_upper(side), None),
        (f"facedetail-{tag} 5", lambda: L(f"Eyelid_Crease_{side}"), None),
    ] + [(f"facedetail-{tag} {11 + i}" if c < 1.0 else f"facedetail-{tag} 6", (lambda c=c: blink_frame(side, c)), f"blink{tag.upper()}")
         for i, c in enumerate(BLINK_AT)]


def arm(side, tag):
    names = [f"Arm_Upper_{side}", f"Arm_Lower_{side}", f"Hand_{side}"]
    return [(f"handwear-{tag} {i + 1}", (lambda n=n: cleaned(n)), f"arm{tag.upper()}") for i, n in enumerate(names)]


def S(name, src, role=None):
    return (name, (lambda: L(src)), role)


STACK = (
    [("facedetail 2", hair_under_neck, None),
     S("neckwear 1", "Collar_Back"),
     ("neckwear 2", collar_inside, None),
     ("topwear 4", collar_tip, None),
     ("topwear 3", neck_body, "neckBend"),
     ("topwear 1", clothes_front, "clothes"),
     S("facedetail-l 2", "Ear_R"), S("facedetail-r 2", "Ear_L"),
     ("face", face_head, "face")]
    + eyes("R", "l") + eyes("L", "r")
    + [("facedetail 10", lower_lip, "mouthLower"),      # di BAWAH rongga: tepi lembutnya tak pernah menimpa bukaan (dulu tampak memudar)
       ("facedetail 11", mouth_open, "mouthCavity"),
       ("facedetail 14", mouth_teeth, "mouthTeeth"),
       ("facedetail 16", upper_lip, "mouthRef"),
       S("eyebrow-l", "Eyebrow_R"), S("eyebrow-r", "Eyebrow_L")]
    + arm("R", "l") + arm("L", "r")
    + [S("facedetail-l 3", "Hair_Side_R"), S("facedetail-r 3", "Hair_Side_L"),
       S("facedetail 20", "Hair_Front", "hair"),
       S("facedetail 21", "Hair_Top"),
       S("facedetail-r 7", "Hair_Strand_L", "hair"),
       ("facedetail-l 7", (lambda: strand_blend("Hair_Strand_R", ["Hair_Side_R", "Hair_Front", "Hair_Top"])), "hair"),
       ("facedetail 30", hat_feathers, "hairUp"),
       ("facedetail 31", hat_base, None)]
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
    json.dump(dict(roles=roles, canvas=dict(w=W, h=H, scale=SCALE), crop=[CX, CY, CW, CH],
                   joints={"armR": JOINTS["L"]}, blinkAt=BLINK_AT),
              open(ROLES, "w", encoding="utf8"), indent=1)
    print("saved", OUT, f"{os.path.getsize(OUT)/1e6:.1f} MB", f"canvas {W}x{H}")


if __name__ == "__main__":
    main()

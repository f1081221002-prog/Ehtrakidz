"""
Merakit PSD khusus Cubism/PSD2Live untuk karakter "Used#7" (Assets/Design/Live2D/Used#7/Used#7.psd): rambut panjang, visor (mata
tertutup -> tanpa kedip), mulut 3/4. Standar sama dengan Used#4:
 - Layer dibaca langsung dari PSD user (TIDAK diubah) dan di-cache sebagai PNG di Tools/Live2DCubism/work/used7.
 - nama layer = tag PSD2Live. Di PSD ini akhiran _L = layar KIRI = karakter kanan ("-r"). Bagian kepala = `facedetail`.
 - Mulut: diam = gambar acuan tertutup artist (Mouth_Closed_Artist); susunan bibir bawah -> rongga -> gigi rata -> bibir atas
   (tahap antara tetap tegas, tidak tampak memudar); warna rongga & lidah diambil dari gambar terbuka artist.
 - Leher satu lapis (neck_blend.py), garis rahang hanya milik wajah.
 - Rambut panjang: bagian atas ikut kepala, bawah ikut badan, ujung berayun (peran `braid`).
 - Kanvas 2702x5400 px (rasio = 633x1265, skala sama dengan Used#4), diskala L2D_SCALE.
Hasil: out/Used7_Cubism.psd dan out/Used7_roles.json.
"""
import json, os
import cv2
import numpy as np
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

import neck_blend

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Design", "Live2D", "Used#7", "Used#7.psd")
WORK = os.path.join(ROOT, "Tools", "Live2DCubism", "work", "used7")
OUT = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "Used7_Cubism.psd")
ROLES = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "Used7_roles.json")

CX, CY, CW, CH = 49, -60, 2702, 5400               # kotak di koordinat PSD asli (2796x5340); badan di tengah (x=1400)
SCALE = float(os.environ.get("L2D_SCALE", "0.55"))
W, H = round(CW * SCALE), round(CH * SCALE)

# mulut (px PSD): garis tertutup diambil dari gambar artist; kedalaman bukaan mengikuti bentuk gambar terbuka artist (3/4: kiri lebih dalam)
MOUTH_X = (1139.0, 1231.0)
# kedalaman bukaan SIMETRIS terhadap tengah mulut (1185). Profil artist condong ke kiri (titik terdalam di 1175, sisi kanan landai):
# saat tertawa (bukaan diregang) mulut jadi segitiga miring
MOUTH_DEPTH = ((1139, 0.5), (1147, 8.5), (1156, 15.5), (1166, 20.5), (1176, 23.3), (1185, 24), (1194, 23.3), (1204, 20.5), (1214, 15.5), (1223, 8.5), (1231, 0.5))
MOUTH_EDGE = (74.0, 30.0, 30.0); MOUTH_EDGE_W = 2.2
TEETH_X = (1148.0, 1214.0)
LIP_SAMPLE = 6
# leher & rambut
NECK_BOX = (1040, 620, 1660, 1400)
JAW_X = (1096, 1520)
BRAID_ROWS = [820, 1300, 2960]                     # penuh ikut kepala, penuh ikut badan, ujung rambut
COLLAR_TIP = ((1427, 956), (1433, 938), (1443, 913), (1451, 913), (1469, 930), (1469, 936), (1452, 944))   # ujung runcing kerah kanan
HAIR_FIX = (1010, 880, 1300, 1180)              # jendela goresan/celah pada Hair_Back
SHOULDER_CUT = (900, 880, 1175, 1190)           # potongan bahu kiri bertepi lurus di bawah helai samping
GLOW_SAT = 70.0; GLOW_CORE = (170.0, 238.0, 255.0); GLOW_HALO = (40.0, 190.0, 255.0)   # ambang & warna cahaya visor
VISOR_PAD = 40                                                                      # bantalan kerja pendar (dipotong lagi)
GLOW_EDGE = 0.35                                                                    # kekuatan cahaya di pantulan tepi kiri
DIM_TINT = (4.0, 20.0, 34.0)                                                        # warna lampu saat redup
# sendi lengan: bahu, siku, pergelangan, ujung jari (px PSD), lalu tekukan siku terbesar (derajat) - lengan lebar -> tekukan kecil
JOINTS = {"L": [935, 1390, 625, 2030, 745, 2190, 985, 2480, 6], "R": [1770, 1400, 1975, 2040, 1320, 2190, 1105, 2560, 6]}


def export_layers():
    """Ekspor tiap layer (termasuk yang hidden, mask diterapkan) ke PNG + layers.json bila PSD lebih baru dari cache."""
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
        for i in np.unique(lab[grow & (m > 0)]):
            if i: keep |= lab == i
    for i in np.where(st[:, 4] >= min_frac * st[big, 4])[0]:
        if i: keep |= lab == i
    soft = cv2.dilate(keep.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
    a = a.copy(); a[..., 3] = np.where(soft, a[..., 3], 0)
    return a


def lum(a): return 0.3 * a[..., 0] + 0.59 * a[..., 1] + 0.11 * a[..., 2]


# ----------------------------------------------------------------------------------------------- mulut
def over_face(name, thresh=9.0):
    """Layer mulut semi-transparan -> warna gabungannya di atas Face + mask area yang benar-benar mengubah wajah."""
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


_line = None
def line_y(xs):
    """Tengah garis mulut tertutup (gambar artist) di kolom PSD xs: polinom lewat bagian yang tergambar (celah tengah terlewati)."""
    global _line
    if _line is None:
        c, m, x, y = over_face("Mouth_Closed_Artist", thresh=6.0)
        dark = (lum(c) < 100) & (m > 0.5)
        px, py = [], []
        for X in range(int(MOUTH_X[0]), int(MOUTH_X[1]) + 1):
            r = np.where(dark[:, X - x])[0]; r = r[(y + r > 842) & (y + r < 870)]
            if len(r): px.append(X); py.append(y + r.mean())
        _line = np.polyfit(px, py, 3)
    return np.polyval(_line, np.clip(xs, MOUTH_X[0], MOUTH_X[1]))


def depth_at(xs):
    d = np.interp(xs, [p[0] for p in MOUTH_DEPTH], [p[1] for p in MOUTH_DEPTH], left=0.0, right=0.0)
    fine = np.arange(MOUTH_X[0] - 8, MOUTH_X[1] + 9, 1.0)
    sm = cv2.GaussianBlur(np.interp(fine, [p[0] for p in MOUTH_DEPTH], [p[1] for p in MOUTH_DEPTH], left=0.0, right=0.0).astype(np.float32).reshape(1, -1), (0, 0), 2.5).ravel()
    return np.where(d > 0, np.interp(xs, fine, sm), 0.0)


def upper_lip():
    """Bibir atas padat dari gambar tertutup artist, dipotong tepat di bawah garis; garis yang terputus di tengah disambung."""
    c, m, x, y = over_face("Mouth_Closed_Artist", thresh=6.0)
    xs = np.arange(c.shape[1]) + x; rows = np.arange(c.shape[0])[:, None] + y
    mid = line_y(xs)[None, :]
    inside = np.clip((xs - (MOUTH_X[0] - 8)) / 5.0, 0, 1) * np.clip(((MOUTH_X[1] + 8) - xs) / 5.0, 0, 1)
    m = m * np.clip(mid + 2.4 - rows, 0, 1) * inside[None, :]
    # sambungan garis: goresan tipis mengikuti kurva, hanya di celah yang tidak digambar
    dark = ((lum(c) < 100) & (m > 0.5) & (np.abs(rows - mid) < 4)).sum(axis=0).astype(np.float32)
    gap = (dark < 1.5) & (xs > MOUTH_X[0] + 6) & (xs < MOUTH_X[1] - 6)
    gapw = np.clip(cv2.GaussianBlur(cv2.dilate(gap.astype(np.float32).reshape(1, -1), np.ones((1, 7), np.uint8)), (0, 0), 2.0).ravel() * 1.3, 0, 1)
    stroke = np.clip(1.9 - np.abs(rows - mid), 0, 1) * gapw[None, :]
    ink = np.array((72.0, 24.0, 24.0), np.float32)
    c[..., :3] = c[..., :3] * (1 - stroke[..., None]) + ink * stroke[..., None]
    m = np.maximum(m, stroke)
    c[..., 3] = np.clip(cv2.GaussianBlur(m, (0, 0), 0.7) * 255.0, 0, 255)
    return crop_visible(c, x, y)


def lower_lip():
    """Bibir bawah + bayangan dagu dari gambar tertutup artist; di balik garis atas diteruskan dengan warna bibir."""
    c, m, x, y = over_face("Mouth_Closed_Artist", thresh=5.0)
    soft = cv2.GaussianBlur(cv2.dilate(m, np.ones((3, 3), np.uint8)), (0, 0), 1.8)
    xs = np.arange(c.shape[1]) + x; rows = np.arange(c.shape[0])[:, None] + y
    soft = soft * (np.clip((xs - (MOUTH_X[0] - 12)) / 8.0, 0, 1) * np.clip(((MOUTH_X[1] + 12) - xs) / 8.0, 0, 1))[None, :]   # tanpa tambalan kulit jauh di luar mulut
    mid = line_y(xs)
    span = np.clip((xs - MOUTH_X[0]) / 6.0, 0, 1) * np.clip((MOUTH_X[1] - xs) / 6.0, 0, 1)
    tone = np.zeros((1, c.shape[1], 3), np.float32)
    for k in range(c.shape[1]):
        src = min(max(int(round(mid[k] - y)) + LIP_SAMPLE, 0), c.shape[0] - 1); tone[0, k] = c[src, k, :3]
    tone = cv2.GaussianBlur(tone, (0, 0), 4.0)
    hid = np.clip((mid[None, :] + 2.5 - rows) / 1.5, 0, 1)[..., None]
    c[..., :3] = c[..., :3] * (1 - hid) + tone * hid
    below = np.clip((rows - mid[None, :]) / 2.0, 0, 1)
    up = np.clip((rows - (mid[None, :] - 4.0)) / 2.0, 0, 1) * span[None, :]          # terusan 4 px ke atas (tertutup bibir atas)
    near = rows < mid[None, :] + 4.0
    soft = np.where(near, np.maximum(soft * below, up * (rows < mid[None, :] + 3.0)), soft)
    c[..., 3] = np.clip(soft * 255.0, 0, 255)
    return crop_visible(c, x, y)


def _palette():
    c, m, x, y = over_face("Mouth_Open_Artist", thresh=6.0)
    box = c[849 - y:872 - y, 1150 - x:1222 - x, :3].reshape(-1, 3)
    l = 0.3 * box[:, 0] + 0.59 * box[:, 1] + 0.11 * box[:, 2]
    dark = np.median(box[(l > 35) & (l < 75)], axis=0)
    tongue = np.median(box[(l > 105) & (l < 160) & (box[:, 0] > box[:, 1] + 30)], axis=0)
    return dark, tongue


def mouth_open():
    """Rongga: bentuk sesuai gambar terbuka artist (atas = garis tertutup), warna rongga & lidah dari artist, garis tepi bawah tegas."""
    S_ = 4
    x0, x1 = int(MOUTH_X[0]) - 4, int(MOUTH_X[1]) + 5; y0, y1 = 840, 896
    xs = x0 + (np.arange((x1 - x0) * S_) + 0.5) / S_; ys = (y0 + (np.arange((y1 - y0) * S_) + 0.5) / S_)[:, None]
    mid = line_y(xs); d = depth_at(xs); top = mid - 0.5; bottom = mid + d
    cover = np.clip((ys - top[None, :]) * S_ / 2, 0, 1) * np.clip((bottom[None, :] - ys) * S_ / 2, 0, 1) * (d > 0.4)[None, :]
    t = np.clip((ys - mid[None, :]) / np.maximum(d[None, :], 1e-3), 0, 1)
    dark, tongue = _palette()
    u = np.clip((xs - 1185.0) / 36.0, -1.6, 1.6)                                           # lidah agak ke kanan (sudut kiri gelap)
    ttop = 0.50 + 0.30 * u * u
    tw = np.clip((t - ttop[None, :]) / 0.06, 0, 1)
    shade = 1.0 - 0.14 * np.clip((t - ttop[None, :] - 0.06) / 0.5, 0, 1)
    rgb = dark[None, None, :] * (1 - tw[..., None]) + (tongue[None, None, :] * shade[..., None]) * tw[..., None]
    line = np.clip((MOUTH_EDGE_W - (bottom[None, :] - ys)) / 0.8, 0, 1)
    rgb = rgb * (1 - line[..., None]) + np.array(MOUTH_EDGE, np.float32) * line[..., None]
    a = np.dstack([rgb * cover[..., None], cover * 255.0]).astype(np.float32)
    a = cv2.resize(a, (x1 - x0, y1 - y0), interpolation=cv2.INTER_AREA)
    al = a[..., 3:4]; a[..., :3] = np.where(al > 0.5, a[..., :3] * 255.0 / np.maximum(al, 0.5), 0)
    return crop_visible(a, x0, y0)


def mouth_teeth():
    """Gigi atas RATA (lengkung landai searah kemiringan mulut). Saat diam tertutup kedua bibir; tersingkap saat membuka."""
    up, ux, uy = upper_lip(); ua = np.array(up)[..., 3]
    S_ = 4
    x0, x1 = int(TEETH_X[0]), int(TEETH_X[1]); y0, y1 = 832, 876
    xs = x0 + (np.arange((x1 - x0) * S_) + 0.5) / S_; ys = (y0 + (np.arange((y1 - y0) * S_) + 0.5) / S_)[:, None]
    cx = 0.5 * (x0 + x1); half = 0.5 * (x1 - x0); u = (xs - cx) / half
    slope = np.polyfit(xs, line_y(xs), 1)                                                  # garis lurus: tidak ikut lekuk bibir
    bottom = np.polyval(slope, xs) + 2.6 - 2.6 * u * u - 3.0 * np.clip((np.abs(u) - 0.75) / 0.25, 0, 1) ** 2
    top = np.empty_like(xs)
    for i, X in enumerate(xs):
        k = int(X - ux); r = np.where(ua[:, k] > 200)[0] if 0 <= k < ua.shape[1] else []
        lip_top = uy + r.min() if len(r) else line_y(X) - 8
        top[i] = max(lip_top + 3.0, line_y(X) - 12.0)
    cover = ((ys >= top[None, :]) & (ys <= bottom[None, :])).astype(np.float32)
    cover *= np.clip((1.0 - np.abs(u)) / 0.12, 0, 1)[None, :]
    c, m, ox, oy = over_face("Mouth_Open_Artist", thresh=6.0)
    box = c[847 - oy:857 - oy, 1160 - ox:1200 - ox, :3].reshape(-1, 3); l = 0.3 * box[:, 0] + 0.59 * box[:, 1] + 0.11 * box[:, 2]
    base = np.median(box[l > 200], axis=0)
    d = np.clip((bottom[None, :] - ys) / 9.0, 0, 1)
    shade = 1.0 - 0.18 * np.clip((d - 0.5) / 0.5, 0, 1) - 0.22 * np.clip((np.abs(u) - 0.45) / 0.55, 0, 1)[None, :]
    edge = np.clip(1.0 - (bottom[None, :] - ys) / 1.0, 0, 1)
    rgb = base[None, None, :] * shade[..., None] * (1 - 0.2 * edge[..., None])
    a = np.dstack([rgb * cover[..., None], cover * 255.0]).astype(np.float32)
    a = cv2.resize(a, (x1 - x0, y1 - y0), interpolation=cv2.INTER_AREA)
    al = a[..., 3:4]; a[..., :3] = np.where(al > 0.5, a[..., :3] * 255.0 / np.maximum(al, 0.5), 0)
    return crop_visible(a, x0, y0)


# ----------------------------------------------------------------------------------------------- leher, rambut, lengan
def jaw_curve():
    img, x, y = L("Face")
    cols, j = neck_blend.jaw_from_alpha(img, x, y, JAW_X[0], JAW_X[1])
    pad = np.pad(j, 10, mode="edge")
    j = np.array([np.median(pad[i:i + 21]) for i in range(len(j))], np.float32)
    return cols, cv2.GaussianBlur(j.reshape(1, -1), (0, 0), 2).ravel()


def neck_body():
    """Leher satu lapis tanpa salinan garis rahang, diteruskan ke balik wajah."""
    cols, jaw = jaw_curve()
    out = neck_blend.make_neck(NECK_BOX, L("Face"), [L("Neck")], cols, jaw, face_in_neck=False, extend=150)[0]
    return crop_visible(np.array(out).astype(np.float32), NECK_BOX[0], NECK_BOX[1])


def cleaned(name, frac=0.004, near=14):
    img, x, y = L(name)
    return crop_visible(keep_components(np.array(img).astype(np.float32), min_frac=frac, near=near), x, y)


def on_box(part, box):
    """(img,x,y) -> array RGBA premultiplied pada kotak PSD box."""
    img, x, y = part
    c = Image.new("RGBA", (box[2] - box[0], box[3] - box[1]), (0, 0, 0, 0)); c.paste(img, (x - box[0], y - box[1]))
    a = np.array(c).astype(np.float32); a[..., :3] *= a[..., 3:4] / 255.0
    return a


def collar_tip_mask(box, grow=0):
    m = np.zeros((box[3] - box[1], box[2] - box[0]), np.uint8)
    cv2.fillPoly(m, [np.array([(px - box[0], py - box[1]) for px, py in COLLAR_TIP], np.int32)], 255, cv2.LINE_AA)
    if grow: m = cv2.dilate(m, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * grow + 1, 2 * grow + 1)))
    return m.astype(np.float32) / 255.0


def hidden_under(names, box, erode=3):
    """1 = saat diam tertutup rapat oleh salah satu lapis 'names' (kotak PSD box)."""
    cover = np.zeros((box[3] - box[1], box[2] - box[0]), np.float32)
    for n in names: cover = np.maximum(cover, on_box(L(n), box)[..., 3])
    m = cv2.erode((cover > 240).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * erode + 1,) * 2))
    return cv2.GaussianBlur(m.astype(np.float32), (0, 0), 0.8)


def hair_back():
    """Hair_Back tanpa goresan kontur & celah tembus kecil di dekat leher kiri (hanya pada area yang saat diam tertutup helai samping /
    wajah, sehingga tampilan diam tidak berubah)."""
    img, x, y = cleaned("Hair_Back"); a = np.array(img).astype(np.float32)
    x0, y0, x1, y1 = HAIR_FIX
    part = a[y0 - y:y1 - y, x0 - x:x1 - x].copy()
    solid = part[..., 3] > 250
    rgb = np.where(solid[..., None], part[..., :3], 0).astype(np.uint8)
    hole = cv2.morphologyEx(solid.astype(np.uint8), cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (15, 15))) & (~solid).astype(np.uint8)
    rgb = cv2.inpaint(rgb, ((~solid) & (hole > 0)).astype(np.uint8), 5, cv2.INPAINT_TELEA)
    smooth = cv2.medianBlur(rgb, 11).astype(np.float32)
    w = hidden_under(["Hair_Side_L", "Face", "Clothes"], HAIR_FIX, erode=1) * (solid | (hole > 0))
    part[..., :3] = part[..., :3] * (1 - w[..., None]) + smooth * w[..., None]
    part[..., 3] = np.maximum(part[..., 3], 255.0 * w)
    a[y0 - y:y1 - y, x0 - x:x1 - x] = part
    return crop_visible(a, x, y)


def clothes_front():
    """Clothes tanpa (1) ujung runcing kerah kanan yang menimpa leher (dipindah ke balik leher: collar_tip), dan (2) potongan bahu kiri
    bertepi lurus yang saat diam tertutup helai samping (bila tersingkap, yang tampak rambut belakang, bukan bidang bersiku)."""
    img, x, y = L("Clothes"); a = np.array(img).astype(np.float32)
    box = (x, y, x + img.width, y + img.height)
    a[..., 3] *= 1.0 - collar_tip_mask(box)
    x0, y0 = SHOULDER_CUT[:2]
    a[..., 3] *= 1.0 - on_grid(hidden_under(["Hair_Side_L"], SHOULDER_CUT, erode=2), x0, y0, img.width, img.height, x, y)
    # serpihan tipis yang tersisa di tepi potongan (tertutup helai saat diam) ikut dibuang
    solid = (a[..., 3] > 40).astype(np.uint8)
    thin = solid & (1 - cv2.morphologyEx(solid, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (15, 15))))
    hair = on_grid(on_box(L("Hair_Side_L"), SHOULDER_CUT)[..., 3], x0, y0, img.width, img.height, x, y)
    drop = cv2.dilate((thin & (hair > 90)).astype(np.uint8), np.ones((3, 3), np.uint8)) & (hair > 90).astype(np.uint8)
    a[..., 3] *= 1.0 - drop
    return crop_visible(a, x, y)


def collar_tip():
    """Ujung kerah kanan di BALIK leher, diteruskan sedikit searah bibir kerah: saat leher bergeser kerah tampak melingkar ke belakang."""
    box = (1390, 880, 1490, 980)
    tip = on_box(L("Clothes"), box) * collar_tip_mask(box, grow=3)[..., None]
    out = tip
    for t in range(2, 27, 2):
        moved = cv2.warpAffine(tip, np.float32([[1, 0, -0.82 * t], [0, 1, -0.57 * t]]), (tip.shape[1], tip.shape[0]), flags=cv2.INTER_LINEAR)
        out = out + moved * (1.0 - out[..., 3:4] / 255.0)
    al = out[..., 3:4]; out[..., :3] = np.where(al > 0.5, out[..., :3] * 255.0 / np.maximum(al, 0.5), 0)
    return crop_visible(out, box[0], box[1])


def arm_screen_right():
    """Lengan layar kanan beserta dua tambalan bahu buatan user (Layer 1, Shape 1) jadi satu lapis."""
    img, x, y = paste_at([L("Arm_R"), L("Layer 1"), L("Shape 1")])
    return img, x, y


def _visor_leds():
    """Visor berbantalan + peta lampu biru (bintik tunggal diabaikan)."""
    img, x, y = L("Visor")
    pad = VISOR_PAD
    a = np.pad(np.array(img).astype(np.float32), ((pad, pad), (pad, pad), (0, 0)))
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    core = ((b - r > GLOW_SAT) & (g > 110) & (b > 150) & (al > 200)).astype(np.float32)
    n, lab, st, _ = cv2.connectedComponentsWithStats(core.astype(np.uint8), 8)
    core *= np.isin(lab, np.where(st[:, 4] >= 6)[0])
    return a, core, x - pad, y - pad


def _visor_state(a, rgb, w, x, y):
    """Salinan visor UTUH dengan lapisan cahaya (rgb, bobot w) menyatu. Harus seluas visor: mesh PSD2Live hanya mengikuti bagian pekat,
    sehingga pendar lembut yang berdiri sendiri terpotong bersiku. Tepinya dikikis 2 px agar tepi visor tidak menebal saat ditumpuk."""
    out = a[..., :3] * (1.0 - w[..., None]) + rgb * w[..., None]
    inner = cv2.erode((a[..., 3] > 200).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5))).astype(np.float32)
    alpha = np.minimum(a[..., 3], cv2.GaussianBlur(inner, (0, 0), 0.9) * 255.0)
    # kotak & posisi PERSIS sama dengan lapis Visor (tanpa potong-ulang): pembulatan skala jadi identik, tak ada geser sub-piksel
    s = np.dstack([out, alpha])[VISOR_PAD:-VISOR_PAD, VISOR_PAD:-VISOR_PAD]
    return Image.fromarray(np.clip(s, 0, 255).astype(np.uint8), "RGBA"), x + VISOR_PAD, y + VISOR_PAD


def visor_dim():
    """Lampu PADAM: piksel lampu (dan pendar bawaan gambar di layar gelap sekitarnya) digelapkan. Opasitas didenyutkan di Unity
    berselang-seling dengan visor_glow, supaya beda menyala/redup jelas terasa."""
    a, core, x, y = _visor_leds()
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    blue = b - r
    near = cv2.dilate(core, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7)))
    far = cv2.dilate(core, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (23, 23)))
    led = near * np.clip((blue - 25.0) / 35.0, 0, 1)                                          # badan lampu + tepi anti-alias
    spill = far * np.clip((blue - 12.0) / 20.0, 0, 1) * np.clip((130.0 - lum(a)) / 30.0, 0, 1)   # pendar gambar di layar gelap
    w = np.clip(cv2.GaussianBlur(np.maximum(led, spill), (0, 0), 0.7), 0, 1) * (al / 255.0)
    off_led = a[..., :3] * 0.24 + np.array(DIM_TINT, np.float32)
    dark = np.min(a[..., :3], axis=2, keepdims=True)
    off_spill = np.concatenate([dark, dark + 3.0, dark + 6.0], axis=2)
    k = np.clip(led / np.maximum(led + spill, 1e-4), 0, 1)[..., None]
    rgb = off_led * k + off_spill * (1 - k)
    return _visor_state(a, rgb, w, x, y)


def visor_glow():
    """Lampu MENYALA TERANG: inti hampir putih-biru + pendar lebar. Opasitas didenyutkan di Unity (0 = tidak tampak)."""
    a, core, x, y = _visor_leds()
    al = a[..., 3]
    soft = cv2.GaussianBlur(core, (0, 0), 0.8)
    # tepi kiri visor adalah pantulan lebar: cahayanya diperkecil agar tidak menjadi bidang terang
    cols = np.arange(core.shape[1]); xmin = np.where(core.any(axis=0))[0].min()
    strength = (GLOW_EDGE + (1.0 - GLOW_EDGE) * np.clip((cols - xmin - 34.0) / 16.0, 0, 1))[None, :]
    halo = 1.0 - np.exp(-(cv2.GaussianBlur(core, (0, 0), 12.0) * 2.8 + cv2.GaussianBlur(core, (0, 0), 4.0) * 0.8))   # jenuh halus, tanpa gumpalan
    ha = halo * strength * 0.90
    ca = np.clip(soft * 1.15, 0, 1) * strength
    white = np.clip(cv2.erode(core, np.ones((3, 3), np.uint8)), 0, 1)                    # pusat lampu paling terang
    white = cv2.GaussianBlur(white, (0, 0), 1.0)[..., None]
    core_rgb = np.array(GLOW_CORE, np.float32) * (1 - white) + np.array((244.0, 254.0, 255.0), np.float32) * white
    oa = ca + ha * (1.0 - ca)
    rgb = (core_rgb * ca[..., None] + np.array(GLOW_HALO, np.float32) * (ha * (1.0 - ca))[..., None]) / np.maximum(oa, 1e-4)[..., None]
    return _visor_state(a, rgb, oa, x, y)


# ----------------------------------------------------------------------------------------------- susunan (bawah -> atas)
def S(name, src, role=None):
    return (name, (lambda: L(src)), role)


STACK = [
    ("topwear 9", hair_back, "braid"),
    ("topwear 4", collar_tip, None),
    ("topwear 3", neck_body, "neckBend"),
    ("topwear 1", clothes_front, "clothes"),
    S("face", "Face", "face"),
    ("facedetail 10", lower_lip, "mouthLower"),      # di BAWAH rongga: tepi lembutnya tak pernah menimpa bukaan
    ("facedetail 11", mouth_open, "mouthCavity"),
    ("facedetail 14", mouth_teeth, "mouthTeeth"),
    ("facedetail 16", upper_lip, "mouthRef"),
    S("facedetail 18", "Visor_Base"),
    S("facedetail 21", "Hair_Front", "hair"),
    S("facedetail 22", "Hair_Top", "braidAnchor"),      # pangkal rambut panjang mengikuti lapis ini persis
    S("handwear-r 1", "Arm_L", "armR"), S("handwear-r 2", "Hand_L", "armR"), S("handwear-r 3", "Cuff_L", "armR"),
    ("topwear 5", lambda: cleaned("Hair_Side_L"), "braid"),     # satu lapis utuh (dibagi dua = garis patah saat kepala miring)
    ("topwear 6", lambda: cleaned("Hair_Side_R"), "braid"),
    S("facedetail 30", "Visor", "glowBase"),                 # lapis cahaya menempel pada mesh ini
    ("facedetail 31", visor_dim, "glowDim"),
    ("facedetail 32", visor_glow, "glow"),
    ("handwear-l 1", arm_screen_right, "armL"), S("handwear-l 2", "Hand_R", "armL"), S("handwear-l 3", "Cuff_R", "armL"),
]


def scaled(img):
    if SCALE == 1.0: return img
    w = max(1, round(img.width * SCALE)); h = max(1, round(img.height * SCALE))
    return img.convert("RGBa").resize((w, h), Image.LANCZOS).convert("RGBA")       # RGBa = premultiplied, tanpa halo di tepi


def main():
    psd = PSDImage.new("RGBA", (W, H))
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
                   joints={"armR": JOINTS["L"], "armL": JOINTS["R"]}, braidRows=BRAID_ROWS),
              open(ROLES, "w", encoding="utf8"), indent=1)
    print("saved", OUT, f"{os.path.getsize(OUT)/1e6:.1f} MB", f"canvas {W}x{H}")


if __name__ == "__main__":
    main()

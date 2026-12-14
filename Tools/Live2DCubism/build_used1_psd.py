"""
Merakit PSD khusus Cubism/PSD2Live untuk karakter "Used#1" (Assets/Design/Live2D/Used#1/Used#1.psd) - konsep sama dengan Used#3.
 - Layer dibaca langsung dari PSD user (TIDAK diubah) dan di-cache sebagai PNG di Tools/Live2DCubism/work/used1. Layer bernama sama digabung.
 - nama layer = tag PSD2Live; data "_L" (layar kiri) = karakter KANAN ("-r"), "_R" = karakter KIRI ("-l"). Bagian kepala = `facedetail` (satu deformer).
 - Mata: putih (komponen terbesar saja) -> iris+pupil+kilau -> cincin tinta (bayangan di-clip ke putih + kelopak bawah + atas) -> lipatan -> mata tertutup (dibersihkan).
 - Mulut: rongga/lidah/gigi di-clip ke siluet rongga, ditarik & dipotong di bawah garis bibir atas (hanya satu garis), bibir bawah ikut turun.
 - Layer referensi (Mouth_Closed_Ref, Mouth_Lower_Lip) tidak dipakai.
 - Kanvas 3244x5400 px (rasio = 760x1265, termasuk ruang gerak bulu; badan di tengah), diskala L2D_SCALE.
Hasil: out/Used1_Cubism.psd dan out/Used1_roles.json.
"""
import json, os
import cv2
import numpy as np
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

import neck_blend

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Design", "Live2D", "Used#1", "Used#1.psd")
WORK = os.path.join(ROOT, "Tools", "Live2DCubism", "work", "used1")
OUT = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "Used1_Cubism.psd")
ROLES = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "Used1_roles.json")

CX, CY, CW, CH = -232, -60, 3244, 5400             # kotak di koordinat PSD asli (2796x5340); ruang lebih di kanan & atas agar bulu/hiasan
                                                   # tidak terpotong saat kepala miring; badan tetap di tengah (pusat x=1390). Rasio = 760:1265
SCALE = float(os.environ.get("L2D_SCALE", "0.55"))
W, H = round(CW * SCALE), round(CH * SCALE)
CHIN_ROW = 1290                                    # baris dagu (px PSD asli): di atasnya Neck tersembunyi di balik wajah


def export_layers():
    """Ekspor tiap layer piksel ke PNG + layers.json (hanya bila PSD lebih baru dari cache). Layer bernama sama digabung."""
    meta_path = os.path.join(WORK, "layers.json")
    if os.path.isfile(meta_path) and os.path.getmtime(meta_path) > os.path.getmtime(SRC):
        return json.load(open(meta_path))
    os.makedirs(WORK, exist_ok=True)
    for f in os.listdir(WORK):
        if f.endswith(".png"): os.remove(os.path.join(WORK, f))
    psd = PSDImage.open(SRC); found = {}
    def walk(g):
        for l in g:
            if l.is_group(): walk(l); continue
            im = l.topil()
            if im is None: continue
            b = l.bbox
            found.setdefault(l.name.replace("=PNG", "").strip(), []).append((im.convert("RGBA"), b[0], b[1]))   # urut bawah -> atas
    walk(psd)
    meta = {}
    for name, parts in found.items():
        img, x, y = paste_at(parts)
        img.save(os.path.join(WORK, name + ".png"))
        meta[name] = dict(x=x, y=y, w=img.width, h=img.height, parts=len(parts))
    json.dump(meta, open(meta_path, "w"), indent=1)
    return meta


def paste_at(parts):
    """parts: [(img, x, y)] urut bawah->atas -> (kanvas gabungan, x0, y0)"""
    x0 = min(p[1] for p in parts); y0 = min(p[2] for p in parts)
    x1 = max(p[1] + p[0].width for p in parts); y1 = max(p[2] + p[0].height for p in parts)
    can = Image.new("RGBA", (x1 - x0, y1 - y0), (0, 0, 0, 0))
    for im, x, y in parts: can.alpha_composite(im, (x - x0, y - y0))
    return can, x0, y0


META = export_layers()
lay = {n: dict(path=os.path.join(WORK, n + ".png"), x=m["x"], y=m["y"]) for n, m in META.items()}
FIXED = {}                                         # layer yang diperbaiki di memori (PSD user tidak diubah)
def load(n): return FIXED[n].copy() if n in FIXED else Image.open(lay[n]["path"]).convert("RGBA")
def L(n): return load(n), lay[n]["x"], lay[n]["y"]


def alpha_on(name, canvas_like, x, y):
    """Alpha layer 'name' dipetakan ke kisi gambar lain yang berada di (x, y)."""
    src = np.array(load(name))[..., 3].astype(np.float32); sx, sy = lay[name]["x"], lay[name]["y"]
    h, w = canvas_like.height, canvas_like.width
    out = np.zeros((h, w), np.float32)
    x0, y0 = max(x, sx), max(y, sy); x1, y1 = min(x + w, sx + src.shape[1]), min(y + h, sy + src.shape[0])
    if x1 > x0 and y1 > y0: out[y0 - y:y1 - y, x0 - x:x1 - x] = src[y0 - sy:y1 - sy, x0 - sx:x1 - sx]
    return out / 255.0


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
    soft = cv2.dilate(keep.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0    # pertahankan tepi lembut
    a = a.copy(); a[..., 3] = np.where(soft, a[..., 3], 0)
    return a


# ----------------------------------------------------------------------------------------------- mata
def eye_white(side):
    """Putih mata tanpa lingkar kontur kedua yang terpisah di atasnya (menyembul saat kelopak bergerak)."""
    img, x, y = L(f"Eye_White_{side}")
    return crop_visible(keep_components(np.array(img).astype(np.float32)).astype(np.float32), x, y)


def eye_lash(side):
    """Cincin tinta: bayangan (di-clip ke putih mata, sesuai clipping PSD) + kelopak bawah + kelopak atas, satu lapis."""
    white, wx, wy = eye_white(side)
    sh, sx, sy = L(f"Eye_Shadow_{side}")
    clip = np.zeros((sh.height, sh.width), np.float32)
    wa = np.array(white)[..., 3].astype(np.float32) / 255.0
    x0, y0 = max(sx, wx), max(sy, wy); x1, y1 = min(sx + sh.width, wx + white.width), min(sy + sh.height, wy + white.height)
    clip[y0 - sy:y1 - sy, x0 - sx:x1 - sx] = wa[y0 - wy:y1 - wy, x0 - wx:x1 - wx]
    s = np.array(sh).astype(np.float32); s[..., 3] *= clip
    return paste_at([(Image.fromarray(s.astype(np.uint8), "RGBA"), sx, sy), L(f"Eyelid_Lower_{side}"), L(f"Eyelid_Upper_{side}")])


def eye_closed(side):
    """Mata tertutup: garis bulu mata utama saja (guratan lipatan terpisah & pinggiran pucat dibuang agar tak dobel dengan lipatan statis)."""
    img, x, y = L(f"Eye_Closed_{side}")
    a = np.array(img).astype(np.float32)
    lum = 0.3 * a[..., 0] + 0.59 * a[..., 1] + 0.11 * a[..., 2]
    a[..., 3] *= np.clip((150.0 - lum) / 50.0, 0, 1)                      # pinggiran terang -> transparan
    a = keep_components(a, min_frac=0.5, near=4)
    return crop_visible(a, x, y)


# ----------------------------------------------------------------------------------------------- mulut
def bridge_upper_line():
    """Garis bibir atas di PSD terputus di tengah (+-23 px), sehingga mulut tertutup tampak patah. Sambung dengan garis tipis sewarna ujungnya."""
    im = load("Mouth_Line_Upper"); a = np.array(im).astype(np.float32)
    lum = 0.3 * a[..., 0] + 0.59 * a[..., 1] + 0.11 * a[..., 2]
    dark = (a[..., 3] > 150) & (lum < 100)
    has = dark.any(axis=0); w = im.width
    mid = w // 2
    if has[mid]: return im                                      # tidak ada celah
    xl = mid - int(np.argmax(has[:mid][::-1])) - 1; xr = mid + int(np.argmax(has[mid:]))
    x0, x1 = xl - 12, xr + 12                                    # tumpang tindih ke ujung garis yang ada
    yc = lambda x: float(np.where(dark[:, x])[0].mean())
    y0, y1 = yc(x0), yc(x1); ym = max(yc(xl), yc(xr)) + 0.6
    col = a[..., :3][dark[:, :] & (np.abs(np.arange(w) - mid)[None, :] < (xr - xl))].mean(axis=0)
    S = 4; big = np.zeros((im.height * S, w * S), np.uint8)
    xs = np.linspace(x0, x1, 80)
    ys = np.interp(xs, [x0, xl, mid, xr, x1], [y0, yc(xl), ym, yc(xr), y1])
    pts = np.stack([xs * S, (ys + 0.2) * S], axis=1).astype(np.int32)
    cv2.polylines(big, [pts], False, 255, int(2.6 * S), cv2.LINE_AA)
    m = cv2.resize(big, (w, im.height), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
    out = a.copy()
    out[..., :3] = a[..., :3] * (1 - m[..., None]) + col * m[..., None]
    out[..., 3] = np.maximum(a[..., 3], m * 255.0)
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA")


def clip_to_inner(name):
    """'Mask' dipanggang: gigi/lidah hanya terlihat di dalam siluet Mouth_Inner (sama dengan clipping di PSD)."""
    img, x, y = L(name)
    sil = cv2.GaussianBlur(alpha_on("Mouth_Inner", img, x, y), (0, 0), 0.6)
    a = np.array(img).astype(np.float32); a[..., 3] *= sil
    return crop_visible(a, x, y)


def dark_center(line="Mouth_Line_Upper"):
    """Baris tengah goresan GELAP garis bibir per kolom (arsiran pucat di atas/bawahnya diabaikan), koordinat PSD."""
    a = np.array(load(line)).astype(np.float32); ly = lay[line]["y"]
    lum = 0.3 * a[..., 0] + 0.59 * a[..., 1] + 0.11 * a[..., 2]
    w = np.where((a[..., 3] > 150) & (lum < 100), a[..., 3], 0.0)
    tot = w.sum(axis=0); good = tot > 200; idx = np.arange(a.shape[1])
    c = (w * np.arange(a.shape[0])[:, None]).sum(axis=0) / np.maximum(tot, 1.0)
    c = np.interp(idx, idx[good], c[good]) + ly
    return cv2.GaussianBlur(c.astype(np.float32).reshape(1, -1), (0, 0), 1.5).ravel()


def snap_top_to_line(img, x, y, line="Mouth_Line_Upper", under=0.0):
    """Tarik tepi atas layer rongga per kolom agar berada tepat di bawah garis bibir atas."""
    a = np.array(img).astype(np.float32); h, w = a.shape[:2]
    Lm = np.array(load(line))[..., 3].astype(np.float32); lx, ly = lay[line]["x"], lay[line]["y"]
    pm = a.copy(); pm[..., :3] *= pm[..., 3:4] / 255.0
    mid = dark_center(line)
    pad = 8; out = np.zeros((h + pad, w, 4), np.float32)
    for c in range(w):
        k = x + c - lx
        nz = np.where(a[:, c, 3] > 60)[0]
        if not len(nz): continue
        yt = y + nz[0]; yb = y + nz[-1]
        if 0 <= k < Lm.shape[1] and Lm[:, k].sum() > 200:
            yl = float(mid[k]) + under
        else:
            yl = float(yt)
        rows = np.arange(h + pad) + (y - pad)
        m = (rows >= yl - 1) & (rows <= yb + 1)
        t = np.clip((rows - yl) / max(1e-3, yb - yl), 0, 1)
        src = (yt - y) + t * (yb - yt)
        for ch in range(4):
            out[:, c, ch] = np.where(m, np.interp(src, np.arange(h), pm[:, c, ch]), 0)
    al = out[..., 3:4]; out[..., :3] = np.where(al > 1, out[..., :3] * 255.0 / np.maximum(al, 1), 0)
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA"), x, y - pad


def cut_above_line(img, x, y, line="Mouth_Line_Upper"):
    """Bagian mulut terbuka di atas TENGAH goresan garis bibir atas disembunyikan: hanya satu garis, dan tepi rongga tersembunyi di
    balik goresan (tumpang tindih) sehingga tak ada celah kulit di antara keduanya saat bibir bergerak."""
    a = np.array(img).astype(np.float32); h, w = a.shape[:2]
    lx = lay[line]["x"]; mid = dark_center(line)
    rows_abs = np.arange(h) + y
    for c in range(w):
        k = int(np.clip(x + c - lx, 0, len(mid) - 1))
        a[:, c, 3] *= np.clip(rows_abs - mid[k] + 0.5, 0, 1)
    return crop_visible(a, x, y)


# ----------------------------------------------------------------------------------------------- leher & lengan
# garis rahang (perkiraan, px PSD asli); tepi bawah goresan sebenarnya dicari otomatis
# hanya selebar leher (di luar rentang ini semua tetap milik wajah)
JAW = [(1174, 1140), (1198, 1174), (1260, 1244), (1320, 1295), (1380, 1308), (1440, 1291), (1510, 1226), (1580, 1147), (1602, 1100), (1632, 1055)]


def jaw_curve():
    img, x, y = L("Face")
    return neck_blend.jaw_from_polyline(img, x, y, JAW)


def neck_body():
    """Leher satu lapis: perpanjangan leher pada Face + layer Neck, tanpa garis rahang, diteruskan ke balik wajah."""
    cols, jaw = jaw_curve()
    return crop_visible(np.array(neck_blend.make_neck((1100, 960, 1690, 1660), L("Face"), [L("Neck")], cols, jaw, face_in_neck=True)[0]).astype(np.float32), 1100, 960)


def ear_rim():
    """Sisa tepi layer Neck di ATAS garis rahang yang terlihat di sekitar telinga (menutup celah tipis): ikut kepala, di balik Face."""
    img, x, y = L("Neck")
    a = np.array(img).astype(np.float32)
    cols, jaw = jaw_curve()
    below, _ = neck_blend.below_mask((x, y, x + img.width, y + img.height), cols, jaw)
    inner = cv2.erode((alpha_on("Face", img, x, y) > 0.98).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (37, 37))) > 0
    rows = np.arange(img.height)[:, None] + y
    a[..., 3] *= (1.0 - below) * (~inner) * np.clip((1180 - rows) / 20.0, 0, 1)
    return crop_visible(a, x, y)


def face_head():
    cols, jaw = jaw_curve()
    img, x, y = neck_blend.cut_face(*L("Face"), cols, jaw)
    return lid_specks_removed(img, x, y), x, y


def lid_specks_removed(img, x, y):
    """Bintik/goresan tinta kecil pada kulit kelopak di Face (tertutup bola mata saat terbuka, tetapi tampak saat mata terpejam:
    tertawa/kedip). Hanya bercak GELAP kecil di sekitar mata yang ditambal dari kulit sekitarnya; bayangan lembut kelopak tetap."""
    a = np.array(img.convert("RGBA")); rgb = a[..., :3].copy(); h, w = a.shape[:2]
    lum = (0.3 * rgb[..., 0] + 0.59 * rgb[..., 1] + 0.11 * rgb[..., 2]).astype(np.float32)
    base = cv2.medianBlur(np.clip(lum, 0, 255).astype(np.uint8), 31).astype(np.float32)
    region = np.zeros((h, w), np.uint8)
    for side in ("L", "R"):
        m = lay[f"Eye_Closed_{side}"]; im = load(f"Eye_Closed_{side}")
        x0, y0 = max(0, m["x"] - x - 12), max(0, m["y"] - y - 14); region[y0:min(h, m["y"] - y + im.height + 14), x0:min(w, m["x"] - x + im.width + 12)] = 1
    dark = ((base - lum > 16) & (region > 0) & (a[..., 3] > 200)).astype(np.uint8)
    n, lab, st, _ = cv2.connectedComponentsWithStats(dark, 8)
    spot = np.zeros((h, w), np.uint8)
    for i in range(1, n):
        if st[i, 4] <= 260 and max(st[i, 2], st[i, 3]) <= 60: spot[lab == i] = 1          # bercak kecil saja; garis panjang (lipatan/tepi wajah) dibiarkan
    spot = cv2.dilate(spot, np.ones((5, 5), np.uint8))
    a[..., :3] = cv2.inpaint(rgb, spot, 5, cv2.INPAINT_TELEA)
    return Image.fromarray(a, "RGBA")


def eye_crease(side):
    """Lipatan kelopak tanpa serpihan bulu mata. Layer aslinya juga memuat potongan tinta yang berimpit dengan cincin bulu mata (baji di sudut
    luar, coretan di sudut dalam). Saat mata terbuka potongan itu rangkap dengan bulu mata; saat terpejam ia tertinggal sendirian sebagai
    sayap ganda / coretan lepas. Piksel yang berimpit dengan tinta cincin bulu mata dibuang, serpihan kecil sisanya juga."""
    img, x, y = L(f"Eyelid_Crease_{side}"); a = np.array(img).astype(np.float32); h, w = a.shape[:2]
    lash, lx, ly = eye_lash(side); la = np.array(lash).astype(np.float32)
    ink = ((la[..., 3] > 110) & (0.3 * la[..., 0] + 0.59 * la[..., 1] + 0.11 * la[..., 2] < 90)).astype(np.uint8)
    on = np.zeros((h, w), np.uint8)
    x0, y0 = max(x, lx), max(y, ly); x1, y1 = min(x + w, lx + ink.shape[1]), min(y + h, ly + ink.shape[0])
    if x1 > x0 and y1 > y0: on[y0 - y:y1 - y, x0 - x:x1 - x] = ink[y0 - ly:y1 - ly, x0 - lx:x1 - lx]
    on = cv2.dilate(on, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7)))
    a[..., 3] *= 1.0 - cv2.GaussianBlur(on.astype(np.float32), (0, 0), 0.8)
    orig = np.array(img)[..., 3]
    a = keep_components(a, min_frac=0.4)
    if (a[..., 3] > 40).sum() < 0.3 * (orig > 40).sum():      # yang tersisa hanya serpihan (lipatan sisi ini sudah tergambar di Face):
        a = np.array(img).astype(np.float32); a[..., 3] = np.where(orig > 4, 5.0, 0.0)   # lapis dipertahankan (urutan drawable tetap) tetapi tak terlihat
    return crop_visible(a, x, y)


def cleaned(name):
    """Buang serpihan kecil yatim (komponen < 3% terbesar)."""
    img, x, y = L(name)
    return crop_visible(keep_components(np.array(img).astype(np.float32), min_frac=0.03), x, y)


def iris_synced(side):
    """Iris dengan gradasi yang MENYATU dengan pupil. Di gambar asli bayangan kelopak dilukis pada iris (pita gelap di atas, berlekuk mengitari
    pupil): saat mata melirik ke atas / iris mengecil, tepi bayangan itu ikut naik dan tampak seperti iris terpotong. Di sini warna iris
    disusun ulang secara konsentris terhadap pusat pupil (profil warna diambil dari bagian bawah iris yang terang), lalu digelapkan halus ke
    atas tanpa tepi keras. Bayangan kelopak yang sebenarnya tetap berasal dari Eye_Shadow (ikut kelopak, bukan ikut iris)."""
    img, x, y = L(f"Iris_{side}"); a = np.array(img).astype(np.float32); h, w = a.shape[:2]
    pim, px, py = L(f"Pupil_{side}")
    pcx, pcy = px + pim.width / 2.0 - x, py + pim.height / 2.0 - y          # pusat pupil (koordinat layer iris)
    cx, cy, R = w / 2.0, h / 2.0, min(w, h) / 2.0
    rd = h - pcy                                                             # jarak pusat pupil -> tepi bawah iris
    n = int(np.ceil(rd)) + 1; prof = np.zeros((n, 3), np.float32)
    for r in range(n):                                                       # profil: median kipas sempit ke arah bawah
        th = np.deg2rad(np.linspace(-22, 22, 23)); xs = np.clip(np.round(pcx + r * np.sin(th)).astype(int), 0, w - 1); ys = np.clip(np.round(pcy + r * np.cos(th)).astype(int), 0, h - 1)
        ok = a[ys, xs, 3] > 200
        prof[r] = np.median(a[ys, xs, :3][ok], axis=0) if ok.any() else prof[r - 1]
    prof = cv2.GaussianBlur(prof.reshape(-1, 1, 3), (1, 0), 1.2, sigmaY=1.2).reshape(-1, 3)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); dx, dy = xx + 0.5 - pcx, yy + 0.5 - pcy
    d = np.sqrt(dx * dx + dy * dy) + 1e-6; ux, uy = dx / d, dy / d
    ox, oy = pcx - cx, pcy - cy; bq = ox * ux + oy * uy
    edge = -bq + np.sqrt(np.maximum(bq * bq - (ox * ox + oy * oy - R * R), 0))   # jarak pupil -> tepi lingkaran iris pada arah ini
    t = np.clip(d / np.maximum(edge, 1e-3), 0, 1) * (n - 1)
    i0 = np.floor(t).astype(int); i1 = np.minimum(i0 + 1, n - 1); f = (t - i0)[..., None]
    rgb = prof[i0] * (1 - f) + prof[i1] * f
    up = np.clip((pcy - (yy + 0.5)) / max(pcy, 1.0), 0, 1)                   # 0 di pupil -> 1 di puncak iris
    rgb *= ((0.52 + 0.48 * np.clip(uy, 0, 1) ** 1.2) * (1.0 - 0.6 * up ** 0.8))[..., None]   # terang hanya di sabit bawah (pantulan), gelap halus ke atas
    out = np.dstack([rgb, a[..., 3]])
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA"), x, y


# ----------------------------------------------------------------------------------------------- susunan (bawah -> atas)
def eyes(side, tag):
    return [
        (f"eyewhite-{tag}", lambda: eye_white(side), f"eyeWhite{tag.upper()}"),
        (f"irides-{tag}", lambda: paste_at([iris_synced(side), L(f"Pupil_{side}"), L(f"Eye_Highlight_{side}")]), f"iris{tag.upper()}"),
        (f"eyelash-{tag}", lambda: eye_lash(side), f"lash{tag.upper()}"),
        (f"facedetail-{tag} 5", lambda: eye_crease(side), None),
        (f"facedetail-{tag} 6", lambda: eye_closed(side), f"closed{tag.upper()}"),   # tag facedetail: opasitasnya tidak dikunci PSD2Live
    ]


def arm(side, tag):
    names = [f"Arm_Upper_{side}", f"Hand_{side}", f"Arm_Lower_{side}"]
    return [(f"handwear-{tag} {i + 1}", (lambda n=n: cleaned(n)), f"arm{tag.upper()}") for i, n in enumerate(names)]


def S(name, src, role=None):
    return (name, (lambda: L(src)), role)


STACK = (
    [S("facedetail 2", "Hair_Back_Fill"),
     S("facedetail 3", "Hair_Back", "hair"),
     S("neckwear 1", "Collar_Back"),
     ("topwear 2", neck_body, "neckBend"),
     S("topwear", "Clothes", "clothes")]
    + arm("R", "l") + arm("L", "r")
    + [("facedetail 4", ear_rim, None), ("face", face_head, "face")]
    + eyes("R", "l") + eyes("L", "r")
    + [("facedetail 11", lambda: cut_above_line(*snap_top_to_line(*L("Mouth_Inner"))), "mouthCavity"),
       ("facedetail 12", lambda: cut_above_line(*clip_to_inner("Mouth_Tongue")), "mouthCavity"),
       ("facedetail 13", lambda: cut_above_line(*clip_to_inner("Mouth_Teeth")), "mouthCavity"),
       ("facedetail 14", lambda: cut_above_line(*L("Mouth_Line_Lower")), "mouthCavity"),
       S("facedetail 15", "Mouth_Lower_Lip_Closed", "mouthLower"),
       S("facedetail 16", "Mouth_Line_Upper", "mouthRef"),
       S("facedetail-l 3", "Hair_Side_R", "hair"), S("facedetail-r 3", "Hair_Side_L", "hair"),
       S("facedetail-l 4", "Ear_R"), S("facedetail-r 4", "Ear_L"),
       S("eyebrow-l", "Eyebrow_R"), S("eyebrow-r", "Eyebrow_L"),
       S("facedetail 21", "Hair_Top"),
       S("facedetail 22", "Aksesoris_Belakang"),
       S("facedetail 23", "Hair_Front_Lock", "hair"),
       S("facedetail 24", "Hair_Strand_7", "hair"),
       S("facedetail 25", "Hair_Strand_6", "hair"),
       S("facedetail 26", "Hair_Strand_5", "hair"),
       S("facedetail 27", "Hair_Strand_4", "hairUp"),
       S("facedetail 28", "Hair_Strand_2", "hair"),
       S("facedetail 29", "Hair_Strand_1", "hair"),
       S("facedetail 30", "Aksesoris_Depan", "ornament")]
)


def scaled(img):
    if SCALE == 1.0: return img
    return img.resize((max(1, round(img.width * SCALE)), max(1, round(img.height * SCALE))), Image.LANCZOS)


def main():
    FIXED["Mouth_Line_Upper"] = bridge_upper_line()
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
    json.dump(dict(roles=roles, canvas=dict(w=W, h=H, scale=SCALE), crop=[CX, CY, CW, CH]), open(ROLES, "w", encoding="utf8"), indent=1)
    print("saved", OUT, f"{os.path.getsize(OUT)/1e6:.1f} MB", f"canvas {W}x{H}")


if __name__ == "__main__":
    main()

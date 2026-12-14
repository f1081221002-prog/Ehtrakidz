"""
Merakit PSD khusus Cubism/PSD2Live untuk karakter "MCM#2" (Assets/Design/Live2D/MCM#2/MCM#2.psd): anak laki-laki berseragam SD,
tampak 3/4. Standar sama dengan MCM#1 (revisi ke-2): mata digambar dari geometri, kedip antar-lengkung, kerah utuh + kerah belakang,
leher satu lapis bergaris mulus, mulut susunan bibir bawah -> rongga -> gigi rata -> bibir atas.
 - Layer dibaca langsung dari PSD user (TIDAK diubah) dan di-cache di Tools/Live2DCubism/work/mcm2.
 - Akhiran _L = layar KIRI = karakter kanan ("-r").
 - Lapis acuan yang ikut tampak di PSD (Eye_Closed_*, Mouth_Open_Artist, Mouth_Rest_Artist) TIDAK ditampilkan: gambar tertutup dipakai
   untuk kedip, gambar mulut hanya acuan warna (kotak tambalannya meninggalkan garis di wajah bila ditampilkan).
 - Badge_Cover digabung ke baju (menutup nama & lambang, seperti tampak di gambar).
Hasil: out/MCM2_Cubism.psd dan out/MCM2_roles.json.
"""
import json, os
import cv2
import numpy as np
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Design", "Live2D", "MCM#2", "MCM#2.psd")
WORK = os.path.join(ROOT, "Tools", "Live2DCubism", "work", "mcm2")
OUT = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "MCM2_Cubism.psd")
ROLES = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "MCM2_roles.json")

CX, CY, CW, CH = 49, -60, 2702, 5400               # kotak sama dengan MCM#1: skala anak-anak sebanding
SCALE = float(os.environ.get("L2D_SCALE", "0.55"))
W, H = round(CW * SCALE), round(CH * SCALE)
LID_LUM = 110.0                                    # goresan kelopak (tinta gelap)

# ------------------------------------------------------------------------------------------- mulut (px PSD)
MOUTH_X = (1488.0, 1606.0)
MOUTH_GAP = ((1488, 0), (1500, 2.5), (1513, 6), (1530, 10), (1547, 13), (1563, 14), (1580, 12), (1592, 11), (1600, 8), (1608, 0))
MOUTH_DEPTH = ((1490, 0.5), (1503, 6), (1515, 12), (1530, 19), (1545, 24), (1558, 27), (1572, 27), (1585, 23), (1595, 16), (1601, 9), (1606, 0.5))
MOUTH_EDGE = (74.0, 28.0, 22.0); MOUTH_EDGE_W = 2.4
TEETH_X = (1526.0, 1592.0)
MOUTH_BOX = (1450, 1105, 1660, 1235)
LIP_SAMPLE = 8
WEDGE_X, WEDGE_H = 1584, 3.5                        # sudut kanan: tinta lebih tinggi dari ini di atas garis = baji rongga -> warna bibir
FACE_GLINT = (1568, 1166, 1602, 1194)               # kilap bibir tergambar pada Face (bibir bawah yang bergerak sudah membawanya)
FACE_LIP = ((1490, 1170), (1510, 1166), (1540, 1168), (1570, 1166), (1598, 1160), (1610, 1164), (1608, 1178), (1596, 1190), (1578, 1196), (1558, 1196), (1536, 1191), (1512, 1181))   # rona bibir bawah pada Face
SMUDGE_KEEP = 5
FACE_SPECK = (1680, 951, 9)
SMUDGE_ROWS = (902, 974); SMUDGE_REF = 884; SMUDGE_D = 46            # noda abu di sudut luar mata kanan-layar: baris, baris acuan, lebar

# ------------------------------------------------------------------------------------------- mata (bentuk dari gambar asli)
EYE_GEO = {
    "L": {"top": ((1343, 941), (1348, 935), (1356, 928.5), (1366, 922.5), (1376, 917.5), (1386, 914), (1396, 911), (1408, 908.5), (1420, 907.5), (1435, 908), (1448, 911), (1458, 917.5), (1466, 924), (1474, 932), (1480.5, 945)),
          "low": ((1343, 941), (1344, 948), (1349, 957), (1355, 967), (1363, 976), (1372, 982.5), (1384, 987), (1395, 989), (1407, 990.3), (1420, 991), (1435, 990.5), (1448, 989), (1460, 986), (1470, 980), (1476.5, 972), (1479.5, 962), (1480.5, 945)),
          "lid": ((1324.5, 938), (1330, 931), (1338, 923), (1346, 917), (1356, 910), (1366, 904), (1376, 899.5), (1386, 896.5), (1396, 894.8), (1408, 894), (1420, 893.6), (1434, 894.8), (1446, 898), (1456, 903), (1466, 910), (1474, 918), (1481, 924), (1488, 928.5)),
          "tail": ((1481.5, 929.5), (1484.5, 936.5), (1487.5, 946), (1482, 942.5)), "wedge": ((1336, 944), (1327, 940)), "line": (1345, 1463)},
    "R": {"top": ((1619, 949.5), (1624, 941), (1630, 933.5), (1637, 927), (1646, 920), (1655, 915), (1665, 911.5), (1675, 909.5), (1683, 910), (1691, 912.5), (1699, 918), (1705, 925), (1708.5, 934)),
          "low": ((1619, 949.5), (1620, 956), (1621.5, 967), (1625, 975.5), (1630, 983), (1637, 987), (1645, 989.5), (1655, 991), (1665, 990.5), (1674, 989), (1682, 986.5), (1689, 982), (1695, 975), (1700, 967), (1704, 955), (1707.5, 944), (1708.5, 934)),
          "lid": ((1619, 948), (1624, 937), (1630, 926.5), (1637, 917), (1646, 908.5), (1656, 901.5), (1666, 896.8), (1676, 894.8), (1684, 894.5), (1693, 896.3), (1701, 900), (1709, 907), (1715, 914), (1720, 922), (1723, 930)),
          "tail": ((1721, 934), (1712, 935.5)), "wedge": (), "line": (1634, 1708)},
}
LID_CLOSED = {   # tepi bawah bulu mata tertutup (gambar artist)
    "L": ((1325, 950), (1333, 951), (1341, 953), (1349, 957), (1357, 962), (1369, 969), (1381, 972), (1397, 976), (1413, 978), (1429, 977), (1445, 975), (1461, 970), (1473, 964.5), (1485, 963), (1489, 963)),
    "R": ((1614, 962), (1622, 963), (1630, 964.5), (1638, 968), (1654, 973), (1670, 975), (1686, 972), (1694, 967.5), (1702, 961), (1712, 952), (1723, 944))}
LID_OPEN_ENDS = {   # tepi bawah kelopak terbuka di luar bukaan mata: (sisi kiri bukaan, sisi kanan bukaan)
    "L": (((1324.5, 938), (1332, 941), (1339, 942)), ((1484, 945.5), (1488, 945))),
    "R": (((1617.5, 950),), ((1714, 935), (1723, 931)))}
SCLERA = (250, 248, 244); SCLERA_SHADE = (189, 181, 182); SCLERA_CORNER = (237, 231, 227)
SCLERA_BAND = (13.0, 4.0)                           # tebal bayangan kelopak pada putih mata, lebar peralihan
LID_TOP_INK = (7, 4, 3); LID_LOW_INK = (50, 28, 21)
CHEEK_GLINTS = ((1350, 1015, 22), (1696, 1008, 15))
CLOSED_TOP = 936                                   # baris teratas gambar mata tertutup artist yang dipakai
IRIS_DISC = {"L": (1422.0, 949.0, 40.8, 43.5), "R": (1659.5, 949.0, 30.2, 43.0)}   # (cx, cy, rx, ry)
IRIS_TOP_N = {"L": 2.1, "R": 2.15}
IRIS_DARK = (10, 9, 9)
LOWER_INK = (82, 46, 38)
LOWER_W = 4.4
# pudar ujung garis kelopak bawah (px) [awal, akhir]: di sudut LUAR tiap mata garis diteruskan sampai menyatu dengan ujung bulu mata atas
LOWER_FADE = {"L": (2.0, 8.0), "R": (12.0, 2.0)}   # mata kiri: ujung dalam dibiarkan terbuka (kalau ditutup penuh jadi seperti bingkai kacamata)
LID_THICK = 12.0                                    # tebal bulan sabit bulu mata saat hampir tertutup
BLINK_AT = [0.2, 0.42, 0.64, 0.83, 1.0]
BLINK_SHADE = 0.45

# ------------------------------------------------------------------------------------------- leher & kerah
NECK_BOX = (1150, 1080, 1560, 1560)
SKIN_WIN = (1216, 1295, 1515, 1475)                # kulit leher yang ikut tergambar pada Clothes
OUTLINE_L = ((1240.5, 1262), (1241.5, 1275), (1239.5, 1297), (1236.5, 1312), (1233, 1327), (1230.5, 1343), (1228.5, 1360), (1227.5, 1380), (1227.5, 1400), (1229, 1414))
OUTLINE_R = ((1517, 1232), (1515.5, 1258), (1514, 1285), (1511.5, 1306), (1508, 1324), (1505, 1347), (1503, 1369), (1501.5, 1385), (1500.5, 1402), (1501, 1422), (1503.5, 1438), (1506.5, 1455), (1507, 1468))
OUTLINE_INK = (80, 36, 30)
JAW_X = (1216, 1512)                                # kolom rahang di atas leher
JAW_LIMIT = 1330                                    # alpha wajah di bawah baris ini diabaikan saat mencari garis rahang
OUTLINE_W = 5.0
FAINT_LINE = (1486, 1352, 1503, 1376)              # goresan abu samar di atas kerah kanan
# kerah bagian belakang (di balik leher): terlihat saat leher bergeser, supaya tak ada lubang di antara leher dan kerah
BACK_L = ((1226, 1322), (1231, 1309), (1245, 1308), (1260, 1318), (1286, 1342), (1310, 1364), (1332, 1383), (1322, 1405), (1262, 1396), (1228, 1362))
BACK_R = ((1514, 1384), (1502, 1372), (1486, 1373), (1470, 1383), (1456, 1399), (1445, 1416), (1436, 1432), (1450, 1455), (1488, 1468), (1512, 1430))
STUB = ((1228, 1307), (1244, 1307), (1243, 1322), (1237, 1327), (1231, 1321))
BACK_TOP = 7
BACK_LINE_FROM = (2, 0)                             # titik awal garis tepi atas (kiri: ujung kerah depan sudah punya garis sendiri)
BACK_COL = (((222, 221, 226), (188, 186, 194)), ((166, 152, 158), (138, 124, 132)))
BACK_INK = (50, 34, 36)
BACK_BRIDGE = 19
BACK_TIP = ((1227, 1324), (1230, 1310), (1243, 1309), (1248, 1316), (1244, 1330), (1233, 1330))   # tampak juga saat diam (di kiri leher)

# sendi lengan: bahu, siku, pergelangan, ujung jari (px PSD), tekukan siku terbesar (derajat)
JOINTS = {"L": [900, 2185, 872, 2620, 885, 2945, 990, 3365, 26], "R": [1865, 2185, 1905, 2600, 1948, 2900, 1990, 3262, 6]}
ARM_EXT = 150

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


def fix_closed():
    img = Image.open(lay["Eye_Closed_R"]["path"]).convert("RGBA"); a = np.array(img).astype(np.float32)
    cols = np.arange(a.shape[1])[None, :] + lay["Eye_Closed_R"]["x"]
    grey = (cols > 1699) & (a[..., 0] - a[..., 2] < 22) & ((0.3 * a[..., 0] + 0.59 * a[..., 1] + 0.11 * a[..., 2]) > 80)
    a[..., 3] *= 1.0 - cv2.GaussianBlur(cv2.dilate(grey.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(np.float32), (0, 0), 1.0)
    FIXED["Eye_Closed_R"] = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")


def load(n): return FIXED[n].copy() if n in FIXED else Image.open(lay[n]["path"]).convert("RGBA")
def L(n): return load(n), lay[n]["x"], lay[n]["y"]
fix_closed()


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
# ----------------------------------------------------------------------------------------------- mata
def dark_only(a, hi, soft):
    """Sisakan tinta saja: goresan putih/krem sisa pemotongan (garis putih di sekitar mata saat bergerak) dibuang."""
    a = a.copy(); a[..., 3] *= np.clip((hi - lum(a)) / soft, 0, 1); return a


def spline(pts, n=24):
    """Kurva Catmull-Rom halus melalui titik-titik."""
    P = np.array(pts, np.float64); P = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); out = []
    for i in range(1, len(P) - 2):
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]; t = np.linspace(0, 1, n, endpoint=False)[:, None]
        out.append(0.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t ** 2 + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    out.append(P[-2][None])
    return np.vstack(out)


def eye_curve(side, key, xs):
    q = spline(EYE_GEO[side][key]); o = np.argsort(q[:, 0], kind="stable"); return np.interp(xs, q[o, 0], q[o, 1])


def eye_span(side): top = EYE_GEO[side]["top"]; return top[0][0], top[-1][0]


def fill_poly(pts, x0, y0, w, h, k=6):
    m = np.zeros((h * k, w * k), np.uint8)
    cv2.fillPoly(m, [np.round((np.asarray(pts, np.float64) - (x0, y0)) * k).astype(np.int32)], 255)
    return cv2.resize(m, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0


def eye_white(side):
    """Putih mata: satu bidang mulus berbentuk bukaan mata, bayangan kelopak mengikuti lengkung atas (tak ada tambalan yang
    terlihat 'ikut bergerak' saat iris pindah). Tepi atasnya diselipkan 3 px ke balik kelopak."""
    xa, xb = eye_span(side)
    up = spline(EYE_GEO[side]["top"]); low = spline(EYE_GEO[side]["low"])
    up[:, 1] -= 3.0 * np.clip(np.minimum(up[:, 0] - xa, xb - up[:, 0]) / 6.0, 0, 1)
    poly = np.vstack([up, low[::-1]])
    x0, y0 = int(poly[:, 0].min()) - 4, int(poly[:, 1].min()) - 4; w, h = int(poly[:, 0].max()) + 5 - x0, int(poly[:, 1].max()) + 5 - y0
    al = cv2.GaussianBlur(fill_poly(poly, x0, y0, w, h), (0, 0), 0.6)
    cols = np.arange(w) + x0; rows = np.arange(h)[:, None] + y0
    d = rows - eye_curve(side, "top", cols)[None, :]
    t = np.clip((d - SCLERA_BAND[0] + SCLERA_BAND[1] / 2.0) / SCLERA_BAND[1], 0, 1); t = (t * t * (3 - 2 * t))[..., None]
    rgb = np.array(SCLERA_SHADE, np.float32) * (1 - t) + np.array(SCLERA, np.float32) * t
    c = (np.clip(1.0 - np.minimum(cols - xa, xb - cols) / 22.0, 0, 1)[None, :] * np.ones((h, 1)))[..., None] * t
    rgb = rgb * (1 - c) + np.array(SCLERA_CORNER, np.float32) * c
    return crop_visible(np.dstack([rgb, al * 255.0]), x0, y0)


def column_curve(mask, y, pick):
    """Per kolom: baris (koordinat PSD) hasil pick(baris-baris True); kolom kosong diinterpolasi, lalu dihaluskan."""
    w = mask.shape[1]; v = np.full(w, np.nan)
    for c in range(w):
        r = np.where(mask[:, c])[0]
        if len(r): v[c] = y + pick(r)
    idx = np.arange(w); good = ~np.isnan(v)
    v = np.interp(idx, idx[good], v[good])
    return cv2.GaussianBlur(v.astype(np.float32).reshape(1, -1), (0, 0), 1.5).ravel()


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


LASH_EXT = {}     # ujung bulu mata atas yang diteruskan ke bawah sampai garis bulu mata bawah
LASH_EXT_W = (9.0, 4.0)                                          # tebal di pangkal (bulu mata atas) -> di sambungan (garis bawah)


def lash_extend(res, side):
    """Ujung bulu mata ATAS dipanjangkan mengikuti tepi bukaan mata (kurva 'low') sampai bertemu garis bulu mata bawah, meruncing,
    supaya garis atas dan bawah tidak terputus."""
    if side not in LASH_EXT: return res
    mode, xl, pre = LASH_EXT[side]; pts = spline(EYE_GEO[side]["low"])
    pts = pts[pts[:, 0] >= xl][::-1] if mode == "end" else pts[pts[:, 0] <= xl]        # urut: dari bulu mata atas -> ke garis bawah
    if len(pts) < 2: return res
    pts = np.vstack([np.array(pre, np.float64), pts])             # pangkal: masuk ke dalam badan bulu mata atas
    k = 6; pad = 8; x0 = int(pts[:, 0].min()) - pad; y0 = int(pts[:, 1].min()) - pad
    w = int(pts[:, 0].max()) + pad - x0; h = int(pts[:, 1].max()) + pad - y0; m = np.zeros((h * k, w * k), np.uint8)
    seg = np.r_[0.0, np.cumsum(np.hypot(*np.diff(pts, axis=0).T))]; t = seg / max(seg[-1], 1e-6)
    for i in range(len(pts) - 1):
        th = LASH_EXT_W[0] + (LASH_EXT_W[1] - LASH_EXT_W[0]) * t[i]
        cv2.line(m, tuple(((pts[i] - (x0, y0)) * k).astype(int)), tuple(((pts[i + 1] - (x0, y0)) * k).astype(int)), 255, max(1, int(th * k)), cv2.LINE_AA)
    cov = cv2.resize(m, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32)
    tt = np.clip((np.arange(h)[:, None] + y0 - pts[:, 1].min()) / max(np.ptp(pts[:, 1]), 1.0), 0, 1)[..., None] ** 2.5
    rgb = np.array(LID_LOW_INK, np.float32) * (1 - tt) + np.array(LOWER_INK, np.float32) * tt
    ext = Image.fromarray(np.clip(np.dstack([np.broadcast_to(rgb, (h, w, 3)), cov]), 0, 255).astype(np.uint8), "RGBA")
    img, x, y = res
    return paste_at([(ext, x0, y0), (img.convert("RGBA"), x, y)])


def lash_patch(res, side, lower=False):
    """Sudut bulu mata hasil edit manual pengguna (overrides/mcm2/Lash_Patch_<sisi>.png = piksel editan, _mask.png = daerah yang diedit,
    .json = posisi kanvas). Di daerah itu bulu mata ATAS diganti piksel editan (termasuk bagian yang dihapus pengguna) dan garis bulu mata
    BAWAH dikosongkan, sehingga gabungan keduanya sama dengan gambar yang disetujui pengguna."""
    f = os.path.join(os.path.dirname(os.path.abspath(__file__)), "overrides", "mcm2", f"Lash_Patch_{side}")
    if not os.path.exists(f + ".png"): return res
    px, py = json.load(open(f + ".json")); img, x, y = res
    ed = Image.open(f + ".png").convert("RGBA"); mk = np.array(Image.open(f + "_mask.png").convert("L")).astype(np.float32) / 255.0
    can, x0, y0 = paste_at([(img.convert("RGBA"), x, y), (Image.new("RGBA", ed.size, (0, 0, 0, 0)), px, py)])
    a = np.array(can).astype(np.float32); sl = (slice(py - y0, py - y0 + ed.height), slice(px - x0, px - x0 + ed.width)); w = mk[..., None]
    if True:   # sudut editan dipasang di KEDUA lapis: salinan di lapis bawah (diam) menutup celah saat bulu mata atas terangkat (mata melebar)
        e = np.array(ed).astype(np.float32); pa = a[sl].copy(); pa[..., :3] *= pa[..., 3:4] / 255.0; e[..., :3] *= e[..., 3:4] / 255.0
        o = pa * (1.0 - w) + e * w; o[..., :3] = o[..., :3] * 255.0 / np.maximum(o[..., 3:4], 1e-3); a[sl] = o
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"), x0, y0


def eye_upper_split(side):
    """Kelopak atas dipecah: (bulu mata yang bergerak, guratan lipatan lepas yang diam)."""
    img, x, y = L(f"Eyelid_Upper_{side}")
    a = np.array(img).astype(np.float32)
    a = dark_only(a, 122.0, 34.0)
    near = cv2.dilate((a[..., 3] > 170).astype(np.uint8), np.ones((5, 5), np.uint8))
    a[..., 3] = np.where((near > 0) | (a[..., 3] > 110), a[..., 3], 0)
    bottom, bx = upper_bottom(side)
    rows = np.arange(a.shape[0])[:, None] + y
    cols = np.arange(a.shape[1]) + x
    a[..., 3] *= np.clip(bottom[np.clip(cols - bx, 0, len(bottom) - 1)][None, :] + 2.5 - rows, 0, 1)
    lash = keep_components(a, min_frac=0.25, near=5)
    rest = a.copy(); rest[..., 3] = np.where(lash[..., 3] > 0, 0.0, a[..., 3])
    return (lash, x, y), (rest, x, y)


def eye_upper(side):
    """Kelopak atas + bulu mata, UTUH. Di PSD sebagian goresan tebalnya digambar di lapis iris (mata kanan-layar), sehingga saat
    iris bergeser kelopaknya menipis dan putih mata tampak 'menimpa bulu mata'. Bidang kelopak digambar penuh, tinta asli di atasnya."""
    g = EYE_GEO[side]; xa, xb = eye_span(side)
    lid = spline(g["lid"]); low_edge = spline(g["top"])[::-1].copy(); low_edge[:, 1] += 1.2
    poly = [lid] + [np.array(g[k], np.float64) for k in ("tail",) if g[k]] + [low_edge] + [np.array(g["wedge"], np.float64) for _ in (0,) if g["wedge"]]
    poly = np.vstack(poly)
    lash, lx, ly = eye_upper_split(side)[0]
    x0 = int(min(poly[:, 0].min(), lx)) - 4; y0 = int(min(poly[:, 1].min(), ly)) - 4
    x1 = int(max(poly[:, 0].max(), lx + lash.shape[1])) + 5; y1 = int(max(poly[:, 1].max(), ly + lash.shape[0])) + 5; w, h = x1 - x0, y1 - y0
    cols = np.arange(w) + x0; rows = np.arange(h)[:, None] + y0
    top_y = np.interp(cols, lid[:, 0], lid[:, 1]); low_y = eye_curve(side, "top", cols)
    t = np.clip((rows - top_y[None, :]) / np.maximum(low_y - top_y, 4.0)[None, :], 0, 1)[..., None]
    rgb = np.array(LID_TOP_INK, np.float32) * (1 - t) + np.array(LID_LOW_INK, np.float32) * t
    base = Image.fromarray(np.clip(np.dstack([rgb, fill_poly(poly, x0, y0, w, h) * 255.0]), 0, 255).astype(np.uint8), "RGBA")
    art = on_grid(lash.astype(np.float32), lx, ly, w, h, x0, y0)
    art[..., 3] *= np.where((cols > xa + 1) & (cols < xb - 1), np.clip(low_y[None, :] + 1.5 - rows, 0, 1), 1.0)   # tak ada tinta menjulur ke bukaan
    base.alpha_composite(Image.fromarray(np.clip(art, 0, 255).astype(np.uint8), "RGBA"))
    return crop_visible(np.array(base).astype(np.float32), x0, y0)


def eye_crease(side):
    """Lipatan kelopak = Eyelid_Crease + guratan lepas dari kelopak atas; diam di wajah (kalau ikut bulu mata jadi garis dobel saat menoleh)."""
    rest, x, y = eye_upper_split(side)[1]
    extra = Image.fromarray(np.clip(rest, 0, 255).astype(np.uint8), "RGBA")
    img, cx, cy = paste_at([(extra, x, y), L(f"Eyelid_Crease_{side}")])
    return Image.fromarray(np.clip(dark_only(np.array(img).astype(np.float32), 180.0, 35.0), 0, 255).astype(np.uint8), "RGBA"), cx, cy


def eye_lower(side):
    """Kelopak BAWAH (diam; melebur di akhir kedip): tinta asli di LUAR bukaan mata + satu garis bersambung di lengkung bawah.
    (Goresan putih 'basah' dan gumpalan abu potongan iris di lapis sumber dibuang.)"""
    img, x, y = L(f"Eyelid_Lower_{side}")
    pad = 12; a = np.pad(np.array(img).astype(np.float32), ((pad, pad), (pad, pad), (0, 0))); x -= pad; y -= pad; h, w = a.shape[:2]; k = 6
    a = dark_only(a, 135.0, 35.0)
    xa, xb = eye_span(side); cols = np.arange(w) + x; rows = np.arange(h)[:, None] + y
    low = eye_curve(side, "low", cols)
    a[..., 3] *= np.where((cols > xa) & (cols < xb), np.clip(rows - (low[None, :] - 1.5), 0, 1), 1.0)
    a = keep_components(a, min_frac=0.2, near=4)
    la, lb = EYE_GEO[side]["line"]; xs = np.linspace(la, lb, 200); ys = eye_curve(side, "low", xs) + 0.8
    jn = EYE_GEO[side].get("join")                                  # titik sambung ke ujung bulu mata atas (garis diteruskan ke sana)
    if jn: xs = np.append(xs, jn[0]); ys = np.append(ys, jn[1])
    ln = np.zeros((h * k, w * k), np.uint8)
    cv2.polylines(ln, [np.stack([(xs - x) * k, (ys - y) * k], 1).astype(np.int32)], False, 255, int(LOWER_W * k), cv2.LINE_AA)
    cov = cv2.resize(ln, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
    cov *= (np.clip((cols - la) / LOWER_FADE[side][0], 0, 1) * (1.0 if jn else np.clip((lb - cols) / LOWER_FADE[side][1], 0, 1)))[None, :] * 0.9
    base = np.dstack([np.broadcast_to(np.array(LOWER_INK, np.float32), (h, w, 3)), cov * 255.0])
    out = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8), "RGBA"); out.alpha_composite(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"))
    return crop_visible(np.array(out).astype(np.float32), x, y)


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
    face = grid(*face_clean())
    cover = np.zeros((h, w), np.float32)                                        # semua piksel mata terbuka
    for part in (eye_white(side), L(f"Eyelid_Upper_{side}"), L(f"Eyelid_Lower_{side}"), eye_upper(side), eye_lower(side), L(f"Eyelid_Crease_{side}")):
        cover = np.maximum(cover, (grid(*part)[..., 3] > 8).astype(np.float32))
    closed = grid(*L(f"Eye_Closed_{side}"))
    closed[..., 3] *= np.clip((np.arange(y0, y0 + h)[:, None] - CLOSED_TOP) / 6.0, 0, 1)   # tanpa lipatan kedua milik gambar tertutup (bayangan ganda)
    if c >= 1.0:
        cover = np.maximum(cover, (closed[..., 3] > 3).astype(np.float32))
    cover = cv2.dilate(cover, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (11, 11)))
    over = shade = under = None
    skin = face.copy()                                                          # kulit kelopak sama di semua tahap kedip
    base = np.clip(skin[..., :3], 0, 255).astype(np.uint8); smooth = cv2.medianBlur(base, 41).astype(np.float32)
    blot = ((np.abs(lum(skin) - lum(smooth)) > 3.5) & (lum(skin) > 165) & (cv2.erode((lum(skin) > 150).astype(np.uint8), np.ones((15, 15), np.uint8)) > 0))
    blot = cv2.dilate(blot.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
    blot &= cv2.erode((cover > 0).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    keep = np.zeros((h, w), np.uint8)
    for gx, gy, gr in CHEEK_GLINTS: cv2.circle(keep, (gx - x0, gy - y0), gr, 1, -1)
    blot &= keep == 0                                                           # kilau pipi tetap ada (tidak berkelip saat kedip)
    flat = cv2.inpaint(base, blot.astype(np.uint8), 9, cv2.INPAINT_TELEA).astype(np.float32)
    skin[..., :3] = np.where(blot[..., None], flat, skin[..., :3])
    if c >= 1.0:
        full = Image.fromarray(np.clip(skin, 0, 255).astype(np.uint8), "RGBA"); full.alpha_composite(Image.fromarray(closed.astype(np.uint8), "RGBA"))
        skin = np.array(full).astype(np.float32)
    if c < 1.0:
        cols = np.arange(x0, x0 + w); rows = np.arange(y0, y0 + h)[:, None]; xa, xb = eye_span(side)
        low = eye_curve(side, "low", cols); inside = (cols >= xa) & (cols <= xb)
        ends = LID_OPEN_ENDS[side]
        ox = [q[0] for q in ends[0]] + list(np.linspace(xa, xb, 80)) + [q[0] for q in ends[1]]
        oy = [q[1] for q in ends[0]] + list(eye_curve(side, "top", np.linspace(xa, xb, 80))) + [q[1] for q in ends[1]]
        up = np.interp(cols, ox, oy)                                            # tepi bawah kelopak atas saat terbuka
        cl = spline(LID_CLOSED[side]); arc = np.interp(cols, cl[:, 0], cl[:, 1])
        dy = c * (arc - up)
        dy = cv2.GaussianBlur(dy.astype(np.float32).reshape(1, -1), (0, 0), 1.5).ravel()
        upper = up + dy                                                          # tepi bawah kelopak atas saat ini
        lower = low + c * (arc + 2.0 - low)                                      # kelopak bawah ikut naik ke lengkung yang sama
        if c >= 0.8: lower = upper.copy()                                        # hampir tertutup: tak ada celah
        above = np.clip(upper[None, :] - rows + 0.5, 0, 1)
        below = np.clip(rows - lower[None, :] + 0.5, 0, 1) * inside[None, :]
        corner = np.clip(rows - upper[None, :] - 1.5, 0, 1) * (((cols < xa + 3) & (cols > xa - 40)) | ((cols > xb - 6) & (cols < xb + 24)))[None, :] * (c >= 0.4)
        cover = cover * np.maximum(np.maximum(above, below), corner)             # segitiga sudut mata ikut tertutup
        lash = grid(*eye_upper(side))
        if c >= 0.4:                                                           # helai tipis lepas di ujung bulu mata jadi kait saat turun
            solid = cv2.morphologyEx((lash[..., 3] > 128).astype(np.uint8), cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7)))
            lash[..., 3] *= cv2.GaussianBlur(cv2.dilate(solid, np.ones((3, 3), np.uint8)).astype(np.float32), (0, 0), 0.7)
        lash[..., :3] *= lash[..., 3:4] / 255.0
        mx = np.tile(np.arange(w, dtype=np.float32), (h, 1))
        my = np.arange(h, dtype=np.float32)[:, None] - dy.astype(np.float32)[None, :]
        over = cv2.remap(lash.astype(np.float32), mx, my.astype(np.float32), cv2.INTER_CUBIC, borderMode=cv2.BORDER_CONSTANT, borderValue=0)
        over = np.clip(over, 0, 255)
        over[..., :3] = np.where(over[..., 3:4] > 0.5, over[..., :3] * 255.0 / np.maximum(over[..., 3:4], 0.5), 0)
        if c < 0.8:
            op = grid(*eye_white(side))[..., 3] / 255.0                          # bayangan kelopak ikut turun menutupi bola mata
            fall = np.clip(1.0 - (rows - upper[None, :]) / 13.0, 0, 1) * (rows >= upper[None, :] - 1.0)
            al = BLINK_SHADE * fall * op * min(1.0, c / 0.35)
            shade = np.dstack([np.broadcast_to(np.array((38, 22, 24), np.float32), (h, w, 3)), al * 255.0])
            k = 6; ln = np.zeros((h * k, w * k), np.uint8); la, lb = EYE_GEO[side]["line"]          # garis kelopak bawah di posisi barunya
            xs = np.linspace(la, lb, 200); ys = np.interp(xs, cols, lower) + 0.8
            cv2.polylines(ln, [np.stack([(xs - x0) * k, (ys - y0) * k], 1).astype(np.int32)], False, 255, int(LOWER_W * k), cv2.LINE_AA)
            cov = cv2.resize(ln, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
            cov *= (np.clip((cols - la) / LOWER_FADE[side][0], 0, 1) * np.clip((lb - cols) / LOWER_FADE[side][1], 0, 1))[None, :] * 0.9
            under = np.dstack([np.broadcast_to(np.array(LOWER_INK, np.float32), (h, w, 3)), cov * 255.0])
    if 0.8 <= c < 1.0:
        cl = spline(LID_CLOSED[side]); la_, lb_ = cl[0, 0], cl[-1, 0]; xs = np.linspace(la_ + 1, lb_ - 1, 160)
        yl_ = np.interp(xs, cols, cv2.GaussianBlur(upper.astype(np.float32).reshape(1, -1), (0, 0), 4.0).ravel()); u_ = (xs - 0.5 * (la_ + lb_)) / (0.5 * (lb_ - la_))
        th_ = 1.0 + (LID_THICK - 1.0) * np.clip(1.0 - u_ * u_, 0, 1) ** 0.6
        cres = np.vstack([np.stack([xs, yl_ + 1.2], 1), np.stack([xs[::-1], (yl_ - th_)[::-1]], 1)])
        al = fill_poly(cres, x0, y0, w, h) * 255.0
        t_ = np.clip((rows - (upper[None, :] - LID_THICK)) / LID_THICK, 0, 1)[..., None]
        ink = np.array(LID_TOP_INK, np.float32) * (1 - t_) + np.array(LID_LOW_INK, np.float32) * t_
        over = np.dstack([ink, al])
    patch = skin.copy(); patch[..., 3] = np.clip(cv2.GaussianBlur(cover, (0, 0), 0.8) * face[..., 3], 0, 255)
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    if shade is not None: out.alpha_composite(Image.fromarray(np.clip(shade, 0, 255).astype(np.uint8), "RGBA"))
    out.alpha_composite(Image.fromarray(np.clip(patch, 0, 255).astype(np.uint8), "RGBA"))
    if under is not None: out.alpha_composite(Image.fromarray(np.clip(under, 0, 255).astype(np.uint8), "RGBA"))
    crease = grid(*eye_crease(side)); crease[..., 3] *= patch[..., 3] / 255.0       # satu lipatan, posisinya tetap di semua tahap
    out.alpha_composite(Image.fromarray(np.clip(crease, 0, 255).astype(np.uint8), "RGBA"))
    if over is not None:
        out.alpha_composite(Image.fromarray(np.clip(over, 0, 255).astype(np.uint8), "RGBA"))
    return crop_visible(np.array(out).astype(np.float32), x0, y0)


# ----------------------------------------------------------------------------------------------- mulut
# ----------------------------------------------------------------------------------------------- mulut
def over_face(names, thresh=9.0):
    """Gabungan beberapa lapis mulut di atas Face -> (warna, mask area yang mengubah wajah, x, y) pada kotak MOUTH_BOX."""
    x, y, x1, y1 = MOUTH_BOX
    face = on_grid(np.array(load("Face")).astype(np.float32), lay["Face"]["x"], lay["Face"]["y"], x1 - x, y1 - y, x, y)
    comp = Image.fromarray(face.astype(np.uint8), "RGBA"); al = np.zeros((y1 - y, x1 - x), np.float32)
    for n in names:
        t = on_grid(np.array(load(n)).astype(np.float32), lay[n]["x"], lay[n]["y"], x1 - x, y1 - y, x, y)
        comp.alpha_composite(Image.fromarray(t.astype(np.uint8), "RGBA")); al = np.maximum(al, t[..., 3])
    c = np.array(comp).astype(np.float32)
    diff = cv2.GaussianBlur(np.abs(c[..., :3] - face[..., :3]).max(axis=2), (0, 0), 0.8)
    m = ((diff > thresh) & (al > 6)).astype(np.uint8)
    m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9)))
    n_, lab, st, _ = cv2.connectedComponentsWithStats(m, 8)
    big = st[1:, 4].max(); keep = np.isin(lab, [i for i in range(1, n_) if st[i, 4] >= 0.02 * big]).astype(np.uint8)
    cnt, _ = cv2.findContours(keep, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    cv2.drawContours(keep, cnt, -1, 1, -1)
    return c, keep.astype(np.float32), x, y


_line = None
def line_y(xs):
    """Tengah garis bibir atas (gambar) di kolom PSD xs, dihaluskan."""
    global _line
    if _line is None:
        c, m, x, y = over_face(["Mouth_Line_Upper"], thresh=6.0)
        dark = (lum(c) < 85) & (m > 0.5)
        px, py = [], []
        for X in range(int(MOUTH_X[0]) + 4, int(MOUTH_X[1]) - 3):
            r = np.where(dark[:, X - x])[0]
            if len(r):
                top = r[np.concatenate([[True], np.diff(r) == 1]).cumprod().astype(bool)]       # goresan teratas saja
                px.append(X); py.append(y + top.mean())
        _line = np.polyfit(px, py, 4)
    return np.polyval(_line, np.clip(xs, MOUTH_X[0] + 4, MOUTH_X[1] - 4))


def curve_at(table, xs, sigma=2.0):
    fine = np.arange(MOUTH_X[0] - 10, MOUTH_X[1] + 11, 1.0)
    v = np.interp(fine, [p[0] for p in table], [p[1] for p in table], left=0.0, right=0.0).astype(np.float32)
    return np.interp(xs, fine, cv2.GaussianBlur(v.reshape(1, -1), (0, 0), sigma).ravel())


def upper_lip():
    """Bibir atas padat + garis bibir, dipotong tepat di bawah garis."""
    c, m, x, y = over_face(["Mouth_Lip_Upper", "Mouth_Line_Upper"], thresh=6.0)
    xs = np.arange(c.shape[1]) + x; rows = np.arange(c.shape[0])[:, None] + y
    mid = line_y(xs)[None, :]
    inside = np.clip((xs - (MOUTH_X[0] - 8)) / 5.0, 0, 1) * np.clip(((MOUTH_X[1] + 8) - xs) / 5.0, 0, 1)
    m = m * np.clip(mid + 2.6 - rows, 0, 1) * inside[None, :]
    # garis dipertebal tipis mengikuti kurva agar menutup rapat tepi atas bibir bawah saat tertutup
    stroke = np.clip(2.0 - np.abs(rows - mid), 0, 1) * (np.clip((xs - (MOUTH_X[0] + 8)) / 8.0, 0, 1) * np.clip(((MOUTH_X[1] - 8) - xs) / 8.0, 0, 1))[None, :]
    c[..., :3] = c[..., :3] * (1 - stroke[..., None]) + np.array((70.0, 30.0, 26.0), np.float32) * stroke[..., None]
    m = np.maximum(m, stroke)
    wedge = ((lum(c) < 120) & (rows < mid - WEDGE_H) & (xs[None, :] > WEDGE_X) & (m > 0.05)).astype(np.uint8)
    wedge = cv2.dilate(wedge, np.ones((3, 3), np.uint8))
    near_ = (m > 0.5) & (lum(c) > 140) & (lum(c) < 215) & (rows < mid - 4.0) & (np.abs(xs[None, :] - (WEDGE_X - 8)) < 14)
    lipc = np.broadcast_to(np.median(c[..., :3][near_], axis=0), c[..., :3].shape)
    k_ = cv2.GaussianBlur(wedge.astype(np.float32), (0, 0), 1.3)[..., None]
    c[..., :3] = c[..., :3] * (1 - k_) + lipc * k_
    c[..., 3] = np.clip(cv2.GaussianBlur(m, (0, 0), 0.7) * 255.0, 0, 255)
    return crop_visible(c, x, y)


def lower_lip():
    """Bibir bawah + bayangan dagu TERTUTUP: gambar bibir bawah asli dinaikkan sebesar tinggi celah bawaan (dagu ikut sebagian),
    lalu diteruskan sedikit ke balik garis atas dengan warna bibir."""
    c, m, x, y = over_face(["Mouth_Lip_Lower"], thresh=5.0)
    h, w = m.shape; xs = np.arange(w) + x; rows = np.arange(h)[:, None] + y
    mid = line_y(xs)
    shift = (curve_at(MOUTH_GAP, xs) + 3.0 * np.clip(curve_at(MOUTH_GAP, xs) / 6.0, 0, 1))[None, :]
    d = rows - mid[None, :]
    fall = np.interp(d, [-1e3, 16, 45, 75, 1e3], [1.0, 1.0, 0.35, 0.0, 0.0])
    mx = np.tile(np.arange(w, dtype=np.float32), (h, 1))
    my = (np.arange(h, dtype=np.float32)[:, None] + (shift * fall).astype(np.float32)).astype(np.float32)
    wc = cv2.remap(c.astype(np.float32), mx, my, cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    wm = cv2.remap(m.astype(np.float32), mx, my, cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT)
    soft = cv2.GaussianBlur(cv2.dilate(wm, np.ones((3, 3), np.uint8)), (0, 0), 1.8)
    soft = soft * (np.clip((xs - (MOUTH_X[0] - 6)) / 8.0, 0, 1) * np.clip(((MOUTH_X[1] + 6) - xs) / 8.0, 0, 1))[None, :]
    tone = np.zeros((1, w, 3), np.float32)
    for k in range(w):
        src = min(max(int(round(mid[k] - y)) + LIP_SAMPLE, 0), h - 1); tone[0, k] = wc[src, k, :3]
    tone = cv2.GaussianBlur(tone, (0, 0), 5.0)
    hid = np.clip((mid[None, :] + 3.5 - rows) / 2.0, 0, 1)[..., None]
    wc[..., :3] = wc[..., :3] * (1 - hid) + tone * hid
    span = np.clip((xs - (MOUTH_X[0] + 3)) / 8.0, 0, 1) * np.clip(((MOUTH_X[1] - 3) - xs) / 8.0, 0, 1)
    below = np.clip((rows - mid[None, :]) / 2.0, 0, 1)
    up = np.clip((rows - (mid[None, :] - 4.0)) / 2.0, 0, 1) * np.clip((mid[None, :] + 5.0 - rows) / 2.0, 0, 1) * span[None, :]
    soft = np.maximum(soft * below, up)
    wc[..., 3] = np.clip(soft * 255.0, 0, 255)
    return crop_visible(wc, x, y)


def _palette():
    c, m, x, y = over_face(["Mouth_Open_Artist"], thresh=6.0)
    box = c[1160 - y:1182 - y, 1525 - x:1615 - x, :3].reshape(-1, 3)
    l = 0.3 * box[:, 0] + 0.59 * box[:, 1] + 0.11 * box[:, 2]
    dark = np.median(box[(l > 35) & (l < 80)], axis=0)
    tongue = np.median(box[(l > 105) & (l < 170) & (box[:, 0] > box[:, 1] + 35)], axis=0)
    return dark, tongue


def mouth_open():
    """Rongga mengikuti gambar terbuka artist (atas = garis bibir), warna rongga & lidah dari artist, garis tepi bawah tegas."""
    S_ = 4
    x0, x1 = int(MOUTH_X[0]) - 2, int(MOUTH_X[1]) + 3; y0, y1 = 1132, 1200
    xs = x0 + (np.arange((x1 - x0) * S_) + 0.5) / S_; ys = (y0 + (np.arange((y1 - y0) * S_) + 0.5) / S_)[:, None]
    mid = line_y(xs); d = curve_at(MOUTH_DEPTH, xs) * (xs > MOUTH_DEPTH[0][0]) * (xs < MOUTH_DEPTH[-1][0])
    top = mid - 0.5; bottom = mid + d
    cover = np.clip((ys - top[None, :]) * S_ / 2, 0, 1) * np.clip((bottom[None, :] - ys) * S_ / 2, 0, 1) * (d > 0.4)[None, :]
    t = np.clip((ys - mid[None, :]) / np.maximum(d[None, :], 1e-3), 0, 1)
    dark, tongue = _palette()
    u = np.clip((xs - 1552.0) / 44.0, -1.6, 1.6)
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
    """Gigi atas RATA (lengkung landai searah kemiringan mulut); tertutup bibir saat diam, tersingkap saat membuka."""
    up, ux, uy = upper_lip(); ua = np.array(up)[..., 3]
    S_ = 4
    x0, x1 = int(TEETH_X[0]), int(TEETH_X[1]); y0, y1 = 1130, 1186
    xs = x0 + (np.arange((x1 - x0) * S_) + 0.5) / S_; ys = (y0 + (np.arange((y1 - y0) * S_) + 0.5) / S_)[:, None]
    cx = 0.5 * (x0 + x1); half = 0.5 * (x1 - x0); u = (xs - cx) / half
    slope = np.polyfit(xs, line_y(xs), 1)
    bottom = np.polyval(slope, xs) + 2.8 - 2.6 * u * u - 3.0 * np.clip((np.abs(u) - 0.75) / 0.25, 0, 1) ** 2
    bottom = np.minimum(bottom, line_y(xs) + 3.2)
    top = np.empty_like(xs)
    for i, X in enumerate(xs):
        k = int(X - ux); r = np.where(ua[:, k] > 200)[0] if 0 <= k < ua.shape[1] else []
        lip_top = uy + r.min() if len(r) else line_y(X) - 8
        top[i] = max(lip_top + 3.0, line_y(X) - 12.0)
    cover = ((ys >= top[None, :]) & (ys <= bottom[None, :])).astype(np.float32)
    cover *= np.clip((1.0 - np.abs(u)) / 0.12, 0, 1)[None, :]
    c, m, ox, oy = over_face(["Mouth_Open_Artist"], thresh=6.0)
    box = c[1151 - oy:1163 - oy, 1542 - ox:1590 - ox, :3].reshape(-1, 3); l = 0.3 * box[:, 0] + 0.59 * box[:, 1] + 0.11 * box[:, 2]
    base = np.median(box[l > 200], axis=0)
    d = np.clip((bottom[None, :] - ys) / 9.0, 0, 1)
    shade = 1.0 - 0.18 * np.clip((d - 0.5) / 0.5, 0, 1) - 0.22 * np.clip((np.abs(u) - 0.45) / 0.55, 0, 1)[None, :]
    edge = np.clip(1.0 - (bottom[None, :] - ys) / 1.0, 0, 1)
    rgb = base[None, None, :] * shade[..., None] * (1 - 0.2 * edge[..., None])
    a = np.dstack([rgb * cover[..., None], cover * 255.0]).astype(np.float32)
    a = cv2.resize(a, (x1 - x0, y1 - y0), interpolation=cv2.INTER_AREA)
    al = a[..., 3:4]; a[..., :3] = np.where(al > 0.5, a[..., :3] * 255.0 / np.maximum(al, 0.5), 0)
    return crop_visible(a, x0, y0)


# ----------------------------------------------------------------------------------------------- wajah, leher, baju
_FACE_RF = None
def face_clean():
    """Face bersih + kulit di BALIK alis diisi ulang (sisa bentuk alis & bayangan yang menempel di bawahnya tampak begitu alis bergerak).
    Semua pemakai Face (lapis wajah, bingkai kedip, dsb.) memakai versi yang sama supaya warnanya tetap cocok."""
    global _FACE_RF
    if _FACE_RF is None:
        from brow_refill import refill_behind_brows
        img, x, y = _face_clean_raw()
        _FACE_RF = refill_behind_brows(img, x, y, [L("Eyebrow_L"), L("Eyebrow_R")], grow=8, down=45, ink_lum=110.0)
    return _FACE_RF[0].copy(), _FACE_RF[1], _FACE_RF[2]

def _face_clean_raw():
    """Face tanpa noda abu di sudut luar mata kanan-layar (tampak saat berkedip) dan tanpa kilap bibir ganda."""
    img, x, y = L("Face"); a = np.array(img).astype(np.float32)
    # kulit di sudut luar mata dibangun ulang dari satu baris bersih di atasnya, sejajar garis tepi wajah (rim terang tetap utuh)
    def edge(row):                                                              # posisi tepi wajah sub-piksel (dari cakupan alpha)
        line = a[row - y, :, 3]; last = int(np.where(line > 200)[0].max())
        return x + last - 4 + float(np.clip(line[last - 4:last + 8] / 255.0, 0, 1).sum()) - 1.0
    rows = np.arange(SMUDGE_ROWS[0] - 12, SMUDGE_ROWS[1] + 12)
    exs = np.array([edge(r_) for r_ in rows], np.float32)
    exs = cv2.GaussianBlur(exs.reshape(-1, 1), (0, 0), sigmaX=0.01, sigmaY=4.0)[:, 0]   # tepi halus (tak bertangga)
    ref_y, D = SMUDGE_REF, SMUDGE_D
    ref = a[ref_y - y - 3:ref_y - y + 4].mean(axis=0)
    ds = np.arange(0, D + 6)
    profile = np.stack([np.interp(edge(ref_y) - ds, np.arange(ref.shape[0]) + x, ref[:, ch]) for ch in range(3)], axis=1)
    for row in range(SMUDGE_ROWS[0], SMUDGE_ROWS[1]):
        ex = float(exs[row - rows[0]])
        w_row = min(1.0, (row - SMUDGE_ROWS[0]) / 8.0, (SMUDGE_ROWS[1] - row) / 10.0)
        for c in range(int(ex) - D - 1 - x, int(ex) + 1 - x):
            d = ex - (c + x)                                                    # jarak dari tepi; px terluar = garis tepi asli
            k = w_row * float(np.clip(min((d - SMUDGE_KEEP + 1) / 1.5, (D + 1 - d) / 10.0), 0, 1))
            if k <= 0: continue
            col = np.array([np.interp(d, ds, profile[:, ch]) for ch in range(3)])
            a[row - y, c, :3] = a[row - y, c, :3] * (1 - k) + col * k
    sx, sy, sr = FACE_SPECK                                                     # bintik samar di bawah iris (tampak saat mata tertutup)
    box = a[sy - sr * 2 - y:sy + sr * 2 - y, sx - sr * 2 - x:sx + sr * 2 - x]
    m = np.zeros(box.shape[:2], np.uint8); cv2.circle(m, (sr * 2, sr * 2), sr, 1, -1)
    fix = cv2.inpaint(np.clip(box[..., :3], 0, 255).astype(np.uint8), m, 5, cv2.INPAINT_TELEA).astype(np.float32)
    soft = np.clip(cv2.GaussianBlur(m.astype(np.float32), (0, 0), 1.5), 0, 1)[..., None]
    box[..., :3] = box[..., :3] * (1 - soft) + fix * soft
    hx0, hy0, hx1, hy1 = FACE_GLINT
    lip = a[hy0 - y:hy1 - y, hx0 - x:hx1 - x]
    glint = cv2.dilate((lum(lip) > cv2.medianBlur(np.clip(lum(lip), 0, 255).astype(np.uint8), 25).astype(np.float32) + 5.0).astype(np.uint8), np.ones((7, 7), np.uint8))
    lip[..., :3] = cv2.inpaint(lip[..., :3].astype(np.uint8), glint, 5, cv2.INPAINT_TELEA).astype(np.float32)
    lip_ = np.zeros(a.shape[:2], np.uint8); cv2.fillPoly(lip_, [np.array([(px - x, py - y) for px, py in FACE_LIP], np.int32)], 1)
    bx0, by0, bx1, by1 = 1440, 1100, 1660, 1240
    box = a[by0 - y:by1 - y, bx0 - x:bx1 - x]; m_ = lip_[by0 - y:by1 - y, bx0 - x:bx1 - x]
    src_off = np.maximum(m_, cv2.dilate((lum(box) < 205).astype(np.uint8), np.ones((9, 9), np.uint8)))          # garis dagu & tinta bukan sumber warna
    clean = cv2.inpaint(np.clip(box[..., :3], 0, 255).astype(np.uint8), src_off, 9, cv2.INPAINT_TELEA).astype(np.float32)
    clean = cv2.GaussianBlur(clean, (0, 0), 2.0)
    soft = np.clip(cv2.GaussianBlur(cv2.dilate(m_, np.ones((3, 3), np.uint8)).astype(np.float32), (0, 0), 2.5), 0, 1)[..., None]
    box[..., :3] = box[..., :3] * (1 - soft) + clean * soft
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"), x, y


def face_head():
    img, x, y = face_clean()
    return crop_visible(np.array(img).astype(np.float32), x, y)


def clothes_full():
    """Clothes + penutup nama/lambang (Badge_Cover) = baju seperti tampak pada gambar."""
    img, x, y = L("Clothes"); can = np.array(img).astype(np.float32)
    b, bx, by = L("Badge_Cover")
    top = Image.fromarray(on_grid(np.array(b).astype(np.float32), bx, by, img.width, img.height, x, y).astype(np.uint8), "RGBA")
    out = Image.fromarray(can.astype(np.uint8), "RGBA"); out.alpha_composite(top)
    return out, x, y


def skin_mask():
    """Kulit leher yang ikut tergambar di tepi kerah pada lapis Clothes (kotak SKIN_WIN) -> mask 0..1."""
    x0, y0, x1, y1 = SKIN_WIN
    img, x, y = clothes_full()
    a = on_grid(np.array(img).astype(np.float32), x, y, x1 - x0, y1 - y0, x0, y0)
    r, b, al = a[..., 0], a[..., 2], a[..., 3]
    core = ((r - b > 22) & (lum(a) > 158) & (al > 60)).astype(np.uint8)
    n, lab, st, _ = cv2.connectedComponentsWithStats(core, 8)
    core = np.isin(lab, [i for i in range(1, n) if st[i, 4] >= 25]).astype(np.uint8)
    soft = cv2.dilate(core, np.ones((5, 5), np.uint8)) & ((r - b > 12) & (lum(a) > 150) & (al > 4)).astype(np.uint8)
    return np.maximum(core, soft).astype(np.float32)


def clothes_front():
    """Baju depan: tanpa kulit leher (kalau diam di tempat, menyembul sebagai serpihan merah muda saat leher bergeser)."""
    img, x, y = clothes_full(); a = np.array(img).astype(np.float32)
    m = on_grid(cv2.GaussianBlur(skin_mask(), (0, 0), 0.6), SKIN_WIN[0], SKIN_WIN[1], img.width, img.height, x, y)
    a[..., 3] *= 1.0 - np.clip(m * 1.2, 0, 1)
    fx0, fy0, fx1, fy1 = FAINT_LINE; box = a[fy0 - y:fy1 - y, fx0 - x:fx1 - x]; box[..., 3][box[..., 3] < 190] = 0
    stub = np.zeros(a.shape[:2], np.uint8); cv2.fillPoly(stub, [np.array([(px - x, py - y) for px, py in STUB], np.int32)], 1)
    a[..., 3][(stub > 0) & (lum(a) < 150)] = 0                      # runcingan garis di puncak kerah kiri (jadi kait saat leher bergeser)
    x0, y0_, x1, y1_ = SKIN_WIN                                                         # serpihan garis putus-putus di sisi leher
    n_, lab, st, _ = cv2.connectedComponentsWithStats((a[..., 3] > 12).astype(np.uint8), 8)
    crumb = np.isin(lab, [i for i in range(1, n_) if st[i, 4] < 120 and x0 - x <= st[i, 0] <= x1 - x and y0_ - y <= st[i, 1] <= y1_ - y])
    a[..., 3][crumb] = 0
    return crop_visible(a, x, y)


def edge_outline(b_, pts, side, width, lo=110.0):
    """Garis tepi leher dibuat ulang mulus dan diteruskan ke balik kerah (side: -1 tepi kiri, +1 tepi kanan; width = lebar isian dalam)."""
    h, w = b_.shape[:2]; X0, Y0 = NECK_BOX[0], NECK_BOX[1]
    ys = np.arange(h) + Y0; cols = np.arange(w)[None, :] + X0
    xe = cv2.GaussianBlur(np.interp(ys, [p[1] for p in pts], [p[0] for p in pts]).astype(np.float32).reshape(-1, 1), (0, 0), 3).ravel()[:, None]
    band = ((ys >= pts[0][1]) & (ys <= pts[-1][1]))[:, None]
    inward = (xe - cols) * side
    skin = (b_[..., 3] > 245) & (lum(b_) > 165)
    rgb = cv2.inpaint(np.clip(b_[..., :3], 0, 255).astype(np.uint8), (~skin).astype(np.uint8), 5, cv2.INPAINT_TELEA).astype(np.float32)
    inner = band & (ys[:, None] <= pts[-1][1] - 8) & (ys[:, None] >= pts[0][1] + 18) & (inward >= 0) & (inward < width) & ((b_[..., 3] < 250) | (lum(b_) < lo))
    b_[..., :3] = np.where(inner[..., None], rgb, b_[..., :3]); b_[..., 3] = np.where(inner, 255.0, b_[..., 3])
    cut_w = np.where(band, np.clip((ys[:, None] - pts[0][1]) / 14.0, 0, 1), 0.0)           # pemangkasan luar masuk bertahap di ujung atas
    b_[..., 3] *= 1.0 - cut_w * (1.0 - np.clip(inward + OUTLINE_W * 0.55, 0, 1))
    k = 4; line = np.zeros((h * k, w * k), np.uint8)
    poly = np.array([[(xe[r, 0] - X0) * k, r * k] for r in range(h) if band[r, 0]], np.int32)
    cv2.polylines(line, [poly], False, 255, int(OUTLINE_W * k), cv2.LINE_AA)
    cov = cv2.resize(line, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
    cov *= (np.clip((ys - pts[0][1]) / 16.0, 0, 1) * np.clip((pts[-1][1] - ys) / 10.0, 0, 1))[:, None]
    na = cov + b_[..., 3] / 255.0 * (1 - cov)
    b_[..., :3] = (np.array(OUTLINE_INK, np.float32) * cov[..., None] + b_[..., :3] * (b_[..., 3] / 255.0 * (1 - cov))[..., None]) / np.maximum(na, 1e-4)[..., None]
    b_[..., 3] = na * 255.0
    return b_


def shadow_under_jaw(b_):
    """Leher di balik wajah diberi warna bayangan dagu (diteruskan dari tepat di bawah garis rahang). Kalau dibiarkan terang, saat
    kepala terangkat / miring muncul pita pucat di bawah rahang yang terbaca sebagai garis rahang dobel."""
    x0, y0 = NECK_BOX[0], NECK_BOX[1]; h, w = b_.shape[:2]
    f, fx, fy = face_clean()
    fa = on_grid(np.array(f)[..., 3].astype(np.float32), fx, fy, w, h, x0, y0) > 200
    fa[JAW_LIMIT - y0:] = False
    jaw = np.array([np.where(fa[:, c])[0].max() if fa[:, c].any() else -1 for c in range(w)], np.float32)
    cols = np.where((jaw > 0) & (np.arange(w) + x0 >= JAW_X[0]) & (np.arange(w) + x0 <= JAW_X[1]))[0]
    tone = np.zeros((len(cols), 3), np.float32); good = np.zeros(len(cols), bool)
    for i, c in enumerate(cols):
        seg = b_[int(jaw[c]) + 5:int(jaw[c]) + 13, c]
        m = (seg[:, 3] > 245) & (lum(seg) > 130)
        if m.any(): tone[i] = np.median(seg[m, :3], axis=0); good[i] = True
    for ch in range(3): tone[:, ch] = np.interp(cols, cols[good], tone[good, ch])
    tone = cv2.GaussianBlur(tone.reshape(1, -1, 3), (0, 0), 18.0)[0]
    tone = 0.45 * tone + 0.55 * np.median(tone, axis=0)
    rows = np.arange(h)
    xl = np.interp(rows + y0, [1100, 1112, 1130, 1152, 1169, 1191, 1219, 1247, 1262], [1199, 1203, 1216, 1228, 1235, 1239, 1241, 1241, 1240.5])
    for i, c in enumerate(cols):
        m = np.clip((jaw[c] + 7.0 - rows) / 4.0, 0, 1) * np.clip((c + x0 - xl - 7.0) / 6.0, 0, 1) * (b_[:, c, 3] > 20)
        m *= np.clip((c + x0 - JAW_X[0]) / 10.0, 0, 1)
        b_[:, c, :3] = b_[:, c, :3] * (1 - m[:, None]) + tone[i] * m[:, None]
    return b_


def neck_body():
    """Leher satu lapis: Neck + bayangan kulit tepi kerah (dari Clothes), garis tepi mulus sampai ke balik kerah."""
    img, x, y = L("Neck"); x0, y0, x1, y1 = NECK_BOX
    b_ = on_grid(np.array(img).astype(np.float32), x, y, x1 - x0, y1 - y0, x0, y0)
    cl, cx_, cy_ = clothes_full()
    sx0, sy0, sx1, sy1 = SKIN_WIN
    sk = on_grid(np.array(cl).astype(np.float32), cx_, cy_, x1 - x0, y1 - y0, x0, y0)
    m = on_grid(skin_mask(), sx0, sy0, x1 - x0, y1 - y0, x0, y0)
    k = (m * sk[..., 3] / 255.0 * (b_[..., 3] > 245) * np.clip((lum(sk) - 165.0) / 15.0, 0, 1))[..., None]
    b_[..., :3] = b_[..., :3] * (1 - k) + sk[..., :3] * k
    # taji garis di kiri atas (di luar tepi leher; tersingkap saat kepala miring)
    ys = np.arange(y1 - y0) + y0; cols = np.arange(x1 - x0)[None, :] + x0
    xl = np.interp(ys, [1100, 1112, 1130, 1152, 1169, 1191, 1219, 1247, 1262], [1199, 1203, 1216, 1228, 1235, 1239, 1241, 1241, 1240.5])[:, None]
    b_[..., 3] *= 1.0 - np.clip(xl - 3.5 - cols, 0, 1) * ((ys >= 1080) & (ys <= 1262))[:, None]
    b_ = shadow_under_jaw(b_)
    b_ = edge_outline(b_, OUTLINE_R, 1, 24.0)
    b_ = edge_outline(b_, OUTLINE_L, -1, 36.0)
    return crop_visible(b_, x0, y0)


def collar_back():
    """Isian kerah di belakang leher, dua sisi. Hanya pada daerah yang saat diam tertutup leher/baju (atau celah sempit di antaranya)."""
    x0, y0, x1, y1 = 1200, 1295, 1540, 1485; w, h = x1 - x0, y1 - y0; k = 4
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for pts, (c_top, c_low), s0 in zip((BACK_L, BACK_R), BACK_COL, BACK_LINE_FROM):
        P = np.array([((px - x0) * k, (py - y0) * k) for px, py in pts], np.int32)
        m = np.zeros((h * k, w * k), np.uint8); cv2.fillPoly(m, [P], 255, cv2.LINE_AA)
        al = cv2.resize(m, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32)
        ln = np.zeros_like(m); cv2.polylines(ln, [P[s0:BACK_TOP]], False, 255, int(3.6 * k), cv2.LINE_AA)
        cov = cv2.resize(ln, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32)[..., None] / 255.0
        ymin = min(p[1] for p in pts) - y0
        t = np.clip((np.arange(h)[:, None] - ymin) / 70.0, 0, 1)[..., None]
        rgb = np.array(c_top, np.float32) * (1 - t) + np.array(c_low, np.float32) * t
        rgb = np.broadcast_to(rgb, (h, w, 3)) * (1 - cov) + np.array(BACK_INK, np.float32) * cov
        al = np.maximum(al, cov[..., 0] * 255.0)
        out.alpha_composite(Image.fromarray(np.dstack([rgb, al]).clip(0, 255).astype(np.uint8), "RGBA"))
    a = np.array(out).astype(np.float32)
    rest = np.zeros((h, w), np.float32)
    for img, ix, iy in (neck_body(), clothes_front()):
        rest = np.maximum(rest, on_grid(np.array(img)[..., 3].astype(np.float32), ix, iy, w, h, x0, y0))
    solid = (rest > 200).astype(np.uint8)
    solid = cv2.morphologyEx(solid, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (BACK_BRIDGE, BACK_BRIDGE)))
    cv2.fillPoly(solid, [np.array([(px - x0, py - y0) for px, py in BACK_TIP], np.int32)], 1)
    a[..., 3] *= cv2.GaussianBlur(solid.astype(np.float32), (0, 0), 0.7)
    return crop_visible(a, x0, y0)


def arm_upper(name):
    """Lengan atas diteruskan ke balik lengan baju (hanya pada area yang saat diam tertutup baju), agar tak ada celah saat bergerak."""
    img, x, y = L(name); pad = ARM_EXT
    a = np.zeros((img.height + pad, img.width, 4), np.float32); a[pad:] = np.array(img).astype(np.float32)
    y -= pad
    ext = np.zeros_like(a)
    for c in range(a.shape[1]):
        r = np.where(a[:, c, 3] > 200)[0]
        if not len(r): continue
        t = r.min(); src = a[min(t + 4, a.shape[0] - 1):min(t + 12, a.shape[0]), c]
        ext[max(0, t - pad):t + 4, c, :3] = src[:, :3].mean(axis=0); ext[max(0, t - pad):t + 4, c, 3] = 255.0
    ext[..., :3] = cv2.GaussianBlur(ext[..., :3], (0, 0), sigmaX=1.2, sigmaY=0.1)
    cl = on_grid(np.array(clothes_front()[0])[..., 3].astype(np.float32), clothes_front()[1], clothes_front()[2], a.shape[1], a.shape[0], x, y)
    hidden = cv2.erode((cl > 248).astype(np.uint8), np.ones((5, 5), np.uint8)).astype(np.float32)
    ext[..., 3] *= hidden
    out = a.copy(); fill = (a[..., 3] < 250) & (ext[..., 3] > 0)
    k = np.where(fill, 1.0 - a[..., 3] / 255.0, 0.0)[..., None]
    out[..., :3] = a[..., :3] * (1 - k) + ext[..., :3] * k; out[..., 3] = np.maximum(a[..., 3], ext[..., 3] * fill)
    return crop_visible(out, x, y)


def cleaned(name, frac=0.004, near=14):
    img, x, y = L(name)
    return crop_visible(keep_components(np.array(img).astype(np.float32), min_frac=frac, near=near), x, y)


def hair_front(strays=False):
    """Poni depan; goresan tipis lepas (garis tepi wajah/telinga yang ikut di lapis ini) dipisah ke lapis diam agar tak ikut berayun."""
    img, x, y = L("Hair_Front"); a = np.array(img).astype(np.float32)
    main_ = keep_components(a, min_frac=0.08, near=3)
    if not strays: return crop_visible(main_, x, y)
    rest = a.copy(); rest[..., 3] = np.where(main_[..., 3] > 0, 0.0, a[..., 3])
    return crop_visible(rest, x, y)


def highlight_dot(side):
    """Hanya titik kilap bulat. (Di mata kanan-layar lapis ini juga memuat sabit putih di tepi iris -> terlihat sebagai garis potongan.)"""
    img, x, y = L(f"Eye_Highlight_{side}"); a = np.array(img).astype(np.float32)
    n, lab, st, _ = cv2.connectedComponentsWithStats((a[..., 3] > 40).astype(np.uint8), 8)
    best = max(range(1, n), key=lambda i: st[i, 4] / float(max(st[i, 2], st[i, 3]) ** 2))
    a[..., 3] *= cv2.dilate((lab == best).astype(np.uint8), np.ones((3, 3), np.uint8))
    return crop_visible(a, x, y)


def iris_disc(side):
    """Iris sebagai bulatan UTUH: bagian yang di gambar asli tertutup kelopak (atas) atau terpotong di tepi diisi warna iris,
    serpihan bulu mata cokelat dibuang. Tanpa ini muncul celah putih di antara iris dan kelopak saat bergerak."""
    img, x, y = L(f"Iris_{side}"); pad = 16
    a = np.pad(np.array(img).astype(np.float32), ((pad, pad), (pad, pad), (0, 0))); x -= pad; y -= pad
    cx, cy, rx, ry = IRIS_DISC[side]; h, w = a.shape[:2]; k = 4
    ux_ = (np.arange(w * k)[None, :] + 0.5) / k + x - cx; uy_ = (np.arange(h * k)[:, None] + 0.5) / k + y - cy
    n_ = np.where(uy_ < 0, IRIS_TOP_N[side], 2.0)
    big = ((np.abs(ux_ / rx) ** n_ + np.abs(uy_ / ry) ** n_) <= 1.0).astype(np.uint8) * 255
    disc = cv2.resize(big, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
    gx = (np.arange(w)[None, :] + x - cx) / rx; gy = (np.arange(h)[:, None] + y - cy) / ry; rad = np.sqrt(gx * gx + gy * gy)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    lash = (r - b > 5) & (r - g > 4) & (lum(a) < 80) & (gy < 0.1)
    valid = (a[..., 3] > 235) & ~lash & (rad < 0.99)
    valid = cv2.erode(valid.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    fill = cv2.inpaint(a[..., :3].astype(np.uint8), (~valid).astype(np.uint8), 6, cv2.INPAINT_TELEA).astype(np.float32)
    top = np.clip((-gy - 0.35) / 0.35, 0, 1)                                            # bagian atas: bayangan kelopak (gelap rata)
    fill = fill * (1 - top[..., None]) + np.array(IRIS_DARK, np.float32) * top[..., None]
    soft = cv2.GaussianBlur(valid.astype(np.float32), (0, 0), 1.2)[..., None]
    rgb = a[..., :3] * soft + fill * (1 - soft)
    rim = np.clip((rad - 0.86) / 0.1, 0, 1)[..., None] * np.clip(1.0 - soft + np.clip(-gy, 0, 1)[..., None], 0, 1)   # cincin gelap di tepi isian
    rgb = rgb * (1 - rim) + np.array(IRIS_DARK, np.float32) * rim
    out = np.dstack([rgb, disc * 255.0])
    return crop_visible(out, x, y)


def iris(side):
    return paste_at([iris_disc(side), L(f"Pupil_{side}"), highlight_dot(side)])


# ----------------------------------------------------------------------------------------------- susunan (bawah -> atas)
def eyes(side, tag):
    return [
        (f"eyewhite-{tag}", lambda: eye_white(side), f"eyeWhite{tag.upper()}"),
        (f"irides-{tag}", lambda: iris(side), f"iris{tag.upper()}"),
        (f"facedetail-{tag} 4", lambda: lash_patch(eye_lower(side), side, lower=True), f"lid{tag.upper()}"),     # batas bawah putih mata saat menoleh
        (f"eyelash-{tag}", lambda: lash_patch(lash_extend(eye_upper(side), side), side), None),
        (f"facedetail-{tag} 5", lambda: eye_crease(side), None),
    ] + [(f"facedetail-{tag} {11 + i}" if c < 1.0 else f"facedetail-{tag} 6", (lambda c=c: blink_frame(side, c)), f"blink{tag.upper()}")
         for i, c in enumerate(BLINK_AT)]


def S(name, src, role=None):
    return (name, (lambda: L(src)), role)


STACK = (
    [S("facedetail 2", "Hair_Back_Fill"),
     # lengan layar kanan: di BELAKANG badan
     ("handwear-l 1", lambda: arm_upper("Arm_Upper_R"), "armL"), S("handwear-l 2", "Arm_Lower_R", "armL"), S("handwear-l 3", "Hand_R", "armL"),
     ("handwear-r 1", lambda: arm_upper("Arm_Upper_L"), "armR"),      # lengan atas layar kiri: di balik lengan baju
     ("topwear 5", collar_back, None),                                 # kerah belakang (di balik leher)
     ("topwear 3", neck_body, "neckBend"),
     ("topwear 1", clothes_front, "clothes"),
     S("facedetail-r 2", "Ear_L"),
     ("face", face_head, "face")]
    + eyes("R", "l") + eyes("L", "r")
    + [("facedetail 10", lower_lip, "mouthLower"),
       ("facedetail 11", mouth_open, "mouthCavity"),
       ("facedetail 14", mouth_teeth, "mouthTeeth"),
       ("facedetail 16", upper_lip, "mouthRef"),
       S("eyebrow-l", "Eyebrow_R"), S("eyebrow-r", "Eyebrow_L"),
       S("handwear-r 2", "Arm_Lower_L", "armR"), S("handwear-r 3", "Hand_L", "armR"),
       ("facedetail 17", lambda: cleaned("Hair_Under", 0.02, 0), None),
       ("facedetail 18", lambda: hair_front(True), None),
       ("facedetail-r 3", lambda: cleaned("Hair_Side_L"), "hair"),
       ("facedetail 20", hair_front, "hair"),
       S("facedetail 21", "Hair_Top"),
       S("facedetail-r 7", "Hair_Lock_L", "hair"),
       S("facedetail-l 7", "Hair_Lock_R", "hair")]
)


def scaled(img):
    if SCALE != 1.0:
        size = (max(1, round(img.width * SCALE)), max(1, round(img.height * SCALE)))
        img = img.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")    # RGBa = premultiplied
    return bleed(img)


def bleed(img):
    """Warna piksel tepi yang nyaris transparan diambil dari tetangga yang pekat. Kalau dibiarkan acak (merah/kuning/putih sisa
    pembagian alpha), saat tekstur disaring muncul bintik berwarna di tepi lapis (mis. di bawah mata ketika berkedip)."""
    a = np.array(img.convert("RGBA")).astype(np.float32); w = (a[..., 3] >= 40).astype(np.float32)
    weak = w == 0
    for sg in (1.2, 4.0):
        ws = cv2.GaussianBlur(w, (0, 0), sg); col = cv2.GaussianBlur(a[..., :3] * w[..., None], (0, 0), sg) / np.maximum(ws, 1e-6)[..., None]
        fill = weak & (ws > 1e-3); a[fill, :3] = col[fill]; weak &= ~fill
    a[weak, :3] = 0
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")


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
                   joints={"armR": JOINTS["L"], "armL": JOINTS["R"]}, blinkAt=BLINK_AT),
              open(ROLES, "w", encoding="utf8"), indent=1)
    print("saved", OUT, f"{os.path.getsize(OUT)/1e6:.1f} MB", f"canvas {W}x{H}")


if __name__ == "__main__":
    main()

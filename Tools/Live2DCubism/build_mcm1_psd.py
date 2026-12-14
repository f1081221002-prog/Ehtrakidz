"""
Merakit PSD khusus Cubism/PSD2Live untuk karakter "MCM#1" (Assets/Design/Live2D/MCM#1/MCM#1.psd): anak laki-laki berseragam SD,
tampak 3/4. Standar sama dengan Used#4/#7:
 - Layer dibaca langsung dari PSD user (TIDAK diubah) dan di-cache di Tools/Live2DCubism/work/mcm1.
 - Di PSD ini akhiran _L = layar KIRI = karakter kanan ("-r"). Bagian kepala = `facedetail`.
 - Mata: kedip bergambar (fungsi sama dengan Used#4).
 - Mulut: PSD tidak punya gambar tertutup (acuan "tertutup" masih terbuka) -> mulut tertutup disusun: bibir bawah asli dinaikkan
   sampai menyentuh garis atas; susunan bibir bawah -> rongga -> gigi rata -> bibir atas; rongga mengikuti gambar terbuka artist.
 - Leher: kulit leher di lapis Clothes digabung dengan Neck menjadi SATU lapis lentur; kerah tetap di depan.
 - Lengan layar kiri di depan badan (bersendi, gestur kecil); lengan layar kanan di belakang badan (hanya goyang halus).
Hasil: out/MCM1_Cubism.psd dan out/MCM1_roles.json.
"""
import json, os
import cv2
import numpy as np
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

import neck_blend

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Design", "Live2D", "MCM#1", "MCM#1.psd")
WORK = os.path.join(ROOT, "Tools", "Live2DCubism", "work", "mcm1")
OUT = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "MCM1_Cubism.psd")
ROLES = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "MCM1_roles.json")

CX, CY, CW, CH = 49, -60, 2702, 5400               # kotak sama dengan Used#4/#7: tinggi anak tetap sebanding dengan karakter lain
SCALE = float(os.environ.get("L2D_SCALE", "0.55"))
W, H = round(CW * SCALE), round(CH * SCALE)
LID_LUM = 110.0                                    # goresan kelopak (tinta gelap)

# mulut (px PSD). Garis atas dibaca dari gambar; GAP = tinggi celah pada gambar bawaan; DEPTH = bentuk gambar terbuka artist
MOUTH_X = (1530.0, 1646.0)
MOUTH_GAP = ((1530, 0), (1545, 2), (1560, 9), (1575, 15), (1590, 18.5), (1605, 18.5), (1618, 16), (1630, 9), (1642, 0))
MOUTH_DEPTH = ((1536, 0.5), (1546, 6), (1556, 13), (1566, 19), (1576, 23.5), (1588, 27), (1600, 29), (1612, 28.5), (1622, 25), (1630, 19), (1636, 12), (1643, 0.5))
MOUTH_EDGE = (82.0, 34.0, 30.0); MOUTH_EDGE_W = 2.4
TEETH_X = (1560.0, 1626.0)
# leher
NECK_BOX = (1250, 1400, 1620, 1760)
JAW_X = (1298, 1572)
SKIN_WIN = (1250, 1470, 1580, 1742)                # jendela pencarian kulit leher pada Clothes
FACE_SMUDGE = (1722, 1160, 1782, 1280)             # noda tinta pada Face di tepi mata kanan-layar (terlihat saat berkedip)
FACE_GLINT = (1548, 1486, 1612, 1508)              # kilap bibir tergambar pada Face
JAW_LEFT = ((1270, 1420), (1280, 1431), (1290, 1450), (1305, 1473), (1320, 1498), (1334, 1517))   # tepi bawah rahang kiri
OUTLINE_L = ((1293, 1466), (1295.5, 1478), (1297, 1495), (1297.5, 1515), (1297, 1535), (1296, 1555), (1295, 1575), (1294, 1595), (1294, 1615), (1296, 1635))   # (x, y) hampir lurus, sedikit cekung
OUTLINE_INK = (58, 30, 27)
OUTLINE_R = ((1550, 1535), (1551.5, 1570), (1553, 1592), (1553.5, 1606), (1554, 1620), (1553, 1636), (1550.5, 1652), (1546.5, 1670), (1540.5, 1692), (1533.5, 1712), (1527, 1728))
NECK_TICK = ((1540, 1590), (1580, 1590), (1580, 1610), (1566, 1617), (1558, 1621), (1552, 1623), (1545, 1627), (1540, 1627))   # taji cokelat + ujung runcing kerah kanan
IRIS_DISC = {"L": (1454.5, 1268.0, 40.0, 40.0), "R": (1695.0, 1271.0, 31.5, 37.5)}   # (cx, cy, rx, ry) bulatan iris utuh
LOWER_INK = (92, 50, 42)
LOWER_W = 4.4
LOWER_FADE = {"R": 2.0}    # mata kanan-layar: garis kelopak bawah diteruskan sampai menyatu dengan ujung luar bulu mata atas (tak terputus di sudut)
LOWER_IN = 2.0                                        # px di atas tepi bawah goresan asli
IRIS_TOP_N = {"L": 2.1, "R": 2.15}                         # kepenuhan paruh atas iris (2 = elips)
IRIS_DARK = (22, 17, 17)
# kerah bagian belakang (di balik leher): terlihat saat leher bergeser, supaya tak ada lubang di antara leher dan kerah
BACK_L = ((1283, 1560), (1291, 1553), (1304, 1553), (1320, 1559), (1340, 1571), (1360, 1588), (1378, 1607), (1384, 1645), (1330, 1640), (1288, 1595))
BACK_R = ((1562, 1632), (1551, 1627), (1536, 1630), (1520, 1638), (1504, 1650), (1490, 1665), (1478, 1680), (1478, 1700), (1520, 1728), (1548, 1700), (1562, 1660))
BACK_BRIDGE = 21                                      # celah antara leher & kerah selebar ini diisi kerah juga saat diam
NUB = ((1277, 1530), (1312, 1530), (1312, 1563), (1296, 1561), (1291, 1557), (1286, 1555.5), (1282, 1557), (1277, 1558))
TIP_EDGE = ((1280.5, 1558.5), (1285.5, 1556.3), (1290.5, 1557.3), (1293.5, 1560.5))   # tepi atas ujung kerah depan
TIP_BODY = ((1292, 1564), (1287, 1564), (1282, 1562))                          # + TIP_EDGE = bidang ujung kerah yang harus utuh
TIP_WHITE = (227, 226, 232)
BACK_TIP = ((1281, 1566), (1281, 1550), (1302, 1548), (1302, 1568), (1290, 1570))
STRIP_W = 8.0                                        # lebar pinggiran kerah di sisi leher yang pindah ke balik leher
STRIP_L_END = 1586                                   # sampai baris ini (kiri / kanan)
STRIP_R_END = 1646
# daerah kerah depan yang dibuang (menjorok melewati garis hitam kerah) dan garis penutup ujungnya
CUT_L = ((1274, 1525), (1330, 1525), (1330, 1613), (1320, 1606), (1308, 1597.5), (1300.5, 1590), (1295.5, 1579), (1291.5, 1569), (1287, 1562.5), (1282, 1559), (1277, 1558), (1274, 1550))
CUT_R = ((1480, 1585), (1600, 1585), (1600, 1646), (1576, 1639), (1568, 1630.5), (1561, 1625.5), (1555, 1626.5), (1550.5, 1632.5), (1546.5, 1642), (1543, 1653), (1500, 1653), (1480, 1640))
TOP_L = ((1278.5, 1559.5), (1282, 1560), (1286, 1562.8), (1290.3, 1568.5), (1293.4, 1577), (1296.5, 1586), (1301, 1593.5), (1306.5, 1598.5), (1313, 1603))
TOP_R = ((1546.5, 1645), (1549.5, 1635), (1554.5, 1627.5), (1559.5, 1626), (1564, 1628.5))
TOP_W = 2.4
TOP_L_W = 4.0
TIP_FILL = ((1306, 1603), (1292, 1597), (1280, 1584), (1272.5, 1570), (1274.5, 1563))   # + TOP_L = bidang ujung kerah
BACK_TOP = 7                                          # jumlah titik pertama yang membentuk tepi atas (diberi garis)
BACK_INK = (40, 30, 34)
JAW_TICK = ((1536, 1599), (1546, 1600), (1550, 1600.5), (1556, 1600.5), (1570, 1601.5), (1585, 1601))           # tepi bawah rahang yang mulus (x, y)
NECK_STRIP = ((1292, 1561), (1299, 1561), (1299, 1580), (1295, 1578), (1293, 1570))
TIP_CUT = 2.0                                        # px di kiri garis tepi leher tempat ujung kerah dipangkas
COLLAR_ROW = 1566                                    # mulai baris ini garis gelap netral = garis kerah
NECK_LEFT = ((1303, 1500), (1296, 1540), (1296, 1565), (1302, 1595), (1318, 1625), (1345, 1660))   # (x, y) batas kiri perpanjangan leher
NECK_EDGE = ((1303, 1488), (1303, 1546), (1290, 1546), (1286, 1542), (1290, 1522), (1292, 1496))
# sendi lengan: bahu, siku, pergelangan, ujung jari (px PSD), tekukan siku terbesar (derajat)
JOINTS = {"L": [905, 2280, 872, 2745, 935, 3245, 1090, 3780, 28], "R": [1930, 2300, 1960, 2700, 2060, 3260, 2110, 3770, 6]}
ARM_EXT = 150                                      # perpanjangan lengan atas ke balik lengan baju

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


# ----------------------------------------------------------------------------------------------- mata
def dark_only(a, hi, soft):
    """Sisakan tinta saja: goresan putih/krem sisa pemotongan (garis putih di sekitar mata saat bergerak) dibuang."""
    a = a.copy(); a[..., 3] *= np.clip((hi - lum(a)) / soft, 0, 1); return a


# Bentuk mata diambil dari gambar asli (koordinat PSD). Bukaan mata = antara lengkung ATAS (tepi bawah kelopak) dan lengkung
# BAWAH (garis kelopak bawah) yang bertemu di kedua sudut. Putih mata, kelopak, dan kedip memakai lengkung yang SAMA, sehingga
# tak ada putih di luar kelopak, tambalan yang beda warna saat iris bergeser, atau serpihan di tahap kedip.
EYE_GEO = {
    "L": {"top": ((1380, 1262.5), (1390, 1257), (1400, 1253), (1410, 1250.5), (1420, 1249), (1432, 1247), (1445, 1246), (1460, 1246), (1475, 1248), (1490, 1253), (1500, 1258.5), (1508, 1264), (1514, 1272)),
          "low": ((1380, 1262.5), (1384, 1271), (1388, 1279), (1395, 1288), (1405, 1294.5), (1417, 1300), (1430, 1304), (1445, 1306), (1465, 1306), (1480, 1304.5), (1495, 1300), (1506, 1293), (1511.5, 1285), (1513.5, 1277), (1514, 1272)),
          "lid": ((1353.5, 1256.5), (1365, 1252), (1380, 1247), (1395, 1241), (1410, 1236), (1425, 1233.5), (1440, 1232), (1455, 1232.5), (1470, 1234.5), (1485, 1239), (1495, 1244), (1505, 1251), (1515, 1261), (1525.5, 1276.5)),
          "tail": ((1520, 1274),), "wedge": ((1370, 1263), (1360, 1260.5)), "line": (1396, 1497)},
    "R": {"top": ((1657, 1277), (1660, 1272), (1665, 1266), (1672, 1259), (1681, 1253), (1691, 1249), (1701, 1247), (1711, 1246.5), (1722, 1248), (1735, 1250.5), (1743, 1253.5), (1750, 1258)),
          "low": ((1657, 1277), (1657.5, 1284), (1659, 1292), (1662, 1298), (1667, 1302.5), (1672, 1305.5), (1680, 1308), (1690, 1309), (1705, 1308.5), (1715, 1307), (1725, 1303.5), (1733, 1297), (1740, 1288), (1745, 1277), (1748, 1267), (1750, 1258)),
          "lid": ((1649.5, 1279.5), (1655, 1270), (1663, 1259), (1672, 1250), (1682, 1243), (1694, 1237.5), (1706, 1235), (1718, 1234.5), (1730, 1235.5), (1741, 1238.5), (1752, 1245), (1760, 1250.5), (1766.5, 1255.5)),
          "tail": ((1762, 1259.5),), "wedge": (), "line": (1668, 1750)},
}
LID_CLOSED = {   # tepi bawah bulu mata tertutup (gambar artist), sepanjang bulu mata
    "L": ((1353, 1272), (1369, 1278), (1387, 1291), (1405, 1296), (1423, 1299), (1447, 1302), (1470, 1299.5), (1489, 1294), (1501, 1290), (1514, 1288), (1527, 1287.5)),
    "R": ((1649, 1286), (1659, 1289), (1671, 1293.5), (1689, 1298), (1705, 1300.5), (1718, 1300), (1730, 1296), (1741, 1290), (1750, 1283.5), (1760, 1276), (1767, 1272))}
LID_OPEN_ENDS = {   # tepi bawah kelopak terbuka DI LUAR bukaan mata: (sisi sudut dalam, sisi sudut luar)
    "L": (((1353, 1257), (1360, 1260.5), (1370, 1262)), ((1520, 1274.5), (1527, 1277.5))),
    "R": (((1649, 1279.5),), ((1762, 1259), (1767, 1256)))}
SCLERA = (247, 240, 234); SCLERA_SHADE = (195, 183, 183); SCLERA_CORNER = (234, 222, 216)
LID_TOP_INK = (24, 8, 6); LID_LOW_INK = (60, 29, 23)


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
    t = np.clip((d - 11.0) / 4.0, 0, 1); t = (t * t * (3 - 2 * t))[..., None]
    rgb = np.array(SCLERA_SHADE, np.float32) * (1 - t) + np.array(SCLERA, np.float32) * t
    c = (np.clip(1.0 - np.minimum(cols - xa, xb - cols) / 22.0, 0, 1)[None, :] * np.ones((h, 1)))[..., None] * t
    rgb = rgb * (1 - c) + np.array(SCLERA_CORNER, np.float32) * c
    return crop_visible(np.dstack([rgb, al * 255.0]), x0, y0)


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


def lash_patch(res, side, lower=False):
    """Sudut bulu mata hasil edit manual pengguna (overrides/mcm1/Lash_Patch_<sisi>.png = piksel editan, _mask.png = daerah yang diedit,
    .json = posisi kanvas). Di daerah itu bulu mata ATAS diganti piksel editan (termasuk bagian yang dihapus pengguna) dan garis bulu mata
    BAWAH dikosongkan, sehingga gabungan keduanya sama dengan gambar yang disetujui pengguna."""
    f = os.path.join(os.path.dirname(os.path.abspath(__file__)), "overrides", "mcm1", f"Lash_Patch_{side}")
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
    ln = np.zeros((h * k, w * k), np.uint8)
    cv2.polylines(ln, [np.stack([(xs - x) * k, (ys - y) * k], 1).astype(np.int32)], False, 255, int(LOWER_W * k), cv2.LINE_AA)
    cov = cv2.resize(ln, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
    cov *= (np.clip((cols - la) / 12.0, 0, 1) * np.clip((lb - cols) / LOWER_FADE.get(side, 8.0), 0, 1))[None, :] * 0.9
    base = np.dstack([np.broadcast_to(np.array(LOWER_INK, np.float32), (h, w, 3)), cov * 255.0])
    out = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8), "RGBA"); out.alpha_composite(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"))
    return crop_visible(np.array(out).astype(np.float32), x, y)


# ---- kedip bergambar: tiap tahap = "kulit kelopak" (piksel Face asli, menutupi bola mata di atas garis kelopak) + bulu mata yang
# diturunkan per kolom (di resolusi penuh, tajam). Putih mata & iris tak diubah bentuknya. Tahap terakhir = gambar mata tertutup artist.
BLINK_AT = [0.2, 0.42, 0.64, 0.83, 1.0]
LID_THICK = 12.0                                     # tebal bulan sabit bulu mata saat hampir tertutup
BLINK_SHADE = 0.45                                   # pekat bayangan kelopak pada tahap kedip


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
    skin = Image.fromarray(face.astype(np.uint8), "RGBA"); skin.alpha_composite(Image.fromarray(closed.astype(np.uint8), "RGBA"))
    skin = np.array(skin).astype(np.float32)
    if c >= 1.0:
        cover = np.maximum(cover, (closed[..., 3] > 3).astype(np.float32))
    cover = cv2.dilate(cover, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (11, 11)))
    over = shade = under = None
    if c < 1.0:
        skin = face.copy()
        base = np.clip(skin[..., :3], 0, 255).astype(np.uint8); smooth = cv2.medianBlur(base, 41).astype(np.float32)
        blot = ((np.abs(lum(skin) - lum(smooth)) > 3.5) & (lum(skin) > 165) & (cv2.erode((lum(skin) > 150).astype(np.uint8), np.ones((15, 15), np.uint8)) > 0))
        blot = cv2.dilate(blot.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
        blot &= cv2.erode((cover > 0).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
        flat = cv2.inpaint(base, blot.astype(np.uint8), 9, cv2.INPAINT_TELEA).astype(np.float32)
        skin[..., :3] = np.where(blot[..., None], flat, skin[..., :3])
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
            cov *= (np.clip((cols - la) / 12.0, 0, 1) * np.clip((lb - cols) / LOWER_FADE.get(side, 8.0), 0, 1))[None, :] * 0.9
            under = np.dstack([np.broadcast_to(np.array(LOWER_INK, np.float32), (h, w, 3)), cov * 255.0])
    if 0.8 <= c < 1.0:
        cl = spline(LID_CLOSED[side]); la_, lb_ = cl[0, 0], cl[-1, 0]; xs = np.linspace(la_ + 1, lb_ - 1, 160)
        yl_ = np.interp(xs, cols, upper); u_ = (xs - 0.5 * (la_ + lb_)) / (0.5 * (lb_ - la_))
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
    if over is not None:
        crease = grid(*eye_crease(side)); crease[..., 3] *= patch[..., 3] / 255.0
        out.alpha_composite(Image.fromarray(np.clip(crease, 0, 255).astype(np.uint8), "RGBA"))
        out.alpha_composite(Image.fromarray(np.clip(over, 0, 255).astype(np.uint8), "RGBA"))
    return crop_visible(np.array(out).astype(np.float32), x0, y0)


def column_curve(mask, y, pick):
    """Per kolom: baris (koordinat PSD) hasil pick(baris-baris True); kolom kosong diinterpolasi, lalu dihaluskan."""
    w = mask.shape[1]; v = np.full(w, np.nan)
    for c in range(w):
        r = np.where(mask[:, c])[0]
        if len(r): v[c] = y + pick(r)
    idx = np.arange(w); good = ~np.isnan(v)
    v = np.interp(idx, idx[good], v[good])
    return cv2.GaussianBlur(v.astype(np.float32).reshape(1, -1), (0, 0), 1.5).ravel()


LIP_SAMPLE = 8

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


MOUTH_BOX = (1500, 1430, 1690, 1550)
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
    box = c[1476 - y:1496 - y, 1556 - x:1624 - x, :3].reshape(-1, 3)
    l = 0.3 * box[:, 0] + 0.59 * box[:, 1] + 0.11 * box[:, 2]
    dark = np.median(box[(l > 35) & (l < 80)], axis=0)
    tongue = np.median(box[(l > 105) & (l < 170) & (box[:, 0] > box[:, 1] + 35)], axis=0)
    return dark, tongue


def mouth_open():
    """Rongga mengikuti gambar terbuka artist (atas = garis bibir), warna rongga & lidah dari artist, garis tepi bawah tegas."""
    S_ = 4
    x0, x1 = int(MOUTH_X[0]) - 2, int(MOUTH_X[1]) + 3; y0, y1 = 1455, 1515
    xs = x0 + (np.arange((x1 - x0) * S_) + 0.5) / S_; ys = (y0 + (np.arange((y1 - y0) * S_) + 0.5) / S_)[:, None]
    mid = line_y(xs); d = curve_at(MOUTH_DEPTH, xs) * (xs > MOUTH_DEPTH[0][0]) * (xs < MOUTH_DEPTH[-1][0])
    top = mid - 0.5; bottom = mid + d
    cover = np.clip((ys - top[None, :]) * S_ / 2, 0, 1) * np.clip((bottom[None, :] - ys) * S_ / 2, 0, 1) * (d > 0.4)[None, :]
    t = np.clip((ys - mid[None, :]) / np.maximum(d[None, :], 1e-3), 0, 1)
    dark, tongue = _palette()
    u = np.clip((xs - 1593.0) / 38.0, -1.6, 1.6)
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
    x0, x1 = int(TEETH_X[0]), int(TEETH_X[1]); y0, y1 = 1445, 1495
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
    box = c[1464 - oy:1476 - oy, 1570 - ox:1620 - ox, :3].reshape(-1, 3); l = 0.3 * box[:, 0] + 0.59 * box[:, 1] + 0.11 * box[:, 2]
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
def face_clean():
    """Face tanpa noda tinta di tepi mata kanan-layar (tertutup mata saat diam, tetapi tampak saat berkedip). Kulit bersihnya diambil
    dari gambar kepala bermata tertutup buatan artist (sejajar dengan Face); garis tepi wajah tetap milik Face."""
    img, x, y = L("Face"); a = np.array(img).astype(np.float32)
    x0, y0, x1, y1 = FACE_SMUDGE
    x1 = min(x1, x + a.shape[1])
    clean = on_grid(np.array(load("Head_Eyes_Closed_Artist")).astype(np.float32), lay["Head_Eyes_Closed_Artist"]["x"], lay["Head_Eyes_Closed_Artist"]["y"], x1 - x0, y1 - y0, x0, y0)
    sub = a[y0 - y:y1 - y, x0 - x:x1 - x]
    edge = np.array([np.where(sub[r, :, 3] > 200)[0].max() + x0 for r in range(y1 - y0)], np.float32)
    edge = cv2.GaussianBlur(edge.reshape(-1, 1), (0, 0), 3).ravel()
    cols = np.arange(x0, x1)[None, :]; rows = np.arange(y0, y1)[:, None]
    w = np.clip((cols - x0) / 10.0, 0, 1) * np.clip((rows - y0) / 8.0, 0, 1) * np.clip((y1 - rows) / 8.0, 0, 1)
    inner = (cols < edge[:, None] - 12.0) & (lum(clean) < 150)                          # goresan gambar artist di tengah kulit tidak dibawa
    w = (w * (sub[..., 3] > 4) * (clean[..., 3] > 200) * ~inner)[..., None]
    sub[..., :3] = sub[..., :3] * (1 - w) + clean[..., :3] * w
    # kilap bibir yang tergambar di Face: bibir bawah kini lebih tinggi saat tertutup, kalau tidak dibuang tampak dua kilap
    hx0, hy0, hx1, hy1 = FACE_GLINT
    lip = a[hy0 - y:hy1 - y, hx0 - x:hx1 - x]
    glint = cv2.dilate((lum(lip) > cv2.medianBlur(np.clip(lum(lip), 0, 255).astype(np.uint8), 21).astype(np.float32) + 4.0).astype(np.uint8), np.ones((5, 5), np.uint8))
    lip[..., :3] = cv2.inpaint(lip[..., :3].astype(np.uint8), glint, 5, cv2.INPAINT_TELEA).astype(np.float32)
    a = brow_refill(a, x, y)
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"), x, y


def below_left_jaw(x, y, w, h):
    """1 = di bawah garis rahang kiri (potongan leher / garis lepas yang tergambar pada Face) untuk kisi (x,y,w,h)."""
    xs = np.arange(x, x + w); rows = np.arange(y, y + h)[:, None]
    edge = np.interp(xs, [p[0] for p in JAW_LEFT], [p[1] for p in JAW_LEFT])
    return np.clip(rows - edge[None, :], 0, 1) * ((xs >= JAW_LEFT[0][0] - 40) & (xs <= JAW_LEFT[-1][0]))[None, :]


def face_head():
    """face_clean tanpa potongan leher di bawah rahang kiri (potongan itu milik lapis leher)."""
    img, x, y = face_clean(); a = np.array(img).astype(np.float32)
    a[..., 3] *= 1.0 - below_left_jaw(x, y, img.width, img.height)
    xs = np.arange(x, x + img.width); rows = np.arange(y, y + img.height)[:, None]       # tonjolan kecil di bawah dagu (jadi "tetesan" saat menoleh)
    edge = np.interp(xs, [p[0] for p in JAW_TICK], [p[1] for p in JAW_TICK])
    a[..., 3] *= 1.0 - np.clip(rows - edge[None, :], 0, 1) * ((xs >= JAW_TICK[0][0]) & (xs <= JAW_TICK[-1][0]) & (rows < 1630))
    return crop_visible(a, x, y)


def skin_mask():
    """Kulit leher (beserta garis tepinya yang kecokelatan) pada lapis Clothes, dalam jendela SKIN_WIN -> mask 0..1."""
    x0, y0, x1, y1 = SKIN_WIN
    a = on_grid(np.array(load("Clothes")).astype(np.float32), lay["Clothes"]["x"], lay["Clothes"]["y"], x1 - x0, y1 - y0, x0, y0)
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    skin = ((r - b > 18) & (lum(a) > 105) & (al > 128)).astype(np.uint8)
    skin = cv2.morphologyEx(skin, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    n, lab, st, _ = cv2.connectedComponentsWithStats(skin, 8)
    skin = (lab == 1 + int(np.argmax(st[1:, 4]))).astype(np.uint8)
    skin = cv2.morphologyEx(skin, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7)))
    cnt, _ = cv2.findContours(skin, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE); cv2.drawContours(skin, cnt, -1, 1, -1)
    brown = ((r - b > 14) & (al > 40)).astype(np.uint8)                                   # garis tepi leher (cokelat), bukan garis kerah (hitam netral)
    grow = skin.copy()
    for _ in range(5): grow = np.maximum(grow, cv2.dilate(grow, np.ones((3, 3), np.uint8)) & brown)
    soft_edge = cv2.dilate(grow, np.ones((3, 3), np.uint8)) & ((al > 4) & (al < 235)).astype(np.uint8)   # anti-alias tepi luar leher
    out = np.maximum(grow, soft_edge).astype(np.float32)
    # garis tepi leher kiri + serpihan kulit di atas sudut kerah (tertinggal di baju bila tidak dipaksa ikut)
    edge = np.zeros_like(skin); cv2.fillPoly(edge, [np.array([(px - x0, py - y0) for px, py in NECK_EDGE], np.int32)], 1)
    out[(edge > 0) & (al > 4) & (lum(a) < 150)] = 1.0                    # hanya garisnya yang ikut leher
    # garis kerah (hitam netral) beserta anti-aliasnya tetap milik baju: kalau ikut leher, muncul garis kedua saat kepala miring
    black = ((lum(a) < 70) & (r - b < 25) & (al > 128)).astype(np.uint8); black[:COLLAR_ROW - y0] = 0
    out[(cv2.dilate(black, np.ones((7, 7), np.uint8)) > 0) & (lum(a) < 190)] = 0.0
    return out


def clothes_front():
    """Baju tanpa kulit leher (kulit itu pindah ke lapis leher); kerah & garisnya tetap di depan leher."""
    img, x, y = L("Clothes"); a = np.array(img).astype(np.float32)
    m = on_grid(cv2.GaussianBlur(skin_mask(), (0, 0), 0.6), SKIN_WIN[0], SKIN_WIN[1], img.width, img.height, x, y)
    a[..., 3] *= 1.0 - np.clip(m * 1.15, 0, 1)
    edge = np.zeros(a.shape[:2], np.uint8); cv2.fillPoly(edge, [np.array([(px - x, py - y) for px, py in NECK_EDGE], np.int32)], 1)
    a[..., 3][(edge > 0) & ((lum(a) < 150) | (a[..., 0] - a[..., 2] > 8))] = 0      # serpihan pucat garis leher di sudut kerah dibuang
    curl = np.zeros(a.shape[:2], np.uint8); curl[1558 - y:1592 - y, 1290 - x:1301 - x] = 1
    a[..., 3][(curl > 0) & (a[..., 0] - a[..., 2] > 8)] = 0          # sisa garis leher di balik gulungan kerah (diisi kerah belakang)
    # ujung kerah: segala yang menjorok melewati garis hitam kerah (bintik, taji, runcingan) dibuang, lalu ujungnya ditutup garis
    # utuh -> kerah depan tak pernah memotong / membelah garis leher
    k = 4; H_, W_ = a.shape[:2]
    def poly(pts): return np.array([((px - x) * k, (py - y) * k) for px, py in pts], np.int32)
    def small(m_): return cv2.resize(m_, (W_, H_), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
    m_ = np.zeros((H_ * k, W_ * k), np.uint8)
    for pts in (CUT_L, CUT_R): cv2.fillPoly(m_, [poly(pts)], 255)
    a[..., 3] *= 1.0 - small(m_)
    m_ = np.zeros((H_ * k, W_ * k), np.uint8); cv2.fillPoly(m_, [poly(spline(TOP_L).tolist() + list(TIP_FILL))], 255)
    area = small(m_)                                                  # bidang ujung kerah: padat sampai tepat di garis tepinya
    paint = (area * ((a[..., 3] < 250) | (lum(a) < 219)))[..., None]
    a[..., :3] = a[..., :3] * (1 - paint) + np.array(TIP_WHITE, np.float32) * paint
    a[..., 3] = np.maximum(a[..., 3], area * 255.0)
    m_ = np.zeros((H_ * k, W_ * k), np.uint8)
    for pts, wd in ((TOP_L, TOP_L_W), (TOP_R, TOP_W)): cv2.polylines(m_, [poly(spline(pts).tolist())], False, 255, int(wd * k), cv2.LINE_AA)
    cov = small(m_)
    na = cov + a[..., 3] / 255.0 * (1 - cov)
    a[..., :3] = (np.array(BACK_INK, np.float32) * cov[..., None] + a[..., :3] * (a[..., 3] / 255.0 * (1 - cov))[..., None]) / np.maximum(na, 1e-4)[..., None]
    a[..., 3] = na * 255.0
    x0, y0, x1, y1 = SKIN_WIN
    n_, lab, st, _ = cv2.connectedComponentsWithStats((a[..., 3] > 12).astype(np.uint8), 8)
    crumb = np.isin(lab, [i for i in range(1, n_) if st[i, 4] < 400 and x0 - x <= st[i, 0] <= x1 - x and y0 - y <= st[i, 1] <= y1 - y])
    a[..., 3][crumb] = 0
    return crop_visible(a, x, y)


def neck_skin():
    """Kulit leher dari Clothes sebagai lapis tersendiri, diteruskan 8 px ke balik kerah."""
    x0, y0, x1, y1 = SKIN_WIN
    a = on_grid(np.array(load("Clothes")).astype(np.float32), lay["Clothes"]["x"], lay["Clothes"]["y"], x1 - x0, y1 - y0, x0, y0)
    m = skin_mask()
    under_collar = cv2.dilate(m.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (17, 17)))
    clothes_front_a = a[..., 3] * (1.0 - np.clip(cv2.GaussianBlur(m, (0, 0), 0.6) * 1.15, 0, 1))
    ext = (under_collar > 0) & (((m < 0.5) & (clothes_front_a > 245)) | ((lum(a) < 175) & (clothes_front_a > 128)))   # yang saat diam tertutup kerah (termasuk bayang garis kerah)
    # ... dan tidak melewati garis tepi leher kiri: di luar garis itu kerah terlalu tipis, perpanjangannya tersingkap saat kepala miring
    ext &= np.arange(x0, x1)[None, :] >= np.interp(np.arange(y0, y1), [p[1] for p in NECK_LEFT], [p[0] for p in NECK_LEFT])[:, None]
    core = cv2.erode((m > 0.5).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9))) & (lum(a) > 150).astype(np.uint8)
    rgb = cv2.inpaint(a[..., :3].astype(np.uint8), 1 - core, 7, cv2.INPAINT_TELEA).astype(np.float32)   # hanya dari kulit bagian dalam (tanpa garis)
    out = a.copy(); out[..., :3] = np.where(ext[..., None], rgb, a[..., :3]); out[..., 3] = np.where(ext, 255.0, a[..., 3] * m)
    solid = (out[..., 3] > 245).astype(np.uint8)                                          # celah putus-putus antara kulit dan perpanjangannya ditutup
    gap = (cv2.morphologyEx(solid, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9))) > 0) & (solid == 0) & (under_collar > 0)
    out[..., :3] = np.where(gap[..., None], rgb, out[..., :3]); out[..., 3] = np.where(gap, 255.0, out[..., 3])
    left = np.interp(np.arange(y0, y1), [p[1] for p in NECK_LEFT], [p[0] for p in NECK_LEFT])[:, None]
    out[..., 3][(np.arange(x0, x1)[None, :] < left - 5) & (np.arange(y0, y1)[:, None] >= 1538)] = 0    # tonjolan di sudut kerah kiri
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA"), x0, y0


def jaw_curve():
    img, x, y = L("Face")
    cols, j = neck_blend.jaw_from_alpha(img, x, y, JAW_X[0], JAW_X[1])
    pad = np.pad(j, 10, mode="edge")
    j = np.array([np.median(pad[i:i + 21]) for i in range(len(j))], np.float32)
    return cols, cv2.GaussianBlur(j.reshape(1, -1), (0, 0), 2).ravel()


def neck_body():
    """Leher satu lapis (Neck + kulit leher dari baju), tanpa salinan garis rahang, diteruskan ke balik wajah."""
    cols, jaw = jaw_curve()
    out = neck_blend.make_neck(NECK_BOX, L("Face"), [L("Neck"), neck_skin()], cols, jaw, face_in_neck=False, extend=150)[0]
    n = np.array(out).astype(np.float32)
    f, fx, fy = face_clean()
    tab = on_grid(np.array(f).astype(np.float32), fx, fy, out.width, out.height, NECK_BOX[0], NECK_BOX[1])
    tab[..., 3] *= below_left_jaw(NECK_BOX[0], NECK_BOX[1], out.width, out.height) * (np.arange(out.width)[None, :] + NECK_BOX[0] < 1312) * (np.arange(out.height)[:, None] + NECK_BOX[1] < 1500)
    base = Image.fromarray(np.clip(tab, 0, 255).astype(np.uint8), "RGBA"); base.alpha_composite(Image.fromarray(np.clip(n, 0, 255).astype(np.uint8), "RGBA"))
    b_ = np.array(base).astype(np.float32)
    solid = (b_[..., 3] > 245).astype(np.uint8)                                            # celah tipis di dalam leher ditutup
    hole = cv2.morphologyEx(solid, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (11, 11))) & (1 - solid)
    fill = cv2.inpaint(b_[..., :3].astype(np.uint8), 1 - solid, 4, cv2.INPAINT_TELEA).astype(np.float32)
    b_[..., :3] = np.where(hole[..., None] > 0, fill, b_[..., :3]); b_[..., 3] = np.where(hole > 0, 255.0, b_[..., 3])
    return crop_visible(right_outline(left_outline(b_)), NECK_BOX[0], NECK_BOX[1])


def edge_outline(b_, pts, side):
    """Garis tepi leher dibuat ulang mulus (sumbernya dua lapis yang selisih beberapa piksel -> bergerigi / bertaji saat leher miring).
    side: -1 = tepi kiri, +1 = tepi kanan."""
    h, w = b_.shape[:2]; X0, Y0 = NECK_BOX[0], NECK_BOX[1]
    ys = np.arange(h) + Y0; cols = np.arange(w)[None, :] + X0
    xe = cv2.GaussianBlur(np.interp(ys, [p[1] for p in pts], [p[0] for p in pts]).astype(np.float32).reshape(-1, 1), (0, 0), 3).ravel()[:, None]
    band = ((ys >= pts[0][1]) & (ys <= pts[-1][1]))[:, None]
    inward = (xe - cols) * side                                                             # >0 = ke arah dalam leher
    skin = (b_[..., 3] > 245) & (lum(b_) > 165)
    rgb = cv2.inpaint(b_[..., :3].astype(np.uint8), (~skin).astype(np.uint8), 5, cv2.INPAINT_TELEA).astype(np.float32)
    dark = lum(b_) < np.where(ys[:, None] >= 1515, 185 if side < 0 else 120, 120)
    inner = band & (ys[:, None] <= pts[-1][1] - 12) & (inward >= 0) & (inward < 11) & ((b_[..., 3] < 250) | dark)   # celah / serpihan gelap -> kulit
    b_[..., :3] = np.where(inner[..., None], rgb, b_[..., :3]); b_[..., 3] = np.where(inner, 255.0, b_[..., 3])
    b_[..., 3] *= np.where(band, np.clip(inward + 2.5, 0, 1), 1.0)
    k = 4; line = np.zeros((h * k, w * k), np.uint8)
    poly = np.array([[(xe[r, 0] - X0) * k, r * k] for r in range(h) if band[r, 0]], np.int32)
    cv2.polylines(line, [poly], False, 255, int(4.0 * k), cv2.LINE_AA)
    cov = cv2.resize(line, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
    cov *= (np.clip((ys - pts[0][1]) / 12.0, 0, 1) * np.clip((pts[-1][1] - ys) / 10.0, 0, 1))[:, None]
    na = cov + b_[..., 3] / 255.0 * (1 - cov)
    b_[..., :3] = (np.array(OUTLINE_INK, np.float32) * cov[..., None] + b_[..., :3] * (b_[..., 3] / 255.0 * (1 - cov))[..., None]) / np.maximum(na, 1e-4)[..., None]
    b_[..., 3] = na * 255.0
    return b_


def left_outline(b_): return edge_outline(b_, OUTLINE_L, -1)


def right_outline(b_): return edge_outline(b_, OUTLINE_R, 1)


def collar_back():
    """Isian kerah di belakang leher, dua sisi. Hanya pada daerah yang saat diam tertutup leher/baju, jadi tampilan diam tak berubah."""
    x0, y0, x1, y1 = 1270, 1520, 1590, 1750; w, h = x1 - x0, y1 - y0; k = 4
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for pts, c_top, c_low in ((BACK_L, (226, 224, 231), (192, 184, 198)), (BACK_R, (178, 162, 176), (146, 126, 142))):
        P = np.array([((px - x0) * k, (py - y0) * k) for px, py in pts], np.int32)
        m = np.zeros((h * k, w * k), np.uint8); cv2.fillPoly(m, [P], 255, cv2.LINE_AA)
        al = cv2.resize(m, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32)
        ln = np.zeros_like(m); cv2.polylines(ln, [P[:BACK_TOP]], False, 255, int(3.6 * k), cv2.LINE_AA)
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
    cv2.fillPoly(solid, [np.array([(px - x0, py - y0) for px, py in BACK_TIP], np.int32)], 1)      # ujung kerah tampak juga saat diam
    a[..., 3] *= cv2.GaussianBlur(solid.astype(np.float32), (0, 0), 0.7)
    return crop_visible(a, x0, y0)


def clothes_layer():
    """clothes_front, dilubangi tepat di tempat lengan atas layar kiri menimpanya pada gambar asli (lengan kini di balik baju: tanpa
    lubang ini tepi bawah lengan baju tampak bergerigi)."""
    img, x, y = clothes_front(); a = np.array(img).astype(np.float32)
    arm, ax, ay = L("Arm_Upper_L")
    cover = on_grid(np.array(arm)[..., 3].astype(np.float32), ax, ay, img.width, img.height, x, y) / 255.0
    a[..., 3] *= 1.0 - cover
    return crop_visible(a, x, y)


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


def defringe(a, thr=70.0):
    """Tepi lapis rambut: piksel setengah transparan dan lingkar tepi yang TERANG (halo sisa upscale AI) diwarnai ulang gelap dari
    piksel pekat gelap terdekat (sama dengan MCF#2)."""
    a = a.copy(); al = a[..., 3]; L_ = lum(a)
    opaque = al > 200
    dist = cv2.distanceTransform(np.pad(opaque.astype(np.uint8), 2), cv2.DIST_L2, 3)[2:-2, 2:-2]
    w = (opaque & (L_ < thr)).astype(np.float32)
    ref = np.zeros(a.shape[:2] + (3,), np.float32); have = np.zeros(a.shape[:2], bool)
    for sg in (1.5, 4.0, 10.0, 24.0):
        ws = cv2.GaussianBlur(w, (0, 0), sg); col = cv2.GaussianBlur(a[..., :3] * w[..., None], (0, 0), sg) / np.maximum(ws, 1e-6)[..., None]
        take = (ws > 1e-3) & ~have; ref[take] = col[take]; have |= take
    bad = have & (((al > 0) & (al <= 200) & (L_ > thr)) | (opaque & (dist <= 6.0) & (L_ > thr + 40.0)))
    a[..., :3] = np.where(bad[..., None], ref, a[..., :3])
    return a


def hair_side_front():
    """Hair_Side_L + Hair_Front DIJADIKAN SATU lapis: keduanya bergoyang, dan sebagai dua lapis sambungannya (potongan tegak di poni kiri)
    membuka saat bergerak. Celah tipis di garis potong ditutup."""
    (a_, ax, ay), (b_, bx, by) = L("Hair_Side_L"), L("Hair_Front")
    x0, y0 = min(ax, bx), min(ay, by); x1, y1 = max(ax + a_.width, bx + b_.width), max(ay + a_.height, by + b_.height)
    can = Image.new("RGBA", (x1 - x0, y1 - y0), (0, 0, 0, 0))
    for im, x, y in ((a_, ax, ay), (b_, bx, by)):
        t = Image.new("RGBA", can.size, (0, 0, 0, 0)); t.paste(im, (x - x0, y - y0)); can.alpha_composite(t)
    return cleaned(None, 0.004, 14, src=(can, x0, y0), close=7, drop_bright=175.0)


def cleaned(name, frac=0.004, near=14, src=None, close=0, debump=0, drop_bright=0.0):
    """Lapis rambut bersih: bercak setengah transparan yang kabur di tepi (tampak sebagai noda abu-abu di wajah/dahi) dibuang dengan
    mempertegas alpha, halo terang diwarnai ulang, lalu serpihan kecil yang terlepas dibuang."""
    img, x, y = src if src is not None else L(name)
    a = np.array(img).astype(np.float32)
    if drop_bright:     # bercak PEKAT berwarna kulit di dalam lapis rambut (sisa pemisahan di celah antar-helai) = bukan rambut -> dibuang.
        # Kalau dibiarkan, pewarnaan ulang tepi hanya menggelapkan sebagiannya dan batasnya jadi gerigi.
        a[..., 3] *= np.clip((drop_bright + 20.0 - lum(a)) / 20.0, 0, 1)
    a = keep_components(a, min_frac=frac, near=near)
    if close:           # celah sempit di dalam rambut (bekas garis potong antar-lapis) ditutup; warnanya diisi dari rambut pekat terdekat di bawah
        sol = (a[..., 3] > 150).astype(np.uint8)
        cl = cv2.morphologyEx(np.pad(sol, close), cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (close, close)))[close:-close, close:-close]
        a[..., 3] = np.maximum(a[..., 3], 160.0 * cl * (sol == 0))
    # tepi baru = kontur HALUS: topeng pekat dilunakkan lalu diambang (menghapus gerigi/takik bekas bercak), baru diberi anti-alias.
    # Mengambang alpha mentah per piksel meninggalkan tepi bertangga (TERUJI: terlihat di zoom 300%).
    solid = (a[..., 3] > 150).astype(np.float32)
    # tepi sumber di beberapa tempat berupa gradasi alpha yang BERBINTIK (kabur + derau): mengambangnya per piksel menghasilkan kontur bergerigi
    # yang tak hilang oleh penghalusan sesudahnya. Kontur diambil dari alpha KONTINU yang dihaluskan dulu; ujung helai tipis ditambahkan kembali.
    body = cv2.GaussianBlur(np.clip(a[..., 3] / 255.0, 0, 1), (0, 0), 1.8) > 0.5
    tips = (solid > 0) & ~(cv2.dilate(body.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0)
    nt, labt, stt, _ct = cv2.connectedComponentsWithStats(tips.astype(np.uint8), 8)       # serpihan kecil yang terlepas dari helai = bintik -> dibuang
    for kt in range(1, nt):
        if stt[kt, 4] < 40: tips[labt == kt] = False
    solid = (body | tips).astype(np.float32)
    if debump:          # tonjolan kecil di tepi helai (gerigi) dibuang; ujung helai yang tipis-panjang tetap (komponen sisa yang cukup besar)
        opened = cv2.morphologyEx(solid.astype(np.uint8), cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (debump, debump)))
        rest = ((solid > 0) & (opened == 0)).astype(np.uint8); n_, lab_, st_, _c = cv2.connectedComponentsWithStats(rest, 8)
        keep_ = np.zeros(rest.shape, bool)
        for k_ in range(1, n_):
            if st_[k_, 4] >= 6 * debump: keep_ |= lab_ == k_
        solid = ((opened > 0) | keep_).astype(np.float32)
    # dikerjakan di 4x resolusi: kontur di-ambang pada kisi halus lalu diperkecil (anti-alias sejati). Di 1x, bagian helai tipis yang
    # dipertahankan apa adanya meninggalkan tepi bertangga (bergerigi) di sepanjang helai.
    K = 4; big = np.clip(cv2.resize(solid, None, fx=K, fy=K, interpolation=cv2.INTER_CUBIC), 0, 1)
    smooth = cv2.GaussianBlur(big, (0, 0), 2.0 * K) > 0.5
    thin = (cv2.GaussianBlur(big, (0, 0), 1.3 * K) > 0.5) & ~smooth              # ujung helai yang sangat tipis tetap ada, tepinya ikut dihaluskan
    edge = cv2.resize((smooth | thin).astype(np.float32), (solid.shape[1], solid.shape[0]), interpolation=cv2.INTER_AREA)
    edge = np.clip(cv2.GaussianBlur(edge, (0, 0), 0.6), 0, 1)
    ne, labe, ste, _ce = cv2.connectedComponentsWithStats((edge > 0.15).astype(np.uint8), 8)   # pulau kecil yang terlepas dari rambut (bintik gelap) dibuang
    for ke in range(1, ne):
        if ste[ke, 4] < 150: edge[cv2.dilate((labe == ke).astype(np.uint8), np.ones((5, 5), np.uint8)) > 0] = 0.0
    a = defringe(a)
    # warna untuk piksel tepi yang tadinya hampir transparan: ambil dari rambut pekat terdekat
    op = (a[..., 3] > 200).astype(np.float32)
    for sg in (1.5, 4.0):
        ws = cv2.GaussianBlur(op, (0, 0), sg); col = cv2.GaussianBlur(a[..., :3] * op[..., None], (0, 0), sg) / np.maximum(ws, 1e-6)[..., None]
        need = (op < 0.5) & (ws > 1e-3); a[..., :3] = np.where(need[..., None], col, a[..., :3]); op = np.maximum(op, need.astype(np.float32))
    a[..., 3] = 255.0 * edge
    return crop_visible(keep_components(a, min_frac=max(frac, 0.004), near=near), x, y)


def brow_refill(a, x, y):
    """Kulit Face di bawah & sekitar alis: isian lama penuh goresan dan bercak merah muda (terlihat saat alis naik/miring).
    Diganti kulit halus: warna diambil dari kulit bersih di luar daerah itu (rata-rata berbobot), disisakan sedikit bayangan lembut."""
    h, w = a.shape[:2]
    m = np.zeros((h, w), np.float32)
    for n in ("Eyebrow_L", "Eyebrow_R"):
        b = np.array(load(n))[..., 3]; bx, by = lay[n]["x"] - x, lay[n]["y"] - y
        fp = np.zeros((h, w), np.uint8); fp[by:by + b.shape[0], bx:bx + b.shape[1]] = (b > 12)
        fp = cv2.dilate(fp, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (37, 37)))
        down = np.zeros_like(fp); down[26:] = fp[:-26]                      # goresan terbanyak tepat di bawah alis
        m = np.maximum(m, np.maximum(fp, down).astype(np.float32))
        # seluruh pita kulit antara alis dan kelopak atas (sisa goresan lengkung di atas mata terlihat saat alis bergerak)
        side = n[-1]; ex, ey = lay[f"Eyelid_Upper_{side}"]["x"] - x, lay[f"Eyelid_Upper_{side}"]["y"] - y; ew = np.array(load(f"Eyelid_Upper_{side}")).shape[1]
        bx0, bx1 = max(0, min(bx, ex) - 34), min(w, max(bx + b.shape[1], ex + ew) + 34)
        m[max(0, by - 18):min(h, ey + 24), bx0:bx1] = 1.0
    skin = ((a[..., 3] > 250) & (lum(a) > 170)).astype(np.uint8)            # bukan garis tepi wajah / luar wajah
    inner = cv2.erode(skin, np.ones((15, 15), np.uint8)).astype(np.float32)
    m *= inner
    m = cv2.GaussianBlur(m, (0, 0), 7)
    src = inner * (1.0 - np.clip(m * 1.5, 0, 1))                             # kulit bersih di luar daerah isian
    fill = np.zeros((h, w, 3), np.float32); have = np.zeros((h, w), bool)
    for sg in (18.0, 40.0, 90.0):
        ws = cv2.GaussianBlur(src, (0, 0), sg); col = cv2.GaussianBlur(a[..., :3] * src[..., None], (0, 0), sg) / np.maximum(ws, 1e-6)[..., None]
        take = (ws > 0.02) & ~have; fill[take] = col[take]; have |= take
    soft = cv2.GaussianBlur(a[..., :3], (0, 0), 14)                          # bayangan lembut asli (tanpa goresan)
    new = fill * 0.72 + soft * 0.28
    k = (m * have)[..., None]
    a[..., :3] = a[..., :3] * (1 - k) + new * k
    return a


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
        (f"eyelash-{tag}", lambda: lash_patch(eye_upper(side), side), None),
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
     ("topwear 1", clothes_layer, "clothes"),
     S("facedetail-r 2", "Ear_L"),
     ("face", face_head, "face")]
    + eyes("R", "l") + eyes("L", "r")
    + [("facedetail 10", lower_lip, "mouthLower"),
       ("facedetail 11", mouth_open, "mouthCavity"),
       ("facedetail 14", mouth_teeth, "mouthTeeth"),
       ("facedetail 16", upper_lip, "mouthRef"),
       S("eyebrow-l", "Eyebrow_R"), S("eyebrow-r", "Eyebrow_L"),
       S("handwear-r 2", "Arm_Lower_L", "armR"), S("handwear-r 3", "Hand_L", "armR"),
       ("facedetail-r 3", hair_side_front, "hair"),                    # Hair_Side_L + Hair_Front (satu lapis, tanpa sambungan)
       S("facedetail 21", "Hair_Top"),
       ("facedetail-r 7", lambda: cleaned("Hair_Lock_L", 0.01, 0, drop_bright=175.0), "hair"),
       ("facedetail-l 7", lambda: cleaned("Hair_Lock_R", 0.01, 0, drop_bright=175.0), "hair")]   # drop_bright: bercak warna kulit di celah helai dibuang (sumber tepi bergerigi)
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
                   joints={"armR": JOINTS["L"], "armL": JOINTS["R"]}, blinkAt=BLINK_AT),
              open(ROLES, "w", encoding="utf8"), indent=1)
    print("saved", OUT, f"{os.path.getsize(OUT)/1e6:.1f} MB", f"canvas {W}x{H}")


if __name__ == "__main__":
    main()

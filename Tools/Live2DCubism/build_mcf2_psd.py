"""
Merakit PSD khusus Cubism/PSD2Live untuk karakter "MCF#2" (Assets/Design/Live2D/MCF#2/MCF#2.psd): anak perempuan berseragam SD,
rambut bob, tampak 3/4 menghadap KANAN layar. Standar sama dengan MCM#3 / MCF#1: mata digambar dari geometri, kedip antar-lengkung,
leher satu lapis, mulut susunan bibir bawah -> rongga -> gigi rata -> bibir atas, lengan satu gambar utuh.
 - Layer dibaca langsung dari PSD user (TIDAK diubah) dan di-cache di Tools/Live2DCubism/work/mcf2.
 - Akhiran _L = layar KIRI = karakter kanan ("-r").
 - Lapis acuan (grup _ASLI_HIDDEN, Eye_Closed_*, Mouth_L55_Artist, Mouth_L56_Artist) TIDAK ditampilkan.
 - Mulut bawaan PSD setengah terbuka. Mulut diam disusun dari Mouth_L56_Artist.
 - Garis tepi baju (kemeja & rok) CACAT dari upscale AI (putus-putus, bergerigi) -> siluetnya dihaluskan dan garisnya digambar ulang
   (`reline`).
 - Kedua lengan di belakang badan (hanya berayun halus). Rambut bob: ikut kepala, ujung bawah sedikit tertinggal (peran `braid`).
Hasil: out/MCF2_Cubism.psd dan out/MCF2_roles.json.
"""
import json, os
import cv2
import numpy as np
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

from lineart import reline

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Design", "Live2D", "MCF#2", "MCF#2.psd")
WORK = os.path.join(ROOT, "Tools", "Live2DCubism", "work", "mcf2")
OUT = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "MCF2_Cubism.psd")
ROLES = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "MCF2_roles.json")

CX, CY, CW, CH = 49, -60, 2702, 5400               # kotak sama dengan MCM#1-3: skala anak-anak sebanding
SCALE = float(os.environ.get("L2D_SCALE", "0.55"))
W, H = round(CW * SCALE), round(CH * SCALE)
LID_LUM = 110.0                                    # goresan kelopak (tinta gelap)

# ------------------------------------------------------------------------------------------- mulut (px PSD)
MOUTH_X = (1503.0, 1618.0)
MOUTH_LINE = ((1503, 1191.5), (1515, 1189.4), (1528, 1187.8), (1541, 1187), (1554, 1185.4), (1565, 1184.4), (1577, 1184.8), (1588, 1185.6), (1600, 1184.4), (1610, 1182), (1618, 1179.5))
MOUTH_DEPTH = ((1505, 0.5), (1515, 8.5), (1527, 15), (1540, 19.5), (1553, 22.5), (1565, 24), (1577, 22.5), (1589, 19), (1600, 13.5), (1609, 7.5), (1616, 0.5))
MOUTH_EDGE = (54.0, 17.0, 15.0); MOUTH_EDGE_W = 2.2
TEETH_X = (1527.0, 1601.0)
MOUTH_BOX = (1465, 1115, 1660, 1285)
LINE_INK = (52, 22, 18)
MOUTH_ART = "Mouth_L56_Artist"                      # gambar setengah terbuka artist (acuan bibir)
ART_TOP = ((1498, 1192.5), (1503, 1191.4), (1513, 1189), (1524, 1186.6), (1535, 1184), (1547, 1181.6), (1558, 1179.2), (1569, 1177.2), (1580, 1177.2), (1591, 1178.4), (1600, 1178.4), (1608, 1176.8), (1618, 1174), (1626, 1174))
ART_LOW = ((1498, 1192.5), (1503, 1192), (1520, 1192.2), (1535, 1192.4), (1550, 1193.4), (1565, 1193.6), (1580, 1193), (1592, 1192), (1600, 1190), (1608, 1187.4), (1618, 1186.6), (1626, 1186.4))
ART_X = (1501.0, 1621.0)                            # lebar mulut pada gambar acuan
LOWER_BAND = (1512, 1610, 1250)                     # kolom kiri, kolom kanan, baris terbawah ciri bibir bawah/dagu yang dipakai
LIP_TINT = (243, 190, 178); LIP_TINT_K = 0.0
PALETTE_DARK = (1598, 1177, 1612, 1187); PALETTE_TONGUE = (1536, 1186, 1580, 1198); PALETTE_ART = "Mouth_L55_Artist"
TEETH_BOX = (1560, 1181, 1590, 1188)
TONGUE_CX, TONGUE_HW, DARK_CORNER = 1560.0, 42.0, 1596.0    # pusat & setengah lebar lidah; sudut KANAN rongga gelap mulai kolom ini

# ------------------------------------------------------------------------------------------- wajah
FACE_MOUTH = ((1488, 1172), (1515, 1158), (1558, 1150), (1600, 1150), (1632, 1160), (1638, 1182), (1628, 1212), (1612, 1236), (1594, 1250), (1570, 1256), (1546, 1250), (1524, 1234), (1502, 1214), (1488, 1194))
SMUDGE_RANGES = ((916, 984, 905, 996), (836, 866, 826, 876))     # (baris awal, akhir, baris acuan atas, bawah): noda sisa bulu mata di tepi KANAN wajah
SMUDGE_D = 30
JAW_STUB = ((1194, 1131), (1207, 1128), (1224, 1148), (1244, 1176), (1250, 1186), (1236, 1186), (1214, 1180), (1204, 1160))   # potongan leher yang menempel di bawah rahang kiri
CHIN_EDGE = ((1244, 1170), (1250, 1176.5), (1270, 1196), (1290, 1212.5), (1310, 1227.5), (1330, 1241), (1360, 1258.5), (1400, 1281), (1440, 1301), (1480, 1316.5), (1516, 1328), (1536, 1332))

# ------------------------------------------------------------------------------------------- mata (bentuk dari gambar asli)
EYE_GEO = {
    "L": {"top": ((1322, 958.6), (1331.4, 948.6), (1345.7, 938), (1360, 929), (1374, 921.4), (1388.6, 917), (1403, 915), (1417, 915), (1431.4, 916.4), (1445.7, 920.7), (1460, 927), (1474, 935), (1483.6, 941.4)),
          "low": ((1322, 958.6), (1324, 965.7), (1328.6, 977), (1334, 988), (1341.4, 996.4), (1351.4, 1005), (1363, 1011.4), (1374, 1015.7), (1388.6, 1018.6), (1403, 1019.7), (1417, 1020), (1431.4, 1019), (1445.7, 1018), (1457, 1015), (1467, 1010.7), (1475.7, 1001.4), (1481.4, 988.6), (1485, 975.7), (1486.4, 962.9), (1485.7, 950), (1483.6, 941.4)),
          "lid": ((1281.4, 956), (1295.7, 948.6), (1307, 941.4), (1320, 931.4), (1331.4, 925), (1345.7, 917), (1360, 908.6), (1374, 903), (1388.6, 899), (1403, 897.4), (1417, 897), (1431.4, 899), (1445.7, 902), (1457, 906), (1467, 910.7), (1475.7, 915.7), (1483, 923), (1488.6, 931.4), (1494, 940), (1498.6, 949)),
          "tail": ((1498.6, 949), (1491, 944.5), (1485, 943)),
          "wedge": ((1323, 963), (1328.6, 977), (1333.5, 986), (1340, 996.5), (1330, 990), (1320, 977), (1309, 966), (1296, 959), (1283, 956.8)), "line": (1376, 1451)},
    "R": {"top": ((1665, 950.6), (1670, 940), (1677.5, 933.8), (1687.5, 927.5), (1697.5, 924.4), (1710, 922.5), (1718.8, 922.5), (1728.8, 923.8), (1741, 930), (1751, 937.5), (1758.8, 946), (1763, 953), (1763.8, 960)),
          "low": ((1665, 950.6), (1658.8, 960), (1653, 970), (1651, 978.8), (1652.5, 987.5), (1655.6, 997.5), (1660, 1007.5), (1666, 1015), (1675, 1020.6), (1685, 1024.4), (1697.5, 1026), (1710, 1025.6), (1720, 1023.5), (1730, 1018.8), (1738.8, 1010), (1747.5, 1000), (1755, 988.8), (1760, 977.5), (1763, 967.5), (1763.8, 960)),
          "lid": ((1651, 964), (1657.5, 947.5), (1665, 937.5), (1672.5, 927.5), (1682.5, 918.8), (1692.5, 912.5), (1702.5, 908), (1713.8, 905.6), (1725, 904.4), (1735, 905), (1742.5, 906), (1750, 908.8), (1757.5, 913.8), (1767.5, 920), (1775, 930), (1778.8, 940), (1780, 950), (1780, 957.5)),
          "tail": ((1780, 957.5), (1776, 964), (1770, 972.5), (1762.5, 981), (1754, 991), (1756, 984), (1760, 975), (1763, 966), (1763.8, 960)), "wedge": (), "line": (1668, 1721)},
}
LID_CORNER = {"L": (1280, 1332), "R": (1752, 1792)}   # kolom sudut luar (baji) di tiap mata
WEDGE_FIRST = {"L": ((1322, 958.6),), "R": ((1780, 950), (1763.8, 960))}
LID_CLOSED = {   # tepi bawah bulu mata tertutup (gambar artist)
    "L": ((1303.6, 980.7), (1317, 983), (1331.4, 986.4), (1340, 990.7), (1353, 995.7), (1367, 1000.7), (1381.4, 1003.6), (1395.7, 1005.4), (1410, 1005.7), (1424, 1004.6), (1438.6, 1001.7), (1453, 997.9), (1467, 993.6), (1481.4, 992), (1494, 995)),
    "R": ((1645, 994), (1653.8, 992.8), (1663.8, 993.8), (1672.5, 997), (1682.5, 1001), (1692.5, 1005), (1702.5, 1007.5), (1712.5, 1008.5), (1722.5, 1008), (1730, 1005.6), (1741, 1002), (1751, 999.4), (1760, 995.6), (1770, 991))}
LID_OPEN_ENDS = {   # tepi bawah kelopak terbuka di luar bukaan mata: (sisi kiri bukaan, sisi kanan bukaan)
    "L": (((1281.4, 956.5), (1295, 956.5), (1309, 958)), ((1488, 944), (1495, 947))),
    "R": (((1651, 964), (1657, 956)), ((1772, 960), (1780, 956)))}
SCLERA = (253, 252, 251); SCLERA_SHADE = (190, 187, 184); SCLERA_CORNER = (238, 235, 232)
SCLERA_BAND = (22.0, 5.0)                           # tebal bayangan kelopak pada putih mata, lebar peralihan
LID_TOP_INK = (20, 9, 7); LID_LOW_INK = (50, 27, 21)
CHEEK_GLINTS = ()
LASH_MARGIN = 21; WEDGE_MARGIN = 17
CLOSED_TOP = 962                                    # baris teratas gambar mata tertutup artist yang dipakai
CLOSED_ERASE = {"L": ((1396, 960), (1498, 960), (1498, 978), (1478, 975.5), (1445, 978.5), (1420, 981), (1396, 979)),
                "R": ((1650, 966), (1714, 966), (1714, 984), (1690, 983), (1668, 979.5), (1650, 979))}   # lipatan kedua pada gambar tertutup
IRIS_DISC = {"L": (1411.0, 968.0, 50.5, 53.0), "R": (1698.0, 977.0, 37.5, 47.0)}   # (cx, cy, rx, ry)
IRIS_TOP_N = {"L": 2.3, "R": 2.3}
IRIS_DARK = (30, 23, 20)
INNER_LIMIT = {"R": 1682}                            # kolom: di sebelah kirinya tinta kelopak hanya di dalam bentuk kelopak
CORNER_CUT = {"R": 1662}
LOWER_INK = (44, 24, 20)
LOWER_W = 3.8
LID_THICK = 15.0                                    # tebal bulan sabit bulu mata saat hampir tertutup
BLINK_AT = [0.2, 0.42, 0.64, 0.83, 1.0]
BLINK_SHADE = 0.45

# ------------------------------------------------------------------------------------------- leher & kerah
NECK_BOX = (1130, 1040, 1730, 1700)
NECK_TOP = 1092; NECK_REF = 1168                    # di atas NECK_REF leher diteruskan dari satu baris bersih (tersembunyi di balik wajah)
V_SKIN = ((1190, 1240), (1527, 1240), (1517, 1395), (1503.5, 1428), (1499, 1448), (1497, 1480), (1495.5, 1515), (1493, 1570), (1478, 1548), (1458, 1522), (1424, 1501), (1360, 1472), (1290, 1434), (1210, 1385))   # daerah kulit di dalam kerah V pada Clothes
OUTLINE_R = ((1524, 1250), (1522.5, 1290), (1520.5, 1320), (1516.5, 1345), (1510, 1375), (1505.5, 1400), (1502.5, 1425), (1501.5, 1440))
OUTLINE_L = ((1219, 1170), (1230, 1215), (1236, 1260), (1239, 1300), (1242, 1340), (1249, 1375), (1260, 1400), (1278, 1428))
NECK_FILL = ((1244, 1330), (1519, 1330), (1511, 1385), (1509, 1440), (1511, 1500), (1507, 1560), (1497, 1584), (1476, 1580), (1448, 1548), (1400, 1524), (1340, 1500), (1280, 1462), (1244, 1405))   # kulit di dalam & di balik kerah
COLLAR_HOLE_L = ((1205, 1352), (1250, 1350), (1262, 1396), (1292, 1436), (1262, 1452), (1206, 1432))
HAIR_SHADOW = (47, 44, 48)
NECK_LIGHT = ((1368, 1465), (1392, 1472), (1428, 1488), (1462, 1507), (1480, 1530), (1491, 1552), (1482, 1556), (1464, 1530), (1428, 1508), (1366, 1478))
OUTLINE_INK = (66, 28, 22)
OUTLINE_W = 5.6
JAW_X = (1240, 1520)                                # kolom rahang di atas leher
JAW_LIMIT = 1338                                    # alpha wajah di bawah baris ini diabaikan saat mencari garis rahang
COLLAR_ROWS = (1395, 1560)                          # baris tempat kerah belakang disisipkan di balik tepi leher
COLLAR_UNDER = 22

# ------------------------------------------------------------------------------------------- garis tepi baju (cacat upscale)
LINE_SKIP = ((1268, 1240, 1506, 1575), (1506, 1428, 1545, 1575),   # bagian dalam kerah: garisnya sudah baik
             (0, 4566, 2796, 4700))                                       # potongan bawah betis: tidak digarisi
LINE_GUIDES = (((1862, 2406), (1857.5, 2425), (1857, 2450), (1860.5, 2480), (1865, 2505), (1870, 2530), (1875.5, 2556)),)
LINE_EXTRA = (((1864.6, 2390), (1863.2, 2402), (1861.5, 2416)),)          # garis jahitan disambungkan ke garis tepi   # tonjolan bekas gumpalan tinta
LINE_W = 4.2; LINE_W_SKIN = 3.2; LINE_SMOOTH = 7.0

HAIR_UNDER_AREAS = (   # (bidang, geser sumber salinan ke kanan(+)/kiri(-), baris teratas yang diisi rata)
    (((1180, 1300), (1300, 1330), (1345, 1450), (1310, 1520), (1190, 1500)), -75, 1428),                       # kiri leher
    (((1390, 1290), (1660, 1260), (1690, 1480), (1560, 1540), (1420, 1520), (1380, 1420)), 80, 1385))          # kanan leher

# rambut bob: baris (atas ikut kepala, bawah ikut badan, ujung)
BRAID_ROWS = (1380, 1760, 1512)

# sendi lengan: bahu, siku, pergelangan, ujung jari (px PSD), tekukan siku terbesar (derajat)
JOINTS = {"L": [880, 2130, 815, 2680, 735, 3390, 690, 3810, 5], "R": [1860, 2180, 1925, 2750, 2065, 3420, 2120, 3815, 5]}
ARM_EDGE = 26.0
ARM_BAND = 22; ARM_LINE = 6.0; ARM_TONE = 6.0        # sambungan ruas lengan: lebar perataan rona, setengah lebar garis potong, halus rona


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


def wedge_mask(side, w, h, x0, y0):
    """Bidang sudut luar bawah (baji) satu mata."""
    g = EYE_GEO[side]
    pts = g["wedge"] if side == "L" else g["tail"]
    poly = list(WEDGE_FIRST[side]) + list(pts)
    return cv2.dilate(fill_poly(poly, x0, y0, w, h), np.ones((3, 3), np.uint8))


def smooth_edge(a, sigma=0.75, gain=1.5):
    """Tepi bidang tinta dihaluskan (gerigi 1-piksel dari pemisahan tinta tampak jelas saat bulu mata bergeser waktu kedip)."""
    pm = a.copy(); pm[..., :3] *= pm[..., 3:4] / 255.0
    g = cv2.GaussianBlur(pm, (0, 0), sigma); al = g[..., 3]
    rgb = np.where(al[..., None] > 0.5, g[..., :3] * 255.0 / np.maximum(al[..., None], 0.5), 0)
    edge = (cv2.erode((a[..., 3] > 250).astype(np.uint8), np.ones((5, 5), np.uint8)) == 0)[..., None]
    out = a.copy()
    out[..., :3] = np.where(edge, rgb, a[..., :3])
    out[..., 3] = np.where(edge[..., 0], np.clip((al - 127.5) * gain + 127.5, 0, 255), a[..., 3])
    return out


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
    if side in INNER_LIMIT:                                                                     # helai kasar di sudut dalam dibuang
        shape = cv2.dilate(fill_poly(poly, x0, y0, w, h), np.ones((3, 3), np.uint8))
        art[..., 3] *= np.where(cols[None, :] < INNER_LIMIT[side], shape, 1.0)
    base.alpha_composite(Image.fromarray(np.clip(art, 0, 255).astype(np.uint8), "RGBA"))
    low_, lx_, ly_ = L(f"Eyelid_Lower_{side}")
    w_ = on_grid(dark_only(np.array(low_).astype(np.float32), 135.0, 35.0), lx_, ly_, w, h, x0, y0)
    w_[..., 3] *= wedge_mask(side, w, h, x0, y0)
    base.alpha_composite(Image.fromarray(np.clip(w_, 0, 255).astype(np.uint8), "RGBA"))
    return crop_visible(smooth_edge(np.array(base).astype(np.float32)), x0, y0)


def eye_crease(side):
    """Lipatan kelopak = Eyelid_Crease + guratan lepas dari kelopak atas; diam di wajah (kalau ikut bulu mata jadi garis dobel saat menoleh)."""
    rest, x, y = eye_upper_split(side)[1]
    extra = Image.fromarray(np.clip(rest, 0, 255).astype(np.uint8), "RGBA")
    img, cx, cy = paste_at([(extra, x, y), L(f"Eyelid_Crease_{side}")])
    c_ = dark_only(np.array(img).astype(np.float32), 180.0, 35.0)
    lid = spline(EYE_GEO[side]["lid"]); cols = np.arange(c_.shape[1]) + cx; rows = np.arange(c_.shape[0])[:, None] + cy
    c_[..., 3] *= np.clip(np.interp(cols, lid[:, 0], lid[:, 1])[None, :] - 3.0 - rows, 0, 1)       # hanya lipatan DI ATAS kelopak
    c_ = keep_components(c_, min_frac=0.2, near=3)                                              # bintik & noda lepas dibuang
    return Image.fromarray(np.clip(c_, 0, 255).astype(np.uint8), "RGBA"), cx, cy


def eye_lower(side):
    """Kelopak BAWAH (diam; melebur di akhir kedip): tinta asli di LUAR bukaan mata + satu garis bersambung di lengkung bawah.
    (Goresan putih 'basah' dan gumpalan abu potongan iris di lapis sumber dibuang.)"""
    img, x, y = L(f"Eyelid_Lower_{side}")
    pad = 12; a = np.pad(np.array(img).astype(np.float32), ((pad, pad), (pad, pad), (0, 0))); x -= pad; y -= pad; h, w = a.shape[:2]; k = 6
    a = dark_only(a, 135.0, 35.0)
    a[..., 3] *= 1.0 - wedge_mask(side, w, h, x, y)                              # baji sudut luar milik kelopak atas
    xa, xb = eye_span(side); cols = np.arange(w) + x; rows = np.arange(h)[:, None] + y
    low = eye_curve(side, "low", cols)
    a[..., 3] *= np.where((cols > xa) & (cols < xb), np.clip(rows - (low[None, :] - 1.5), 0, 1), 1.0)
    opening = np.vstack([spline(EYE_GEO[side]["top"]), spline(EYE_GEO[side]["low"])[::-1]])
    inner_ = cv2.erode((fill_poly(opening, x, y, w, h) > 0.5).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    a[..., 3] *= 1.0 - inner_ * (rows < low.max() - 8.0)                       # tak ada tinta diam di dalam mata (iris bergerak di sana)
    a = keep_components(a, min_frac=0.2, near=4)
    la, lb = EYE_GEO[side]["line"]; xs = np.linspace(la, lb, 200); ys = eye_curve(side, "low", xs) + 0.8
    ln = np.zeros((h * k, w * k), np.uint8)
    cv2.polylines(ln, [np.stack([(xs - x) * k, (ys - y) * k], 1).astype(np.int32)], False, 255, int(LOWER_W * k), cv2.LINE_AA)
    cov = cv2.resize(ln, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
    cov *= (np.clip((cols - la) / 12.0, 0, 1) * np.clip((lb - cols) / 8.0, 0, 1))[None, :] * 0.9
    base = np.dstack([np.broadcast_to(np.array(LOWER_INK, np.float32), (h, w, 3)), cov * 255.0])
    out = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8), "RGBA"); out.alpha_composite(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"))
    return crop_visible(np.array(out).astype(np.float32), x, y)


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
    closed[..., 3] *= 1.0 - fill_poly(CLOSED_ERASE[side], x0, y0, w, h)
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
        safe_wedge = cv2.erode(((face[..., 3] > 250) & (lum(face) > 150)).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7))).astype(np.float32)
        old_wedge = cv2.dilate(wedge_mask(side, w, h, x0, y0), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (WEDGE_MARGIN, WEDGE_MARGIN)))
        cover = np.maximum(cover, old_wedge * safe_wedge)                                     # baji diam ditutup: salinannya ikut turun bersama kelopak
        white_ = cv2.dilate((grid(*eye_white(side))[..., 3] > 128).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (21, 21)))
        open_ = cv2.dilate((grid(*eye_white(side))[..., 3] > 128).astype(np.uint8), np.ones((5, 5), np.uint8)) * (rows > upper[None, :] - 0.5) * (rows < lower[None, :] - 1.0)
        vac = np.maximum(old_wedge * white_, cv2.dilate(old_wedge, np.ones((11, 11), np.uint8)) * open_) * (rows > upper[None, :] + 0.5) * (rows < lower[None, :] - 1.5)
        vac = np.maximum(cv2.GaussianBlur(vac.astype(np.float32), (0, 0), 0.8), cv2.dilate(old_wedge, np.ones((11, 11), np.uint8)) * open_)[..., None]  # tepi tambalan di dalam mata juga putih mata
        keep_c = np.clip((cols - CORNER_CUT[side]) / 4.0, 0, 1)[None, :] if side in CORNER_CUT else np.ones((1, w))   # sudut dalam yang ditutup
        vac = vac * keep_c[..., None]
        ew_ = grid(*eye_white(side))
        near_ = cv2.inpaint(np.clip(ew_[..., :3], 0, 255).astype(np.uint8), (ew_[..., 3] < 250).astype(np.uint8), 5, cv2.INPAINT_TELEA).astype(np.float32)
        skin[..., :3] = skin[..., :3] * (1 - vac) + near_ * vac                  # yang ditinggalkan baji di dalam mata = putih mata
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
        ca, cb = LID_CORNER[side]
        limit = cv2.GaussianBlur((np.maximum(lower, arc) + 3.0).astype(np.float32).reshape(1, -1), (0, 0), 2.0).ravel()
        corner_cols = np.clip((cols - (ca - 6)) / 4.0, 0, 1) * np.clip(((cb + 6) - cols) / 4.0, 0, 1)
        over[..., 3] *= 1.0 - corner_cols[None, :] * (1.0 - np.clip(limit[None, :] - rows, 0, 1))
        if c < 0.8:
            op = grid(*eye_white(side))[..., 3] / 255.0                          # bayangan kelopak ikut turun menutupi bola mata
            fall = np.clip(1.0 - (rows - upper[None, :]) / 13.0, 0, 1) * (rows >= upper[None, :] - 1.0)
            al = BLINK_SHADE * fall * op * min(1.0, c / 0.35) * keep_c
            shade = np.dstack([np.broadcast_to(np.array((38, 22, 24), np.float32), (h, w, 3)), al * 255.0])
            k = 6; ln = np.zeros((h * k, w * k), np.uint8); la, lb = EYE_GEO[side]["line"]          # garis kelopak bawah di posisi barunya
            xs = np.linspace(la, lb, 200); ys = np.interp(xs, cols, lower) + 0.8
            cv2.polylines(ln, [np.stack([(xs - x0) * k, (ys - y0) * k], 1).astype(np.int32)], False, 255, int(LOWER_W * k), cv2.LINE_AA)
            cov = cv2.resize(ln, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
            cov *= (np.clip((cols - la) / 12.0, 0, 1) * np.clip((lb - cols) / 8.0, 0, 1))[None, :] * 0.9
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
    # saat kepala menoleh/miring, bulu mata diam dan tambalan kedip melentur sedikit berbeda: pinggiran bulu mata diam ditutup
    # lebih lebar (kecuali di bukaan mata yang masih terbuka dan di dekat garis tepi wajah)
    cols_ = np.arange(x0, x0 + w); rows_ = np.arange(y0, y0 + h)[:, None]; xa_, xb_ = eye_span(side)
    wide = cv2.dilate((grid(*eye_upper(side))[..., 3] > 30).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (LASH_MARGIN, LASH_MARGIN))).astype(np.float32)
    safe = (cv2.erode(((face[..., 3] > 250) & (lum(face) > 150)).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9))) > 0)
    if c < 1.0:
        outside = (rows_ < upper[None, :] + 1.0) | (cols_[None, :] < xa_ - 1) | (cols_[None, :] > xb_ + 1)
        wide *= outside
    cover = np.maximum(cover, wide * safe)
    if side in CORNER_CUT:                                                      # ujung putih di sudut dalam ditutup saat berkedip
        cut = np.clip((CORNER_CUT[side] - cols_) / 4.0, 0, 1)[None, :] * (cols_ > CORNER_CUT[side] - 30)[None, :]
        white_c = cv2.dilate((grid(*eye_white(side))[..., 3] > 8).astype(np.uint8), np.ones((5, 5), np.uint8))
        cover = np.maximum(cover, white_c * cut)
    patch = skin.copy(); patch[..., 3] = np.clip(cv2.GaussianBlur(cover, (0, 0), 0.8) * face[..., 3], 0, 255)
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.alpha_composite(Image.fromarray(np.clip(patch, 0, 255).astype(np.uint8), "RGBA"))
    if shade is not None: out.alpha_composite(Image.fromarray(np.clip(shade, 0, 255).astype(np.uint8), "RGBA"))     # bayangan kelopak menerus
    if under is not None: out.alpha_composite(Image.fromarray(np.clip(under, 0, 255).astype(np.uint8), "RGBA"))
    crease = grid(*eye_crease(side)); crease[..., 3] *= patch[..., 3] / 255.0       # satu lipatan, posisinya tetap di semua tahap
    out.alpha_composite(Image.fromarray(np.clip(crease, 0, 255).astype(np.uint8), "RGBA"))
    if over is not None:
        out.alpha_composite(Image.fromarray(np.clip(over, 0, 255).astype(np.uint8), "RGBA"))
    return crop_visible(np.array(out).astype(np.float32), x0, y0)


def curve_at(table, xs, sigma=2.0):
    fine = np.arange(MOUTH_X[0] - 10, MOUTH_X[1] + 11, 1.0)
    v = np.interp(fine, [p[0] for p in table], [p[1] for p in table], left=0.0, right=0.0).astype(np.float32)
    return np.interp(xs, fine, cv2.GaussianBlur(v.reshape(1, -1), (0, 0), sigma).ravel())


def clothes_full():
    """Clothes + penutup nama/lambang (Badge_Cover) = baju seperti tampak pada gambar."""
    img, x, y = L("Clothes"); can = np.array(img).astype(np.float32)
    b, bx, by = L("Badge_Cover")
    top = Image.fromarray(on_grid(np.array(b).astype(np.float32), bx, by, img.width, img.height, x, y).astype(np.uint8), "RGBA")
    out = Image.fromarray(can.astype(np.uint8), "RGBA"); out.alpha_composite(top)
    return out, x, y


def edge_outline(b_, pts, side, width, lo=110.0, thick=None):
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
    cv2.polylines(line, [poly], False, 255, int((thick or OUTLINE_W) * k), cv2.LINE_AA)
    cov = cv2.resize(line, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
    cov *= (np.clip((ys - pts[0][1]) / 16.0, 0, 1) * np.clip((pts[-1][1] - ys) / 10.0, 0, 1))[:, None]
    na = cov + b_[..., 3] / 255.0 * (1 - cov)
    b_[..., :3] = (np.array(OUTLINE_INK, np.float32) * cov[..., None] + b_[..., :3] * (b_[..., 3] / 255.0 * (1 - cov))[..., None]) / np.maximum(na, 1e-4)[..., None]
    b_[..., 3] = na * 255.0
    return b_


def row_edges(al):
    """Tepi kiri & kanan siluet tiap baris (sub-piksel, dari cakupan alpha); NaN bila baris kosong."""
    h, w = al.shape; xl = np.full(h, np.nan); xr = np.full(h, np.nan)
    for r in range(h):
        c = np.where(al[r] > 128)[0]
        if not len(c): continue
        a_, b_ = c.min(), c.max()
        l0, l1 = max(a_ - 4, 0), min(a_ + 5, w); r0, r1 = max(b_ - 4, 0), min(b_ + 5, w)
        xl[r] = l1 - np.clip(al[r, l0:l1] / 255.0, 0, 1).sum()
        xr[r] = r0 + np.clip(al[r, r0:r1] / 255.0, 0, 1).sum()
    return xl, xr


def arm_merged(side):
    """Satu lengan utuh = lengan atas + lengan bawah + tangan. Dipisah per ruas, tepi potongannya tampak sebagai garis melintang dan
    garis tepinya meloncat (lengan terlihat patah). Di tiap sambungan: warna ditulis ulang dengan meneruskan kulit dari atas dan
    bawahnya mengikuti bentuk lengan, dan garis tepi kiri-kanan dihaluskan. Bagian atas diteruskan ke balik lengan baju."""
    parts = [L(f"Arm_Upper_{side}"), L(f"Arm_Lower_{side}"), L(f"Hand_{side}")]
    x0 = min(p[1] for p in parts) - 30; y0 = min(p[2] for p in parts) - 4
    x1 = max(p[1] + p[0].width for p in parts) + 30; y1 = max(p[2] + p[0].height for p in parts) + 4
    w, h = x1 - x0, y1 - y0
    grids = [on_grid(np.array(i).astype(np.float32), x, y, w, h, x0, y0) for i, x, y in parts]
    grids = [keep_components(g, min_frac=0.3, near=2) for g in grids]            # serpihan lepas (potongan lengan baju) dibuang
    can = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for g in grids: can.alpha_composite(Image.fromarray(np.clip(g, 0, 255).astype(np.uint8), "RGBA"))
    a = np.array(can).astype(np.float32)
    cols = np.arange(w, dtype=np.float32); rows = np.arange(h)
    for upper_, lower_ in ((0, 1), (1, 2)):
        la, ua = grids[lower_][..., 3] > 128, grids[upper_][..., 3] > 128
        cx = np.array([c for c in range(w) if la[:, c].any()])
        top = np.array([np.argmax(la[:, c]) for c in cx])
        on = np.array([ua[min(t + 3, h - 1), c] for c, t in zip(cx, top)])
        cx, top = cx[on], top[on]
        trim = max(3, len(cx) // 12); cx, top = cx[trim:-trim], top[trim:-trim]
        fit = np.polyfit(cx, top, 1)
        for _ in range(4):
            good = np.abs(np.polyval(fit, cx) - top) < 4.0; fit = np.polyfit(cx[good], top[good], 1)
        seam = np.polyval(fit, cols)                                             # garis potongan (miring lurus)
        xl, xr = row_edges(a[..., 3])
        sc = np.polyval(fit, cx)
        wa, wb = int(sc.min()) - ARM_BAND - 14, int(sc.max()) + ARM_BAND + 14     # jendela baris sambungan
        ref = np.r_[wa - 34:wa, wb:wb + 34]
        tl, tr = xl.copy(), xr.copy()
        for edge_, out in ((xl, tl), (xr, tr)):
            c3 = np.polyfit(ref, edge_[ref], 3); smooth = np.polyval(c3, rows)
            k = np.clip(np.minimum(rows - wa, wb - rows) / 14.0, 0, 1)
            out[:] = np.where(k > 0, edge_ * (1 - k) + smooth * k, edge_)
        def source_x(r):
            """Kolom sumber untuk baris r: hanya jalur dekat tepi yang digeser ke garis tepi halus; bagian dalam lengan tak ikut
            berkelok."""
            wl = np.clip(1.0 - (cols - tl[r]) / ARM_EDGE, 0, 1); wr = np.clip(1.0 - (tr[r] - cols) / ARM_EDGE, 0, 1)
            return (cols + (xl[r] - tl[r]) * wl + (xr[r] - tr[r]) * wr).astype(np.float32)
        t_all = rows[:, None] - seam[None, :]
        inner_ = cv2.erode((a[..., 3] > 250).astype(np.uint8), np.ones((9, 9), np.uint8)) > 0
        line = ((np.abs(t_all) < ARM_LINE) & inner_ & (rows[:, None] >= wa) & (rows[:, None] < wb)).astype(np.uint8)
        thin = cv2.getStructuringElement(cv2.MORPH_RECT, (1, 11))                # garis potongan = garis TERANG tipis mendatar:
        fill = cv2.morphologyEx(np.clip(a[..., :3], 0, 255).astype(np.uint8), cv2.MORPH_OPEN, thin).astype(np.float32)   # hanya itu yang dibuang
        k_ = cv2.GaussianBlur(line.astype(np.float32), (0, 0), 1.0)[..., None] * inner_[..., None]
        a[..., :3] = a[..., :3] * (1 - k_) + fill * k_
        pm = a.copy(); pm[..., :3] *= pm[..., 3:4] / 255.0
        warped = pm.copy()
        for r in range(wa, wb):                                                  # tepi kiri-kanan dihaluskan (geser per baris)
            warped[r] = cv2.remap(pm, source_x(r).reshape(1, -1), np.full((1, w), r, np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT)[0]
        al = warped[..., 3:4]; a[..., :3] = np.where(al > 0.5, warped[..., :3] * 255.0 / np.maximum(al, 0.5), 0); a[..., 3] = al[..., 0]
        # rona (frekuensi rendah) disambung halus melintasi potongan; garis & detail gambar asli tetap
        low = cv2.GaussianBlur(warped, (0, 0), ARM_TONE)
        tone = low[..., :3] * 255.0 / np.maximum(low[..., 3:4], 1.0)
        xl2, xr2 = row_edges(a[..., 3])
        def sample(r_dst, r_src):
            u = (cols - xl2[r_dst]) / max(xr2[r_dst] - xl2[r_dst], 1.0)
            xs_ = (xl2[r_src] + np.clip(u, 0.0, 1.0) * (xr2[r_src] - xl2[r_src])).astype(np.float32)
            return cv2.remap(tone, xs_.reshape(1, -1), np.full((1, w), r_src, np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)[0]
        for r in range(wa, wb):
            t = r - seam
            use = np.abs(t) < ARM_BAND
            if not use.any(): continue
            ca = np.zeros((w, 3), np.float32); cb = np.zeros((w, 3), np.float32)
            for tab, out in ((np.floor(seam - ARM_BAND), ca), (np.ceil(seam + ARM_BAND), cb)):
                rv_ = np.clip(tab, wa - 20, wb + 20).astype(int)
                for rv in np.unique(rv_[use]):
                    sel = rv_ == rv; out[sel] = sample(r, rv)[sel]
            f = np.clip((t + ARM_BAND) / (2.0 * ARM_BAND), 0, 1)[:, None]
            k = np.clip((ARM_BAND - np.abs(t)) / (0.6 * ARM_BAND), 0, 1)[:, None] * inner_[r][:, None]
            a[r, :, :3] += (ca * (1 - f) + cb * f - tone[r]) * k
        a[..., :3] = np.clip(a[..., :3], 0, 255)
    return a, x0, y0


def defringe(a, thr=70.0):
    """Tepi lapis rambut: piksel setengah transparan dan lingkar tepi yang TERANG (halo putih sisa upscale AI; tampak sebagai garis
    putih di bawah rambut) diwarnai ulang gelap dari piksel pekat gelap terdekat."""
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


def cleaned(name, frac=0.004, near=14):
    img, x, y = L(name)
    a = keep_components(np.array(img).astype(np.float32), min_frac=frac, near=near)
    return crop_visible(defringe(a), x, y)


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
    lash = (r - b > 5) & (r - g > 4) & (lum(a) < 80) & (gy < -0.75)       # iris ini cokelat: saringan bulu mata hanya di puncak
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


def eyes(side, tag):
    return [
        (f"eyewhite-{tag}", lambda: eye_white(side), f"eyeWhite{tag.upper()}"),
        (f"irides-{tag}", lambda: iris(side), f"iris{tag.upper()}"),
        (f"facedetail-{tag} 4", lambda: eye_lower(side), f"lid{tag.upper()}"),     # batas bawah putih mata saat menoleh
        (f"eyelash-{tag}", lambda: eye_upper(side), None),
        (f"facedetail-{tag} 5", lambda: eye_crease(side), None),
    ] + [(f"facedetail-{tag} {11 + i}" if c < 1.0 else f"facedetail-{tag} 6", (lambda c=c: blink_frame(side, c)), f"blink{tag.upper()}")
         for i, c in enumerate(BLINK_AT)]


def line_y(xs):
    """Garis bibir saat tertutup (satu garis) pada kolom PSD xs."""
    q = spline(MOUTH_LINE); return np.interp(np.clip(xs, MOUTH_X[0], MOUTH_X[1]), q[:, 0], q[:, 1])


def art_curve(table, xs):
    q = spline(table); return np.interp(xs, q[:, 0], q[:, 1])


def to_art_x(xs): return np.interp(xs, MOUTH_X, ART_X, left=None, right=None) + np.where(xs < MOUTH_X[0], xs - MOUTH_X[0], 0) + np.where(xs > MOUTH_X[1], xs - MOUTH_X[1], 0)


def art_features():
    """Gambar setengah terbuka artist di kotak mulut + peta seberapa beda tiap titiknya dari kulit wajah bersih (0..1)."""
    x, y, x1, y1 = MOUTH_BOX
    art, ax, ay = L(MOUTH_ART)
    a = on_grid(np.array(art).astype(np.float32), ax, ay, x1 - x, y1 - y, x, y)
    f, fx, fy = face_clean()
    face = on_grid(np.array(f).astype(np.float32), fx, fy, x1 - x, y1 - y, x, y)
    diff = cv2.GaussianBlur(np.abs(a[..., :3] - face[..., :3]).max(axis=2), (0, 0), 0.7)
    inside = cv2.erode((a[..., 3] > 250).astype(np.uint8), np.ones((3, 3), np.uint8)).astype(np.float32)
    return a, np.clip((diff - 4.0) / 9.0, 0, 1) * inside


def upper_lip():
    """Rona bibir atas dari gambar artist, diturunkan/dinaikkan ke garis tertutup, plus SATU garis bibir."""
    a, k = art_features(); x, y = MOUTH_BOX[0], MOUTH_BOX[1]; h, w = k.shape
    xs = np.arange(w) + x; rows = np.arange(h)[:, None] + y
    sx = to_art_x(xs).astype(np.float32); shift = (art_curve(ART_TOP, sx) - line_y(xs)).astype(np.float32)
    mx = np.tile(sx - x, (h, 1)).astype(np.float32); my = (np.arange(h, dtype=np.float32)[:, None] + shift[None, :]).astype(np.float32)
    col = cv2.remap(a[..., :3], mx, my, cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    above = np.clip((art_curve(ART_TOP, sx)[None, :] - 2.0 - (rows + shift[None, :])) / 1.5, 0, 1)      # hanya di atas garis gambar acuan
    tall = np.clip(((rows + shift[None, :]) - (art_curve(ART_TOP, sx)[None, :] - 18.0)) / 3.0, 0, 1)
    km = cv2.remap(k.astype(np.float32), mx, my, cv2.INTER_LINEAR) * above * tall
    km *= (np.clip((xs - (MOUTH_X[0] + 2)) / 14.0, 0, 1) * np.clip(((MOUTH_X[1] - 1) - xs) / 8.0, 0, 1))[None, :]
    mid = line_y(xs)[None, :]
    taper = np.clip(np.minimum(xs - MOUTH_X[0], MOUTH_X[1] - xs) / 22.0, 0, 1)
    half = (0.6 + 1.45 * taper ** 0.8)[None, :]
    stroke = np.clip(half + 0.5 - np.abs(rows - mid), 0, 1) * ((xs >= MOUTH_X[0]) & (xs <= MOUTH_X[1]))[None, :]
    f, fx, fy = face_clean()
    skin = on_grid(np.array(f).astype(np.float32), fx, fy, w, h, x, y)[..., :3]
    rgb = skin * (1 - km[..., None]) + col * km[..., None]
    band = np.clip((rows - (mid - 15.0)) / 3.0, 0, 1) * np.clip(mid + 1.0 - rows, 0, 1)
    band = band * (np.clip((xs - (TEETH_X[0] - 12)) / 6.0, 0, 1) * np.clip(((TEETH_X[1] + 12) - xs) / 6.0, 0, 1))[None, :]
    solid = np.maximum(band, np.clip(km * 2.0, 0, 1) * (rows < mid + 1.0))
    base = np.dstack([rgb, np.clip(solid, 0, 1) * 255.0])
    out = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8), "RGBA")
    ink = np.dstack([np.broadcast_to(np.array(LINE_INK, np.float32), (h, w, 3)), stroke * 255.0])
    out.alpha_composite(Image.fromarray(np.clip(ink, 0, 255).astype(np.uint8), "RGBA"))
    return crop_visible(np.array(out).astype(np.float32), x, y)


def lower_lip():
    """Kilap bibir bawah + bayangan dagu dari gambar artist dinaikkan ke posisi tertutup (dagu ikut sebagian), dengan rona tipis
    di bawah garis. Bagian di balik garis diisi warna kulit agar tak ada celah ketika mulai membuka."""
    a, k = art_features(); x, y = MOUTH_BOX[0], MOUTH_BOX[1]; h, w = k.shape
    xs = np.arange(w) + x; rows = np.arange(h)[:, None] + y
    sx = to_art_x(xs).astype(np.float32); mid = line_y(xs)
    shift = (art_curve(ART_LOW, sx) - mid).astype(np.float32)
    d = rows - mid[None, :]
    fall = np.interp(d, [-1e3, 17, 42, 72, 1e3], [1.0, 1.0, 0.42, 0.0, 0.0])
    mx = np.tile(sx - x, (h, 1)).astype(np.float32); my = (np.arange(h, dtype=np.float32)[:, None] + (shift[None, :] * fall).astype(np.float32)).astype(np.float32)
    col = cv2.remap(a[..., :3], mx, my, cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    src_rows = my + y
    x_a, x_b, row_b = LOWER_BAND
    valid = np.clip((src_rows - (art_curve(ART_LOW, sx)[None, :] + 4.0)) / 2.0, 0, 1) * np.clip((row_b - src_rows) / 1.0, 0, 1)
    valid *= (np.clip((sx - x_a) / 6.0, 0, 1) * np.clip((x_b - sx) / 6.0, 0, 1))[None, :]
    km = cv2.remap(k.astype(np.float32), mx, my, cv2.INTER_LINEAR) * valid * np.clip((d - 2.0) / 2.0, 0, 1)
    f, fx, fy = face_clean()
    skin = on_grid(np.array(f).astype(np.float32), fx, fy, w, h, x, y)[..., :3]
    # rona tipis bibir bawah (lensa lembut tepat di bawah garis)
    span = np.clip(1.0 - ((xs - TONGUE_CX) / TONGUE_HW) ** 2, 0, 1)
    tint = np.clip(1.0 - np.abs(d - 5.0 - 2.0 * span[None, :]) / (3.0 + 5.0 * span[None, :]), 0, 1) * span[None, :] ** 0.6 * LIP_TINT_K
    rgb = skin * (1 - tint[..., None]) + np.array(LIP_TINT, np.float32) * tint[..., None]
    rgb = rgb * (1 - km[..., None]) + col * km[..., None]
    band = np.clip((rows - (mid[None, :] - 4.0)) / 2.0, 0, 1) * np.clip((mid[None, :] + 5.0 - rows) / 2.0, 0, 1)
    band *= (np.clip((xs - (MOUTH_X[0] + 4)) / 8.0, 0, 1) * np.clip(((MOUTH_X[1] - 4) - xs) / 8.0, 0, 1))[None, :]
    alpha = np.maximum(np.maximum(np.clip(km * 1.4, 0, 1), np.clip(tint * 2.2, 0, 1)), band)
    return crop_visible(np.dstack([rgb, alpha * 255.0]), x, y)


MOUTH_LEVEL_DEG = 3.5       # garis bibir di gambar asli miring (sudut kanan-layar lebih tinggi); saat mulut terbuka lebar kemiringan itu
                            # terlihat janggal -> semua lapis mulut diputar sebesar ini (searah jarum jam) mengelilingi tengah garis bibir
_MOUTH_PIVOT = None


def mouth_level(res):
    """Putar satu lapis mulut mengelilingi tengah garis bibir atas (semua lapis mulut memakai poros & sudut yang sama)."""
    global _MOUTH_PIVOT
    if not MOUTH_LEVEL_DEG: return res
    if _MOUTH_PIVOT is None:
        u, ux, uy = upper_lip(); al = np.array(u)[..., 3] > 60; ys, xs = np.where(al)
        _MOUTH_PIVOT = (ux + 0.5 * (xs.min() + xs.max()), uy + 0.5 * (ys.min() + ys.max()))
    img, x, y = res; pad = 40
    a = np.pad(np.array(img.convert("RGBA")).astype(np.float32), ((pad, pad), (pad, pad), (0, 0))); x -= pad; y -= pad
    a[..., :3] *= a[..., 3:4] / 255.0
    M = cv2.getRotationMatrix2D((_MOUTH_PIVOT[0] - x, _MOUTH_PIVOT[1] - y), -MOUTH_LEVEL_DEG, 1.0)
    a = cv2.warpAffine(a, M, (a.shape[1], a.shape[0]), flags=cv2.INTER_CUBIC, borderMode=cv2.BORDER_CONSTANT, borderValue=(0, 0, 0, 0))
    a = np.clip(a, 0, 255); a[..., :3] = a[..., :3] * 255.0 / np.maximum(a[..., 3:4], 1e-3)
    return crop_visible(np.clip(a, 0, 255), x, y)


def mouth_open():
    """Rongga mengikuti gambar terbuka artist (atas = garis bibir), lidah besar, sudut kanan gelap, garis tepi bawah tegas."""
    S_ = 4
    x0, x1 = int(MOUTH_X[0]) - 2, int(MOUTH_X[1]) + 3; y0, y1 = int(MOUTH_LINE[0][1]) - 30, int(MOUTH_LINE[0][1]) + 40
    xs = x0 + (np.arange((x1 - x0) * S_) + 0.5) / S_; ys = (y0 + (np.arange((y1 - y0) * S_) + 0.5) / S_)[:, None]
    mid = line_y(xs); d = curve_at(MOUTH_DEPTH, xs) * (xs > MOUTH_DEPTH[0][0]) * (xs < MOUTH_DEPTH[-1][0])
    top = mid - 0.5; bottom = mid + d
    cover = np.clip((ys - top[None, :]) * S_ / 2, 0, 1) * np.clip((bottom[None, :] - ys) * S_ / 2, 0, 1) * (d > 0.4)[None, :]
    t = np.clip((ys - mid[None, :]) / np.maximum(d[None, :], 1e-3), 0, 1)
    dark, tongue = _palette()
    u = np.clip((xs - TONGUE_CX) / TONGUE_HW, -1.6, 1.6)
    ttop = 0.38 + 0.34 * u * u
    tw = np.clip((t - ttop[None, :]) / 0.06, 0, 1) * np.clip((DARK_CORNER - xs - 6.0 * t) / 5.0, 0, 1)
    shade = 1.0 - 0.16 * np.clip(1.0 - (t - ttop[None, :] - 0.06) / 0.3, 0, 1)          # tepi atas lidah sedikit lebih gelap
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
    x0, x1 = int(TEETH_X[0]), int(TEETH_X[1]); y0, y1 = int(MOUTH_LINE[0][1]) - 30, int(MOUTH_LINE[0][1]) + 20
    xs = x0 + (np.arange((x1 - x0) * S_) + 0.5) / S_; ys = (y0 + (np.arange((y1 - y0) * S_) + 0.5) / S_)[:, None]
    cx = 0.5 * (x0 + x1); half = 0.5 * (x1 - x0); u = (xs - cx) / half
    slope = np.polyfit(xs, line_y(xs), 1)
    bottom = np.polyval(slope, xs) + 3.0 - 2.6 * u * u - 3.0 * np.clip((np.abs(u) - 0.75) / 0.25, 0, 1) ** 2
    bottom = np.minimum(bottom, line_y(xs) + 2.8)
    top = np.empty_like(xs)
    for i, X in enumerate(xs):
        k = int(X - ux); r = np.where(ua[:, k] > 200)[0] if 0 <= k < ua.shape[1] else []
        lip_top = uy + r.min() if len(r) else line_y(X) - 8
        top[i] = max(lip_top + 2.0, line_y(X) - 12.0)
    cover = ((ys >= top[None, :]) & (ys <= bottom[None, :])).astype(np.float32)
    cover *= np.clip((1.0 - np.abs(u)) / 0.12, 0, 1)[None, :]
    a_, ax, ay = L(MOUTH_ART); a_ = np.array(a_).astype(np.float32)
    box = a_[TEETH_BOX[1] - ay:TEETH_BOX[3] - ay, TEETH_BOX[0] - ax:TEETH_BOX[2] - ax, :3].reshape(-1, 3)
    base = np.median(box[lum(box) > 200], axis=0)
    d = np.clip((bottom[None, :] - ys) / 9.0, 0, 1)
    shade = 1.0 - 0.16 * np.clip((d - 0.5) / 0.5, 0, 1) - 0.2 * np.clip((np.abs(u) - 0.45) / 0.55, 0, 1)[None, :]
    edge = np.clip(1.0 - (bottom[None, :] - ys) / 1.0, 0, 1)
    rgb = base[None, None, :] * shade[..., None] * (1 - 0.18 * edge[..., None])
    a = np.dstack([rgb * cover[..., None], cover * 255.0]).astype(np.float32)
    a = cv2.resize(a, (x1 - x0, y1 - y0), interpolation=cv2.INTER_AREA)
    al = a[..., 3:4]; a[..., :3] = np.where(al > 0.5, a[..., :3] * 255.0 / np.maximum(al, 0.5), 0)
    return crop_visible(a, x0, y0)


def clean_edge(a, x, y):
    """Noda sisa potongan bulu mata di tepi kanan wajah: tepi dikembalikan ke lengkung baris bersih di atas & bawahnya, warnanya
    disusun dari profil kedua baris acuan (termasuk garis tepinya)."""
    def edge(row):
        line = a[row - y, :, 3]; last = int(np.where(line > 200)[0].max())
        return last - 4 + float(np.clip(line[last - 4:last + 8] / 255.0, 0, 1).sum()) - 1.0
    for r0, r1, ref0, ref1 in SMUDGE_RANGES:
        fit_rows = np.r_[ref0 - 12:ref0 + 2, ref1 - 1:ref1 + 13]
        fit = np.polyfit(fit_rows, [edge(r) for r in fit_rows], 2)
        D = SMUDGE_D; ds = np.arange(-3, D + 6)
        prof = []
        for ref_y in (ref0, ref1):
            ref = a[ref_y - y - 2:ref_y - y + 3].mean(axis=0); e = edge(ref_y)
            prof.append(np.stack([np.interp(e - ds, np.arange(ref.shape[0]), ref[:, ch]) for ch in range(4)], axis=1))
        for row in range(r0, r1):
            ex = float(np.polyval(fit, row)); t = np.clip((row - ref0) / float(ref1 - ref0), 0, 1)
            p = prof[0] * (1 - t) + prof[1] * t
            w_row = min(1.0, (row - r0) / 5.0, (r1 - row) / 5.0)
            for c in range(int(ex) - D - 1, min(int(ex) + 16, a.shape[1] - 1)):
                d = ex - c
                k = w_row * float(np.clip((D + 1 - d) / 12.0, 0, 1))
                if k <= 0: continue
                col = np.array([np.interp(d, ds, p[:, ch]) for ch in range(4)])
                if d < -3: col[3] = 0.0
                a[row - y, c] = a[row - y, c] * (1 - k) + col * k


_face = None
BROW_RF = (14, 70)          # isi ulang di balik alis: pelebaran tapak, panjang pudar ke bawah
BROW_FLAT = (45, 85)        # sisa bayangan merah muda di bawah alis: lebar goresan terbesar yang diratakan (px), jangkauan ke bawah alis (px)


def brow_shade_flat(img, x, y):
    """Goresan bayangan merah muda yang di gambar asli menempel di bawah alis (tampak sebagai coretan di dahi begitu alis bergerak) diratakan
    ke warna kulit sekitarnya. Hanya di daerah alis sampai tepat di atas kelopak; garis tinta (tepi wajah) tidak disentuh."""
    a = np.array(img).astype(np.float32); h, w = a.shape[:2]; k, reach = BROW_FLAT
    base = cv2.morphologyEx(a[..., :3], cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (k, k)))
    base = cv2.GaussianBlur(base, (0, 0), 6.0)
    reg = np.zeros((h, w), np.float32)
    for side in ("L", "R"):
        b, bx, by = L(f"Eyebrow_{side}"); lid = np.array(EYE_GEO[side]["lid"], np.float32)
        x0, x1 = bx - 30 - x, bx + b.width + 30 - x; y0 = by - 18 - y; y1 = min(by + b.height + reach, int(lid[:, 1].min()) - 6) - y
        reg[max(y0, 0):max(y1, 0), max(x0, 0):max(x1, 0)] = 1.0
    reg = cv2.GaussianBlur(reg, (0, 0), 7.0)
    lumv = a[..., :3] @ np.array([0.299, 0.587, 0.114], np.float32)
    ink = cv2.dilate(((lumv < 150.0) | (a[..., 3] < 250)).astype(np.uint8), np.ones((13, 13), np.uint8)).astype(np.float32)
    wgt = (reg * (1.0 - cv2.GaussianBlur(ink, (0, 0), 2.0)))[..., None]
    a[..., :3] = a[..., :3] * (1 - wgt) + base * wgt
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")


def face_clean():
    """Face bersih + kulit di BALIK alis diisi ulang dan sisa bayangan di bawah alis diratakan (tampak begitu alis bergerak)."""
    global _FACE_RF
    if _FACE_RF is None:
        from brow_refill import refill_behind_brows
        img, x, y = _face_clean_raw()
        r = refill_behind_brows(img, x, y, [L("Eyebrow_L"), L("Eyebrow_R")], grow=BROW_RF[0], down=BROW_RF[1], ink_lum=110.0)
        _FACE_RF = (brow_shade_flat(r[0], x, y),) + tuple(r[1:])
    return _FACE_RF[0].copy(), _FACE_RF[1], _FACE_RF[2]


_FACE_RF = None


def _face_clean_raw():
    """Face tanpa noda abu di sudut luar mata kanan-layar (tampak saat berkedip) dan tanpa bekas mulut/dagu terbuka."""
    global _face
    if _face is not None: return _face[0].copy(), _face[1], _face[2]
    img, x, y = L("Face"); a = np.array(img).astype(np.float32)
    clean_edge(a, x, y)
    bx0 = min(p[0] for p in FACE_MOUTH) - 24; by0 = min(p[1] for p in FACE_MOUTH) - 24
    bx1 = max(p[0] for p in FACE_MOUTH) + 24; by1 = max(p[1] for p in FACE_MOUTH) + 24
    box = a[by0 - y:by1 - y, bx0 - x:bx1 - x]
    m = np.zeros(box.shape[:2], np.uint8); cv2.fillPoly(m, [np.array([(px - bx0, py - by0) for px, py in FACE_MOUTH], np.int32)], 1)
    ring = cv2.dilate(m, np.ones((15, 15), np.uint8)) & (1 - m)
    bad = ring & ((lum(box) < 222) | (box[..., 3] < 250)).astype(np.uint8)
    hole = (m | cv2.dilate(bad, np.ones((5, 5), np.uint8))).astype(np.uint8)
    fill = cv2.inpaint(np.clip(box[..., :3], 0, 255).astype(np.uint8), hole, 6, cv2.INPAINT_TELEA).astype(np.float32)
    inner = m > 0
    for _ in range(900):
        sm = cv2.blur(fill, (5, 5)); fill[inner] = sm[inner]
    soft = np.clip(cv2.GaussianBlur(m.astype(np.float32), (0, 0), 1.5), 0, 1)[..., None] * (box[..., 3:4] > 250)
    box[..., :3] = box[..., :3] * (1 - soft) + fill * soft
    a[..., 3] *= 1.0 - fill_poly(JAW_STUB, x, y, a.shape[1], a.shape[0], k=4)
    cut_chin_rim(a, x, y)
    _face = (Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"), x, y)
    return _face[0].copy(), x, y


def cut_chin_rim(a, x, y):
    """Sisa leher yang ikut tergambar di lapis wajah di BAWAH garis dagu (tab gelap kecil dan pinggiran kulit pucat) dipangkas:
    saat dagu bergeser dari leher, sisa itu tampak sebagai garis ganda di depan rambut."""
    h, w = a.shape[:2]; cols = np.arange(w) + x; rows = np.arange(h)[:, None] + y
    edge = np.interp(cols, [p[0] for p in CHIN_EDGE], [p[1] for p in CHIN_EDGE])
    k = np.clip(np.minimum((cols - CHIN_EDGE[0][0]) / 6.0, (CHIN_EDGE[-1][0] - cols) / 24.0), 0, 1)
    keep = np.clip(edge[None, :] + 0.5 - rows, 0, 1)
    band = rows < edge[None, :] + 16
    a[..., 3] *= 1.0 - k[None, :] * band * (1.0 - keep)


def face_head():
    img, x, y = face_clean()
    return crop_visible(np.array(img).astype(np.float32), x, y)


def highlight_dot(side):
    """Titik-titik kilap bulat (kilap besar + kilap kecil); serpihan tipis lain dibuang."""
    img, x, y = L(f"Eye_Highlight_{side}"); a = np.array(img).astype(np.float32)
    n, lab, st, _ = cv2.connectedComponentsWithStats((a[..., 3] > 40).astype(np.uint8), 8)
    keep = [i for i in range(1, n) if st[i, 4] >= 20 and st[i, 4] / float(max(st[i, 2], st[i, 3]) ** 2) > 0.35]
    a[..., 3] *= cv2.dilate(np.isin(lab, keep).astype(np.uint8), np.ones((3, 3), np.uint8))
    return crop_visible(a, x, y)


def _palette():
    """Warna rongga & lidah dari gambar terbuka artist."""
    a, ax, ay = L(PALETTE_ART); a = np.array(a).astype(np.float32)
    def box(b): return a[b[1] - ay:b[3] - ay, b[0] - ax:b[2] - ax, :3].reshape(-1, 3)
    d = box(PALETTE_DARK); d = d[lum(d) < np.percentile(lum(d), 60)]
    t = box(PALETTE_TONGUE); t = t[(lum(t) > 110) & (lum(t) < 200)]
    return np.median(d, axis=0), np.median(t, axis=0)


def skin_of_clothes():
    """Kulit leher yang ikut tergambar pada Clothes di dalam kerah V (mask 0..1 pada kotak lapis Clothes)."""
    img, x, y = L("Clothes"); a = np.array(img).astype(np.float32)
    r, b, al = a[..., 0], a[..., 2], a[..., 3]
    area = fill_poly(V_SKIN, x, y, img.width, img.height, k=2) > 0.5
    core = (area & (r - b > 17) & (lum(a) > 150) & (al > 60)).astype(np.uint8)
    n, lab, st, _ = cv2.connectedComponentsWithStats(core, 8)
    core = np.isin(lab, [i for i in range(1, n) if st[i, 4] >= 40]).astype(np.uint8)
    soft = cv2.dilate(core, np.ones((5, 5), np.uint8)) & ((r - b > 8) & (lum(a) > 120) & (al > 4)).astype(np.uint8)
    return np.maximum(core, soft).astype(np.float32), a, x, y






_clothes = None
def clothes_front():
    """Baju: tanpa kulit leher di kerah V (dipindah ke lapis leher), garis tepinya digambar ulang."""
    global _clothes
    if _clothes is None:
        m, a, x, y = skin_of_clothes()
        a[..., 3] *= 1.0 - np.clip(cv2.GaussianBlur(m, (0, 0), 0.6) * 1.2, 0, 1)
        n_, lab, st, _ = cv2.connectedComponentsWithStats((a[..., 3] > 12).astype(np.uint8), 8)          # serpihan lepas di dalam kerah
        area = fill_poly(V_SKIN, x, y, a.shape[1], a.shape[0], k=2) > 0.5
        crumb = np.isin(lab, [i for i in range(1, n_) if st[i, 4] < 400 and area[lab == i].mean() > 0.6])
        a[..., 3][crumb] = 0
        a, x, y = reline(a, x, y, skip=LINE_SKIP, guides=LINE_GUIDES, extra=LINE_EXTRA, width=LINE_W, width_skin=LINE_W_SKIN, smooth=LINE_SMOOTH)
        _clothes = crop_visible(a, x, y)
    return _clothes[0].copy(), _clothes[1], _clothes[2]


def shadow_under_jaw(b_):
    """Leher di balik wajah diberi warna bayangan dagu (mulus). Gambar aslinya bergaris-garis tegak di bagian tersembunyi, yang
    tersingkap saat kepala terangkat atau miring."""
    x0, y0 = NECK_BOX[0], NECK_BOX[1]; h, w = b_.shape[:2]
    f, fx, fy = face_clean()
    fa = on_grid(np.array(f)[..., 3].astype(np.float32), fx, fy, w, h, x0, y0) > 200
    fa[JAW_LIMIT - y0:] = False
    jaw = np.array([np.where(fa[:, c])[0].max() if fa[:, c].any() else -1 for c in range(w)], np.float32)
    cols = np.where((jaw > 0) & (np.arange(w) + x0 >= JAW_X[0]) & (np.arange(w) + x0 <= JAW_X[1]))[0]
    tone = np.zeros((len(cols), 3), np.float32); good = np.zeros(len(cols), bool)
    for i, c in enumerate(cols):
        seg = b_[int(jaw[c]) + 8:int(jaw[c]) + 18, c]
        m = (seg[:, 3] > 245) & (lum(seg) > 130)
        if m.any(): tone[i] = np.median(seg[m, :3], axis=0); good[i] = True
    for ch in range(3): tone[:, ch] = np.interp(cols, cols[good], tone[good, ch])
    tone = cv2.GaussianBlur(tone.reshape(1, -1, 3), (0, 0), 18.0)[0]
    tone = 0.45 * tone + 0.55 * np.median(tone, axis=0)
    rows = np.arange(h)
    for i, c in enumerate(cols):
        m = np.clip((jaw[c] + 7.0 - rows) / 5.0, 0, 1) * np.clip((c + x0 - JAW_X[0] - 4.0) / 5.0, 0, 1) * (b_[:, c, 3] > 20)
        b_[:, c, :3] = b_[:, c, :3] * (1 - m[:, None]) + tone[i] * m[:, None]
    return b_


def fill_collar_skin(b_):
    """Kulit di dalam kerah V dibuat rata (seperti gambar asli) dan diteruskan ke balik kedua tepi kerah; sisa kulit terang
    di luar bidang itu (tersembunyi di gambar asli) dibuang. Garis putus di samping garis leher kanan dicat ulang."""
    x0, y0 = NECK_BOX[0], NECK_BOX[1]; h, w = b_.shape[:2]
    rows = np.arange(h)[:, None] + y0; cols = np.arange(w)[None, :] + x0
    xe = np.interp(np.arange(h) + y0, [p[1] for p in OUTLINE_R], [p[0] for p in OUTLINE_R])
    for r in range(1322 - y0, 1452 - y0):                                        # pita di dalam garis kanan: warna dari sedikit ke dalam
        e = int(round(xe[r] - x0)); ref = np.median(b_[r, e - 24:e - 18, :3], axis=0)
        k = np.clip((np.arange(w) - (e - 17)) / 4.0, 0, 1) * (np.arange(w) <= e + 1)
        b_[r, :, :3] = b_[r, :, :3] * (1 - k[:, None]) + ref * k[:, None]
    ref_box = b_[1405 - y0:1465 - y0, 1380 - x0:1470 - x0]
    sel = (ref_box[..., 3] > 250) & (ref_box[..., 0] - ref_box[..., 2] > 45)
    peach = np.median(ref_box[sel][:, :3], axis=0)
    fill = cv2.GaussianBlur(fill_poly(NECK_FILL, x0, y0, w, h), (0, 0), 0.6)
    k = fill * np.clip((rows - 1384.0) / 26.0, 0, 1)
    b_[..., :3] = b_[..., :3] * (1 - k[..., None]) + peach * k[..., None]
    b_[..., 3] = np.maximum(b_[..., 3], fill * 255.0 * (rows > 1330))
    hi = cv2.GaussianBlur(fill_poly(NECK_LIGHT, x0, y0, w, h), (0, 0), 1.6) * fill
    b_[..., :3] = b_[..., :3] * (1 - hi[..., None]) + np.array((249, 219, 205), np.float32) * hi[..., None]       # kilap tipis di tepi kerah
    out = np.clip((rows - 1400.0) / 12.0, 0, 1)
    b_[..., 3] *= 1.0 - out * (1.0 - fill)
    return b_


def neck_body():
    """Leher satu lapis: Neck + kulit kerah yang tergambar di Clothes + Collar_Skin (tampak sama dengan gambar), diteruskan ke balik
    wajah, garis tepi kanan dirapikan."""
    img, x, y = L("Neck"); x0, y0, x1, y1 = NECK_BOX; w, h = x1 - x0, y1 - y0
    b_ = on_grid(np.array(img).astype(np.float32), x, y, w, h, x0, y0)
    m, c, cx_, cy_ = skin_of_clothes()
    cg = on_grid(c, cx_, cy_, w, h, x0, y0); mg = on_grid(m, cx_, cy_, w, h, x0, y0)
    k = (cv2.GaussianBlur(mg, (0, 0), 0.7) * (cg[..., 3] / 255.0) * np.clip(b_[..., 3] / 255.0 * 1.2, 0, 1))[..., None]
    b_[..., :3] = b_[..., :3] * (1 - k) + cg[..., :3] * k
    s_, sx, sy = L("Collar_Skin")
    top = on_grid(np.array(s_).astype(np.float32), sx, sy, w, h, x0, y0)
    base = Image.fromarray(np.clip(b_, 0, 255).astype(np.uint8), "RGBA"); base.alpha_composite(Image.fromarray(np.clip(top, 0, 255).astype(np.uint8), "RGBA"))
    b_ = np.array(base).astype(np.float32)
    cols = np.arange(w) + x0; rows = np.arange(h)[:, None] + y0
    # ke atas: baris bersih diteruskan (tersembunyi di balik wajah)
    topr = NECK_REF - y0
    ref = b_[topr:topr + 6].mean(axis=0)
    upper = (rows < NECK_REF) & (cols[None, :] >= JAW_X[0] - 2) & (cols[None, :] <= JAW_X[1])
    b_ = np.where(upper[..., None], np.broadcast_to(ref[None, :, :], b_.shape), b_)
    b_[..., 3] = np.where(upper & (rows >= NECK_TOP), 255.0, b_[..., 3])
    b_[..., 3] = np.where(rows < NECK_TOP, 0.0, b_[..., 3])
    b_ = shadow_under_jaw(b_)
    b_ = fill_collar_skin(b_)
    b_ = edge_outline(b_, OUTLINE_R, 1, 14.0)
    b_ = edge_outline(b_, OUTLINE_L, -1, 14.0, thick=4.8)
    return crop_visible(b_, x0, y0)


def collar_back():
    """Kerah di balik leher (sisi kanan & kiri bukaan): kain kerah diteruskan sedikit ke balik tepi leher, supaya tak muncul celah
    di antara leher dan kerah ketika leher bergeser."""
    x0, y0, x1, y1 = NECK_BOX; w, h = x1 - x0, y1 - y0
    cl, cx_, cy_ = clothes_front(); c = on_grid(np.array(cl).astype(np.float32), cx_, cy_, w, h, x0, y0)
    n, nx, ny = neck_body(); na = on_grid(np.array(n)[..., 3].astype(np.float32), nx, ny, w, h, x0, y0)
    solid = c[..., 3] > 245
    hidden = cv2.erode((na > 250).astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
    grow = cv2.dilate(solid.astype(np.uint8), np.ones((3, COLLAR_UNDER * 2 + 1), np.uint8)) > 0          # hanya mendatar
    rows = np.arange(h)[:, None] + y0
    zone = grow & hidden & ~solid & (rows >= COLLAR_ROWS[0]) & (rows <= COLLAR_ROWS[1])
    known = cv2.erode((solid & (lum(c) > 165)).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    fill = cv2.inpaint(np.clip(c[..., :3], 0, 255).astype(np.uint8), (~known).astype(np.uint8), 5, cv2.INPAINT_TELEA).astype(np.float32)
    # celah kiri antara garis leher dan kerah: bidang gelap (bayangan rambut), hanya di tempat yang tertutup saat diam
    cover = (na > 200) | (c[..., 3] > 200)
    for name, frac, near in (("Hair_Under", 0.004, 14), ("Hair_Front_L", 0.01, 6), ("Hair_Front_R", 0.01, 6)):
        im_, px, py = cleaned(name, frac, near); cover |= on_grid(np.array(im_)[..., 3].astype(np.float32), px, py, w, h, x0, y0) > 200
    hole = (fill_poly(COLLAR_HOLE_L, x0, y0, w, h, k=3) > 0.5) & (cv2.erode(cover.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0) & ~zone
    fill = np.where(hole[..., None], np.array(HAIR_SHADOW, np.float32), fill)
    return crop_visible(np.dstack([fill, (zone | hole).astype(np.float32) * 255.0]), x0, y0)


def arm_back():
    """Lengan layar kiri (di belakang badan): satu lapis utuh."""
    return crop_visible(*arm_merged("L"))


def arm_right():
    """Lengan layar kanan (di belakang badan): satu lapis utuh."""
    return crop_visible(*arm_merged("R"))




# ----------------------------------------------------------------------------------------------- susunan (bawah -> atas)
def S(name, src, role=None):
    return (name, (lambda: L(src)), role)


def hair_mid():
    """Rambut belakang diteruskan ke balik leher, kerah, dan rambut depan di sekitar leher (hanya di tempat yang tertutup penuh saat
    diam): saat kepala miring tak tampak celah tembus pandang atau potongan lurus rambut."""
    img, x, y = cleaned("Hair_Mid"); pad = 80
    a = np.pad(np.array(img).astype(np.float32), ((pad, pad), (pad, pad), (0, 0))); x -= pad; y -= pad; h, w = a.shape[:2]
    cover = np.zeros((h, w), np.float32)
    for part in (neck_body(), clothes_front(), cleaned("Hair_Under"), cleaned("Hair_Front_R", 0.01, 6), cleaned("Hair_Front_L", 0.01, 6)):
        im_, px, py = part; cover = np.maximum(cover, on_grid(np.array(im_)[..., 3].astype(np.float32), px, py, w, h, x, y))
    hidden = cv2.erode((cover > 250).astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
    src = a.copy()
    for poly, dx, top_row in HAIR_UNDER_AREAS:                                  # salinan helai di sebelahnya (ujung & garisnya ikut)
        area = fill_poly(poly, x, y, w, h, k=3) > 0.5
        shifted = np.zeros_like(src)
        if dx > 0: shifted[:, :-dx] = src[:, dx:]
        else: shifted[:, -dx:] = src[:, :dx]
        need = area & hidden & (a[..., 3] < 250)
        top = a[..., 3:4] / 255.0; low = shifted[..., 3:4] / 255.0 * (1 - top); na = top + low
        rgb = (a[..., :3] * top + shifted[..., :3] * low) / np.maximum(na, 1e-4)
        a = np.where(need[..., None], np.dstack([rgb, na * 255.0]), a).astype(np.float32)
        fill_top = need & (np.arange(h)[:, None] + y < top_row) & (a[..., 3] < 250)          # bagian atas dipastikan tanpa lubang
        if fill_top.any():
            known = (src[..., 3] > 250) & (lum(src) < 90)
            tone = np.median(src[known][:, :3], axis=0); k_ = a[..., 3:4] / 255.0
            a[..., :3] = np.where(fill_top[..., None], a[..., :3] * k_ + tone * (1 - k_), a[..., :3]); a[..., 3] = np.where(fill_top, 255.0, a[..., 3])
    return crop_visible(a, x, y)


STACK = (
    # (lapis Hair_Back DIBUANG: isinya salinan utuh seluruh rambut; karena berayun sendiri, tampak seperti kepala kedua di belakang)
    [("topwear 8", hair_mid, "braid"),
     ("handwear-l 2", arm_right, "armL"),                              # kedua lengan di belakang badan
     ("handwear-r 1", arm_back, "armR"),
     ("topwear 5", collar_back, None),
     ("topwear 3", neck_body, "neckBend"),
     ("topwear 1", clothes_front, "clothes"),
     S("facedetail-r 2", "Ear_L"),
     ("face", face_head, "face")]
    + eyes("R", "l") + eyes("L", "r")
    + [("facedetail 10", lambda: mouth_level(lower_lip()), "mouthLower"),
       ("facedetail 11", lambda: mouth_level(mouth_open()), "mouthCavity"),
       ("facedetail 14", lambda: mouth_level(mouth_teeth()), "mouthTeeth"),
       ("facedetail 16", lambda: mouth_level(upper_lip()), "mouthRef"),
       S("eyebrow-l", "Eyebrow_R"), S("eyebrow-r", "Eyebrow_L"),
       ("facedetail 18", lambda: cleaned("Hair_Under"), "braidAnchor"),   # pangkal rambut belakang mengikuti lapis ini
       ("facedetail-l 3", lambda: cleaned("Hair_Front_R", 0.01, 6), "hair"),
       ("facedetail-r 3", lambda: cleaned("Hair_Front_L", 0.01, 6), "hair")]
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
                   joints={"armR": JOINTS["L"], "armL": JOINTS["R"]}, blinkAt=BLINK_AT, braidRows=BRAID_ROWS),
              open(ROLES, "w", encoding="utf8"), indent=1)
    print("saved", OUT, f"{os.path.getsize(OUT)/1e6:.1f} MB", f"canvas {W}x{H}")


if __name__ == "__main__":
    main()

"""
Merakit PSD khusus Cubism/PSD2Live untuk karakter "MCM#3" (Assets/Design/Live2D/MCM#3/MCM#3.psd): anak laki-laki berseragam SD,
tampak 3/4, sedang melangkah. Standar sama dengan MCM#1/#2: mata digambar dari geometri, kedip antar-lengkung, leher satu lapis,
kerah utuh, mulut susunan bibir bawah -> rongga -> gigi rata -> bibir atas.
 - Layer dibaca langsung dari PSD user (TIDAK diubah) dan di-cache di Tools/Live2DCubism/work/mcm3.
 - Akhiran _L = layar KIRI = karakter kanan ("-r").
 - Lapis acuan yang ikut tampak di PSD (Eye_Closed_*, Mouth_L40_Artist, Mouth_L41_Artist) TIDAK ditampilkan.
 - Mulut bawaan PSD TERBUKA. Mulut diam (tertutup) disusun dari gambar setengah terbuka artist (Mouth_L40_Artist): bibir bawah &
   bayangan dagu dinaikkan sampai menyentuh satu garis bibir; rongga/gigi/lidah mengikuti warna gambar tersebut.
 - Lapis baju sudah memuat bagian dalam kerah: dipisah menjadi kerah belakang (di bawah leher) dan baju depan (di atas leher).
Hasil: out/MCM3_Cubism.psd dan out/MCM3_roles.json.
"""
import json, os
import cv2
import numpy as np
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Design", "Live2D", "MCM#3", "MCM#3.psd")
WORK = os.path.join(ROOT, "Tools", "Live2DCubism", "work", "mcm3")
OUT = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "MCM3_Cubism.psd")
ROLES = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "MCM3_roles.json")

CX, CY, CW, CH = 49, -60, 2702, 5400               # kotak sama dengan MCM#1/#2: skala anak-anak sebanding
SCALE = float(os.environ.get("L2D_SCALE", "0.55"))
W, H = round(CW * SCALE), round(CH * SCALE)
LID_LUM = 110.0                                    # goresan kelopak (tinta gelap)

# ------------------------------------------------------------------------------------------- mulut (px PSD)
MOUTH_X = (1502.0, 1635.0)
MOUTH_LINE = ((1502, 1188), (1513, 1187.6), (1526, 1186.6), (1541, 1185.2), (1556, 1183.6), (1571, 1182.2), (1586, 1181), (1601, 1179.8), (1615, 1178.3), (1626, 1176.6), (1635, 1174.4))
MOUTH_DEPTH = ((1503, 0.5), (1514, 9.5), (1526, 17), (1539, 22.5), (1552, 26.5), (1564, 29), (1582, 30), (1594, 29), (1602, 26.5), (1614, 20.5), (1625, 11.5), (1634, 0.5))
MOUTH_EDGE = (58.0, 20.0, 17.0); MOUTH_EDGE_W = 2.6
TEETH_X = (1533.0, 1618.0)
MOUTH_BOX = (1466, 1135, 1668, 1285)
LINE_INK = (62, 24, 20)                             # tinta garis bibir saat tertutup
# gambar setengah terbuka artist: tepi atas & bawah rongganya (untuk memindahkan bibir ke posisi tertutup)
ART_TOP = ((1493, 1186), (1505, 1184), (1520, 1181.8), (1538, 1179.4), (1557, 1177.4), (1589, 1175.8), (1614, 1175.8), (1641, 1175))
ART_LOW = ((1493, 1187.5), (1503, 1192), (1514, 1196), (1539, 1203), (1564, 1207.3), (1582, 1208.2), (1601, 1206), (1614, 1201), (1626, 1191), (1634, 1182), (1641, 1175.5))
ART_X = (1494.0, 1641.0)                            # lebar mulut pada gambar acuan
LOWER_BAND = (1512, 1628, 1254.6)                     # kolom kiri, kolom kanan, baris terbawah ciri bibir bawah/dagu yang dipakai
LIP_TINT = (243, 193, 178)

# ------------------------------------------------------------------------------------------- wajah
FACE_MOUTH = ((1484, 1196), (1498, 1166), (1540, 1148), (1595, 1142), (1642, 1146), (1650, 1180), (1637, 1214), (1621, 1242), (1604, 1268), (1578, 1284), (1540, 1279), (1507, 1252), (1488, 1224))   # bekas mulut/dagu terbuka pada Face
EAR_SEAM = (950, 1128, 1160, 1240)                  # baris & kolom tepi kiri wajah di atas telinga
EAR_STUB = ((1196, 1141.5), (1207, 1140), (1213.8, 1138), (1214.8, 1142), (1215.5, 1172), (1200, 1173), (1196, 1152))
EAR_STUB_BOX = (1180, 1125)
SMUDGE_ROWS = (912, 1000); SMUDGE_REFS = (908, 1004); SMUDGE_D = 58; SMUDGE_KEEP = 5   # noda abu sudut luar mata kanan-layar

# ------------------------------------------------------------------------------------------- mata (bentuk dari gambar asli)
EYE_GEO = {
    "L": {"top": ((1355, 951), (1365, 944), (1377.5, 937.5), (1390, 931), (1402.5, 927), (1412.5, 925), (1427.5, 923.5), (1440, 924), (1452.5, 925.6), (1466, 929), (1475, 933), (1484, 939), (1491, 944.5), (1494, 949)),
          "low": ((1355, 951), (1356, 956), (1358, 962.5), (1361.5, 970), (1367.5, 980), (1374.5, 989), (1384, 996), (1396, 1001.5), (1409, 1004.5), (1421, 1006), (1434, 1006.5), (1446, 1006), (1459, 1004.5), (1471, 1001.5), (1480, 996), (1487.5, 987), (1492, 973), (1493.5, 961), (1494, 949)),
          "lid": ((1335, 949.5), (1340, 944), (1352.5, 935), (1365, 926), (1377.5, 919), (1390, 913), (1402.5, 909.5), (1415, 908), (1434, 907.2), (1452.5, 909), (1465, 912), (1477.5, 918), (1490, 927.5), (1500, 935)),
          "tail": ((1503, 943), (1504.5, 953.5), (1498.5, 951.5)), "wedge": ((1355.5, 956), (1358.5, 963), (1362.5, 971), (1368.5, 981), (1375.5, 990), (1368, 986), (1357.5, 977), (1347, 965.5), (1339, 955.5), (1335.5, 951.5)), "line": (1383, 1470)},
    "R": {"top": ((1631, 961), (1639, 952.5), (1650, 940.5), (1657.5, 935), (1665, 932), (1676, 930), (1689, 930), (1701, 932.5), (1710, 937), (1717.5, 943), (1722.5, 951)),
          "low": ((1631, 961), (1631.5, 968), (1632.5, 977.5), (1635, 990.5), (1640, 1000.5), (1647.5, 1006), (1660, 1009.3), (1670, 1010), (1682.5, 1009.3), (1692.5, 1006), (1702.5, 999), (1710, 987.5), (1715.5, 975), (1720, 961), (1722.5, 951)),
          "lid": ((1630.5, 959), (1635, 949), (1641, 939), (1650, 929), (1660, 922), (1670, 917.3), (1682.5, 915), (1695, 915.5), (1705, 918), (1715, 923), (1725, 931), (1732.5, 942), (1736, 950)),
          "tail": ((1731.5, 958), (1724.5, 969.5), (1716.5, 981.5), (1709.5, 989), (1711, 981), (1714.5, 974), (1719, 961), (1721.5, 953.5)), "wedge": (), "line": (1648, 1699)},
}
LID_CORNER = {"L": (1335, 1377), "R": (1708, 1737)}   # kolom sudut luar (baji) di tiap mata
LID_CLOSED = {   # tepi bawah bulu mata tertutup (gambar artist)
    "L": ((1338.75, 965), (1344, 966), (1352.5, 970.5), (1361, 976), (1371, 981), (1382.5, 986), (1395, 990.5), (1409, 993.5), (1422.5, 994.4), (1436, 993.5), (1450, 991), (1464, 987.5), (1476, 984), (1486, 983), (1494, 984)),
    "R": ((1631, 984.7), (1638, 983.7), (1645, 986), (1654, 989.5), (1664, 993), (1675, 995), (1685, 996), (1695, 994.5), (1705, 990.5), (1714, 985), (1722.5, 979.5), (1730.5, 974.5))}
LID_OPEN_ENDS = {   # tepi bawah kelopak terbuka di luar bukaan mata: (sisi kiri bukaan, sisi kanan bukaan)
    "L": (((1335, 949.5), (1344, 951.5), (1351, 951.5)), ((1499.5, 952), (1504.5, 953.5))),
    "R": (((1629.5, 961.5),), ((1728, 952), (1736, 950)))}
SCLERA = (254, 253, 251); SCLERA_SHADE = (198, 197, 199); SCLERA_CORNER = (242, 238, 236)
SCLERA_BAND = (14.0, 4.0)                           # tebal bayangan kelopak pada putih mata, lebar peralihan
LID_TOP_INK = (10, 7, 5); LID_LOW_INK = (48, 25, 20)
CHEEK_GLINTS = ()
LASH_MARGIN = 21; WEDGE_MARGIN = 17
CLOSED_TOP = 951                                   # baris teratas gambar mata tertutup artist yang dipakai
IRIS_DISC = {"L": (1434.5, 963.0, 40.0, 43.8), "R": (1672.0, 967.5, 29.8, 43.0)}   # (cx, cy, rx, ry)
IRIS_TOP_N = {"L": 2.1, "R": 2.15}
IRIS_DARK = (24, 25, 28)
LOWER_INK = (46, 26, 22)
LOWER_W = 4.0
LID_THICK = 13.0                                    # tebal bulan sabit bulu mata saat hampir tertutup
BLINK_AT = [0.2, 0.42, 0.64, 0.83, 1.0]
BLINK_SHADE = 0.45

# ------------------------------------------------------------------------------------------- leher & kerah
NECK_BOX = (1160, 1060, 1580, 1540)
# bagian dalam kerah pada Clothes (dibatasi tepat di atas garis hitam kerah depan)
COLLAR_IN = ((1213, 1325), (1220, 1331), (1240, 1347), (1260, 1362), (1280, 1376.3), (1300, 1390.6), (1320, 1402.8), (1340, 1415.6), (1360, 1427.6), (1380, 1439.6), (1400, 1449.8), (1420, 1460.5),
             (1440, 1469.8), (1460, 1478.8), (1476, 1488), (1486, 1476), (1492, 1464), (1496.5, 1452), (1501.5, 1436), (1504.5, 1420), (1507, 1405), (1510.5, 1397), (1514, 1387), (1517, 1375), (1519.5, 1362), (1521, 1354),
             (1535, 1342), (1535, 1250), (1210, 1250), (1207, 1285), (1199, 1291), (1197, 1298), (1200, 1306), (1206, 1316))
HEM_LINE = ((610, 2323.8), (618, 2328.4), (628, 2333.6), (640, 2339), (652, 2344.6), (666, 2351.2), (680, 2357.8), (710, 2368.8), (740, 2378), (770, 2386.5), (800, 2393.5), (830, 2399), (860, 2404), (890, 2409), (919, 2414), (924, 2415), (929, 2415.6))
HEM_W = 3.2; HEM_INK = (96, 84, 96)
HEM_FILL = 18
ARM_EDGE = 26.0
ARM_BAND = 22; ARM_LINE = 6.0; ARM_TONE = 6.0        # sambungan ruas lengan: lebar perataan rona, setengah lebar garis potong, halus rona
ARM_SPLIT = (2480, 2640)                            # lengan kiri: salinan depan mulai baris ini, salinan belakang berakhir di sini
ARM_SPOT = (839, 2411, 13)
NECK_UNDER = 22                                     # leher diteruskan sejauh ini ke balik kerah depan
NECK_TICK = (1355.0, 1426.0, 9)                     # taji gelap kecil di leher bawah
OUTLINE_L = ((1198.5, 1064), (1200, 1082), (1201.5, 1098), (1202.5, 1112), (1203.5, 1130), (1204.8, 1145), (1206.8, 1160), (1209.2, 1175), (1212, 1192), (1214, 1210), (1215.5, 1232), (1215.5, 1255), (1214.5, 1278), (1213.2, 1298), (1213, 1315), (1214, 1345))
OUTLINE_R = ((1517.5, 1085), (1517.5, 1200), (1517.5, 1300), (1517.5, 1345), (1517.2, 1360), (1515, 1374), (1512.2, 1388), (1510, 1397), (1508.5, 1404))
OUTLINE_INK = (66, 30, 25)
OUTLINE_W = 4.2
JAW_X = (1214, 1520)                                # kolom rahang di atas leher
JAW_LIMIT = 1368                                    # alpha wajah di bawah baris ini diabaikan saat mencari garis rahang

# sendi lengan: bahu, siku, pergelangan, ujung jari (px PSD), tekukan siku terbesar (derajat)
JOINTS = {"L": [820, 2200, 772, 2750, 848, 3335, 975, 3850, 18], "R": [1880, 2200, 1950, 2700, 2010, 3085, 2040, 3465, 6]}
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
    first = ((1355, 951),) if side == "L" else ((1736, 950), (1722.5, 951))
    poly = list(first) + list(pts)
    return cv2.dilate(fill_poly(poly, x0, y0, w, h), np.ones((3, 3), np.uint8))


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
    low_, lx_, ly_ = L(f"Eyelid_Lower_{side}")
    w_ = on_grid(dark_only(np.array(low_).astype(np.float32), 135.0, 35.0), lx_, ly_, w, h, x0, y0)
    w_[..., 3] *= wedge_mask(side, w, h, x0, y0)
    base.alpha_composite(Image.fromarray(np.clip(w_, 0, 255).astype(np.uint8), "RGBA"))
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
    a[..., 3] *= 1.0 - wedge_mask(side, w, h, x, y)                              # baji sudut luar milik kelopak atas
    xa, xb = eye_span(side); cols = np.arange(w) + x; rows = np.arange(h)[:, None] + y
    low = eye_curve(side, "low", cols)
    a[..., 3] *= np.where((cols > xa) & (cols < xb), np.clip(rows - (low[None, :] - 1.5), 0, 1), 1.0)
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
        vac = cv2.GaussianBlur((old_wedge * white_ * (rows > upper[None, :] + 1.0) * (rows < lower[None, :] - 2.0)).astype(np.float32), (0, 0), 0.8)[..., None]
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
            al = BLINK_SHADE * fall * op * min(1.0, c / 0.35)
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
    x0 = min(p[1] for p in parts) - 30; y0 = min(p[2] for p in parts) - ARM_EXT
    x1 = max(p[1] + p[0].width for p in parts) + 30; y1 = max(p[2] + p[0].height for p in parts) + 4
    w, h = x1 - x0, y1 - y0
    grids = [on_grid(np.array(i).astype(np.float32), x, y, w, h, x0, y0) for i, x, y in parts]
    if side == "L":                                                              # noda abu kecil pada kulit di bawah lengan baju
        sx, sy, sr = ARM_SPOT; g = grids[0]
        m = np.zeros((h, w), np.uint8); cv2.circle(m, (sx - x0, sy - y0), sr, 1, -1)
        fix = cv2.inpaint(np.clip(g[..., :3], 0, 255).astype(np.uint8), m, 5, cv2.INPAINT_TELEA).astype(np.float32)
        k = np.clip(cv2.GaussianBlur(m.astype(np.float32), (0, 0), 2.0), 0, 1)[..., None]
        g[..., :3] = g[..., :3] * (1 - k) + fix * k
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
    # perpanjangan ke atas searah lengan (siluetnya digeser, jadi tak ada potongan kotak yang menyembul), hanya di balik baju
    j = JOINTS[side]; slope = (j[2] - j[0]) / float(j[3] - j[1])
    ua = grids[0][..., 3] > 200; cx = np.where(ua.any(axis=0))[0]
    tops = np.array([np.argmax(ua[:, c]) for c in cx]); inner = tops[len(tops) // 10: -len(tops) // 10]
    r0 = int(inner.max()) + 5
    ref = a[r0:r0 + 6].mean(axis=0)
    xl, xr = row_edges(a[..., 3])
    def outline(e):
        """Garis tepi diteruskan ke atas dari baris tempat tepi samping mulai (di atasnya tepi potong yang miring)."""
        first = int(np.argmax(~np.isnan(e)))
        start = next(r for r in range(first, r0 + 60) if abs(e[r] - e[r + 6]) < 2.0)
        fr = np.arange(start + 2, start + 50)
        return np.polyval(np.polyfit(fr, e[fr], 1), rows)
    pl, pr = outline(xl), outline(xr)
    ext = np.zeros_like(a)
    for r in range(0, r0 + 14):
        u = (cols - pl[r]) / max(pr[r] - pl[r], 1.0)
        xs_ = np.float32(xl[r0 + 2] + np.clip(u, 0.0, 1.0) * (xr[r0 + 2] - xl[r0 + 2]))
        ext[r] = cv2.remap(ref[None].astype(np.float32), xs_.reshape(1, -1), np.zeros((1, w), np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)[0]
        ext[r, :, 3] = 255.0 * np.clip(cols - pl[r] + 0.5, 0, 1) * np.clip(pr[r] + 0.5 - cols, 0, 1)
    cl_img, clx, cly = clothes_front()
    cl = on_grid(np.array(cl_img)[..., 3].astype(np.float32), clx, cly, w, h, x0, y0)
    hidden = cv2.erode((cl > 248).astype(np.uint8), np.ones((5, 5), np.uint8))
    hidden = np.maximum(hidden, cv2.dilate((cl > 128).astype(np.uint8), np.ones((HEM_FILL, 3), np.uint8), anchor=(1, HEM_FILL - 1))).astype(np.float32)
    # tepi potong atas gambar (bergaris terang) diganti seluruhnya oleh perpanjangan; di luar baju bentuk aslinya dipertahankan
    cut_ = np.polyfit(cx[len(cx) // 8: -len(cx) // 8], tops[len(cx) // 8: -len(cx) // 8], 1)   # garis potong atas (miring lurus)
    top_ = np.minimum(np.polyval(cut_, np.arange(w)) + 11.0, r0 + 10)           # tepi samping di bawah garis itu tetap asli
    f = np.clip((top_[None, :] - np.arange(h)[:, None]) / 5.0, 0, 1)             # 1 = pakai perpanjangan
    allow = np.maximum(hidden, np.clip(a[..., 3] / 255.0, 0, 1))
    ea = ext[..., 3] * allow
    new_a = a[..., 3] * (1 - f) + ea * f
    wa_ = a[..., 3] * (1 - f); wb_ = ea * f
    rgb = (a[..., :3] * wa_[..., None] + ext[..., :3] * wb_[..., None]) / np.maximum(wa_ + wb_, 1e-3)[..., None]
    a = np.dstack([rgb, new_a]).astype(np.float32)
    return a, x0, y0


def arm_back():
    """Lengan layar kanan (di belakang badan): satu lapis utuh."""
    return crop_visible(*arm_merged("R"))


def arm_front(top):
    """Lengan layar kiri: salinan atas (di balik lengan baju) dan salinan bawah (di depan badan) dari SATU gambar utuh yang sama,
    saling menumpuk jauh sehingga tak ada sambungan."""
    a, x, y = arm_merged("L"); rows = np.arange(a.shape[0])[:, None] + y
    a[..., 3] *= (rows <= ARM_SPLIT[1]) if top else np.clip((rows - ARM_SPLIT[0]) / 24.0, 0, 1)
    return crop_visible(a, x, y)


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


def eyes(side, tag):
    return [
        (f"eyewhite-{tag}", lambda: eye_white(side), f"eyeWhite{tag.upper()}"),
        (f"irides-{tag}", lambda: iris(side), f"iris{tag.upper()}"),
        (f"facedetail-{tag} 4", lambda: eye_lower(side), f"lid{tag.upper()}"),     # batas bawah putih mata saat menoleh
        (f"eyelash-{tag}", lambda: eye_upper(side), None),
        (f"facedetail-{tag} 5", lambda: eye_crease(side), None),
    ] + [(f"facedetail-{tag} {11 + i}" if c < 1.0 else f"facedetail-{tag} 6", (lambda c=c: blink_frame(side, c)), f"blink{tag.upper()}")
         for i, c in enumerate(BLINK_AT)]


# ----------------------------------------------------------------------------------------------- mulut
def line_y(xs):
    """Garis bibir saat tertutup (satu garis) pada kolom PSD xs."""
    q = spline(MOUTH_LINE); return np.interp(np.clip(xs, MOUTH_X[0], MOUTH_X[1]), q[:, 0], q[:, 1])


def art_curve(table, xs):
    q = spline(table); return np.interp(xs, q[:, 0], q[:, 1])


def to_art_x(xs): return np.interp(xs, MOUTH_X, ART_X, left=None, right=None) + np.where(xs < MOUTH_X[0], xs - MOUTH_X[0], 0) + np.where(xs > MOUTH_X[1], xs - MOUTH_X[1], 0)


def art_features():
    """Gambar setengah terbuka artist di kotak mulut + peta seberapa beda tiap titiknya dari kulit wajah bersih (0..1)."""
    x, y, x1, y1 = MOUTH_BOX
    art, ax, ay = L("Mouth_L40_Artist")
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
    shift = np.maximum(shift, curve_at(MOUTH_DEPTH, xs) * 0.8)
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
    span = np.clip(1.0 - ((xs - 1566.0) / 52.0) ** 2, 0, 1)
    tint = np.clip(1.0 - np.abs(d - 5.0 - 2.0 * span[None, :]) / (3.0 + 5.0 * span[None, :]), 0, 1) * span[None, :] ** 0.6 * 0.62
    rgb = skin * (1 - tint[..., None]) + np.array(LIP_TINT, np.float32) * tint[..., None]
    rgb = rgb * (1 - km[..., None]) + col * km[..., None]
    band = np.clip((rows - (mid[None, :] - 4.0)) / 2.0, 0, 1) * np.clip((mid[None, :] + 5.0 - rows) / 2.0, 0, 1)
    band *= (np.clip((xs - (MOUTH_X[0] + 4)) / 8.0, 0, 1) * np.clip(((MOUTH_X[1] - 4) - xs) / 8.0, 0, 1))[None, :]
    alpha = np.maximum(np.maximum(np.clip(km * 1.4, 0, 1), np.clip(tint * 2.2, 0, 1)), band)
    return crop_visible(np.dstack([rgb, alpha * 255.0]), x, y)


def _palette():
    """Warna rongga & lidah dari gambar setengah terbuka artist."""
    a, ax, ay = L("Mouth_L40_Artist"); a = np.array(a).astype(np.float32)
    def box(x0, y0, x1, y1): return a[y0 - ay:y1 - ay, x0 - ax:x1 - ax, :3].reshape(-1, 3)
    d = box(1604, 1186, 1620, 1194); d = d[lum(d) < 90]
    t = box(1535, 1192, 1590, 1202); t = t[(lum(t) > 100) & (lum(t) < 190)]
    return np.median(d, axis=0), np.median(t, axis=0)


MOUTH_LEVEL_DEG = 5.0       # garis bibir di gambar asli miring (sudut kanan-layar lebih tinggi); saat mulut terbuka lebar kemiringan itu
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
    x0, x1 = int(MOUTH_X[0]) - 2, int(MOUTH_X[1]) + 3; y0, y1 = 1160, 1225
    xs = x0 + (np.arange((x1 - x0) * S_) + 0.5) / S_; ys = (y0 + (np.arange((y1 - y0) * S_) + 0.5) / S_)[:, None]
    mid = line_y(xs); d = curve_at(MOUTH_DEPTH, xs) * (xs > MOUTH_DEPTH[0][0]) * (xs < MOUTH_DEPTH[-1][0])
    top = mid - 0.5; bottom = mid + d
    cover = np.clip((ys - top[None, :]) * S_ / 2, 0, 1) * np.clip((bottom[None, :] - ys) * S_ / 2, 0, 1) * (d > 0.4)[None, :]
    t = np.clip((ys - mid[None, :]) / np.maximum(d[None, :], 1e-3), 0, 1)
    dark, tongue = _palette()
    u = np.clip((xs - 1558.0) / 50.0, -1.6, 1.6)
    ttop = 0.38 + 0.34 * u * u
    tw = np.clip((t - ttop[None, :]) / 0.06, 0, 1) * np.clip((1612.0 - xs - 6.0 * t) / 5.0, 0, 1)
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
    x0, x1 = int(TEETH_X[0]), int(TEETH_X[1]); y0, y1 = 1155, 1205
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
    a_, ax, ay = L("Mouth_L40_Artist"); a_ = np.array(a_).astype(np.float32)
    box = a_[1179 - ay:1186 - ay, 1550 - ax:1600 - ax, :3].reshape(-1, 3)
    base = np.median(box[lum(box) > 200], axis=0)
    d = np.clip((bottom[None, :] - ys) / 9.0, 0, 1)
    shade = 1.0 - 0.16 * np.clip((d - 0.5) / 0.5, 0, 1) - 0.2 * np.clip((np.abs(u) - 0.45) / 0.55, 0, 1)[None, :]
    edge = np.clip(1.0 - (bottom[None, :] - ys) / 1.0, 0, 1)
    rgb = base[None, None, :] * shade[..., None] * (1 - 0.18 * edge[..., None])
    a = np.dstack([rgb * cover[..., None], cover * 255.0]).astype(np.float32)
    a = cv2.resize(a, (x1 - x0, y1 - y0), interpolation=cv2.INTER_AREA)
    al = a[..., 3:4]; a[..., :3] = np.where(al > 0.5, a[..., :3] * 255.0 / np.maximum(al, 0.5), 0)
    return crop_visible(a, x0, y0)


# ----------------------------------------------------------------------------------------------- wajah, leher, baju
def cut_stub(a, x, y):
    """Potongan pendek garis leher yang menempel di bawah sambungan telinga-rahang dibuang: kalau ikut kepala, saat miring ia lepas
    dari garis leher (garis ganda / celah). Garis itu sudah digambar utuh pada lapis leher."""
    h, w = a.shape[:2]; x0, y0 = EAR_STUB_BOX
    m = np.zeros((60, 60), np.float32); f = fill_poly(EAR_STUB, x0, y0, 60, 60); m[:f.shape[0], :f.shape[1]] = f
    g = on_grid(m, x0, y0, w, h, x, y)
    a[..., 3] *= 1.0 - g


def ear():
    img, x, y = L("Ear_L"); a = np.array(img).astype(np.float32); cut_stub(a, x, y)
    return crop_visible(a, x, y)


_face = None
_FACE_RF = None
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
    """Face bersih + kulit di BALIK alis diisi ulang (sisa bentuk alis & bayangan yang menempel di bawahnya tampak begitu alis bergerak).
    Semua pemakai Face (lapis wajah, bingkai kedip, dsb.) memakai versi yang sama supaya warnanya tetap cocok."""
    global _FACE_RF
    if _FACE_RF is None:
        from brow_refill import refill_behind_brows
        img, x, y = _face_clean_raw()
        _FACE_RF = refill_behind_brows(img, x, y, [L("Eyebrow_L"), L("Eyebrow_R")], grow=BROW_RF[0], down=BROW_RF[1], ink_lum=110.0)
        _FACE_RF = (brow_shade_flat(_FACE_RF[0], x, y),) + tuple(_FACE_RF[1:])
    return _FACE_RF[0].copy(), _FACE_RF[1], _FACE_RF[2]

def _face_clean_raw():
    """Face tanpa noda abu di sudut luar mata kanan-layar (tampak saat berkedip) dan tanpa bekas mulut/dagu terbuka."""
    global _face
    if _face is not None: return _face[0].copy(), _face[1], _face[2]
    img, x, y = L("Face"); a = np.array(img).astype(np.float32)
    def edge(row):                                                              # posisi tepi wajah sub-piksel (dari cakupan alpha)
        line = a[row - y, :, 3]; last = int(np.where(line > 200)[0].max())
        return x + last - 4 + float(np.clip(line[last - 4:last + 8] / 255.0, 0, 1).sum()) - 1.0
    rows = np.arange(SMUDGE_ROWS[0] - 12, SMUDGE_ROWS[1] + 12)
    exs = np.array([edge(r_) for r_ in rows], np.float32)
    exs = cv2.GaussianBlur(exs.reshape(-1, 1), (0, 0), sigmaX=0.01, sigmaY=4.0)[:, 0]   # tepi halus (tak bertangga)
    D = SMUDGE_D; ds = np.arange(0, D + 6)
    profiles = []
    for ref_y in SMUDGE_REFS:                                                   # satu baris bersih di atas & di bawah noda
        ref = a[ref_y - y - 2:ref_y - y + 3].mean(axis=0)
        profiles.append(np.stack([np.interp(edge(ref_y) - ds, np.arange(ref.shape[0]) + x, ref[:, ch]) for ch in range(3)], axis=1))
    for row in range(SMUDGE_ROWS[0], SMUDGE_ROWS[1]):
        ex = float(exs[row - rows[0]]); t = (row - SMUDGE_REFS[0]) / float(SMUDGE_REFS[1] - SMUDGE_REFS[0])
        prof = profiles[0] * (1 - t) + profiles[1] * t
        w_row = min(1.0, (row - SMUDGE_ROWS[0]) / 5.0, (SMUDGE_ROWS[1] - row) / 5.0)
        for c in range(int(ex) - D - 1 - x, int(ex) + 1 - x):
            d = ex - (c + x)                                                    # jarak dari tepi; px terluar = garis tepi asli
            k = w_row * float(np.clip(min((d - SMUDGE_KEEP + 1) / 1.5, (D + 1 - d) / 14.0), 0, 1))
            if k <= 0: continue
            col = np.array([np.interp(d, ds, prof[:, ch]) for ch in range(3)])
            a[row - y, c, :3] = a[row - y, c, :3] * (1 - k) + col * k
    # bekas mulut: isian harmonik (rata & mulus) dari kulit di sekelilingnya
    bx0, by0, bx1, by1 = 1462, 1122, 1672, 1304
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
    # sambungan telinga: tepi kiri wajah berpiksel terang (garis putih tipis) -> warna diambil dari kulit di sebelah dalamnya
    for row in range(EAR_SEAM[0], EAR_SEAM[1]):
        cols = np.where(a[row - y, EAR_SEAM[2] - x:EAR_SEAM[3] - x, 3] > 40)[0]
        if not len(cols): continue
        c = int(cols.min()) + EAR_SEAM[2] - x
        ref = a[row - y, c + 8:c + 11, :3].mean(axis=0)
        k = np.clip((c + 8 - np.arange(c - 1, c + 8)) / 3.0, 0, 1)[:, None]
        a[row - y, c - 1:c + 8, :3] = a[row - y, c - 1:c + 8, :3] * (1 - k) + ref * k
        a[row - y, c:c + 3, 3] *= np.array((0.45, 0.75, 0.92))
    cut_stub(a, x, y)
    _face = (Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"), x, y)
    return _face[0].copy(), x, y


def face_head():
    img, x, y = face_clean()
    return crop_visible(np.array(img).astype(np.float32), x, y)


def collar_mask(w, h, x0, y0, grow=0):
    m = fill_poly(COLLAR_IN, x0, y0, w, h)
    if grow: m = cv2.dilate(m, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (grow * 2 + 1,) * 2))
    return m


def clothes_front():
    """Baju depan: tanpa bagian dalam kerah (bagian itu berada di BELAKANG leher)."""
    img, x, y = clothes_full(); a = np.array(img).astype(np.float32)
    a[..., 3] *= 1.0 - collar_mask(img.width, img.height, x, y)
    return crop_visible(sleeve_hem(a, x, y), x, y)                           # tepi bawah lengan baju layar kiri dirapikan


def sleeve_hem(a, x, y):
    """Tepi bawah lengan baju layar kiri di gambar berupa serpihan putus-putus dengan celah ke lengan: dipotong mengikuti satu
    kurva halus dan diberi garis tipis (lengan di bawahnya diteruskan oleh arm_merged)."""
    hx0, hy0 = int(HEM_LINE[0][0]) - 4, 2300; hx1, hy1 = int(HEM_LINE[-1][0]) + 4, 2445; w, h = hx1 - hx0, hy1 - hy0
    box = a[hy0 - y:hy1 - y, hx0 - x:hx1 - x]
    q = spline(HEM_LINE); cols = np.arange(w) + hx0; rows = np.arange(h)[:, None] + hy0
    yl = np.interp(cols, q[:, 0], q[:, 1])
    span = (np.clip((cols - HEM_LINE[0][0]) / 3.0 + 1, 0, 1) * np.clip((HEM_LINE[-1][0] - cols) / 3.0 + 1, 0, 1))[None, :]
    cut = np.clip(rows - yl[None, :] + 0.5, 0, 1) * span
    near = np.clip((rows - (yl[None, :] - 16.0)) / 2.0, 0, 1) * (1 - np.clip(rows - yl[None, :] + 0.5, 0, 1)) * span
    cloth = (box[..., 3] > 200) & (lum(box) > 225) & (box[..., 0] - box[..., 2] <= 7)
    rgb = cv2.inpaint(np.clip(box[..., :3], 0, 255).astype(np.uint8), (~cloth).astype(np.uint8), 5, cv2.INPAINT_TELEA).astype(np.float32)
    fix = ((near > 0) & ~cloth)[..., None]
    box[..., :3] = np.where(fix, rgb, box[..., :3]); box[..., 3] = np.maximum(box[..., 3], near * 255.0)
    box[..., 3] *= 1.0 - cut
    k = 6; ln = np.zeros((h * k, w * k), np.uint8)
    cv2.polylines(ln, [np.stack([(q[:, 0] - hx0) * k, (q[:, 1] - 1.4 - hy0) * k], 1).astype(np.int32)], False, 255, int(HEM_W * k), cv2.LINE_AA)
    cov = cv2.resize(ln, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32)[..., None] / 255.0 * (box[..., 3:4] > 40)
    cov = cov * np.clip((cols - HEM_LINE[0][0] - 2.0) / 22.0, 0, 1)[None, :, None]       # pangkal garis meruncing halus
    box[..., :3] = box[..., :3] * (1 - cov * 0.85) + np.array(HEM_INK, np.float32) * cov * 0.85
    return a



def collar_back():
    """Bagian dalam kerah (gambar artist), sedikit melebar ke balik kerah depan."""
    img, x, y = clothes_full(); a = np.array(img).astype(np.float32)
    a[..., 3] *= collar_mask(img.width, img.height, x, y, grow=5)
    return crop_visible(a, x, y)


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


def neck_body():
    """Leher satu lapis: gambar Neck, dipanjangkan ke balik wajah (atas) dan ke balik kerah depan (bawah), garis tepi mulus."""
    img, x, y = L("Neck"); x0, y0, x1, y1 = NECK_BOX; w, h = x1 - x0, y1 - y0
    b_ = on_grid(np.array(img).astype(np.float32), x, y, w, h, x0, y0)
    cols = np.arange(w) + x0; rows = np.arange(h)[:, None] + y0
    tx, ty, tr = NECK_TICK
    spot = ((cols[None, :] - tx) ** 2 + (rows - ty) ** 2 <= tr * tr) & (lum(b_) < 185) & (b_[..., 3] > 200)
    if spot.any():
        spot = cv2.dilate(spot.astype(np.uint8), np.ones((3, 3), np.uint8))
        b_[..., :3] = cv2.inpaint(np.clip(b_[..., :3], 0, 255).astype(np.uint8), spot, 4, cv2.INPAINT_TELEA).astype(np.float32)
    # ke atas: baris bersih diteruskan (tersembunyi di balik wajah)
    top = 1156 - y0
    ref = b_[top:top + 6].mean(axis=0)
    upper = (rows < 1156) & (cols[None, :] >= JAW_X[0]) & (cols[None, :] <= JAW_X[1])
    b_ = np.where(upper[..., None], np.broadcast_to(ref[None, :, :], b_.shape), b_)
    b_[..., 3] = np.where(upper & (rows >= 1068), 255.0, b_[..., 3])
    b_[..., 3] = np.where(rows < 1068, 0.0, b_[..., 3])
    # ke bawah: daerah sampai NECK_UNDER px di balik kerah depan dibuat padat (tepi bawah asli lembut -> menembus kerah dalam)
    under = collar_mask(w, h, x0, y0, grow=NECK_UNDER) > 0.5
    solid = b_[..., 3] >= 250
    zone = under & (rows >= 1322) & (cols[None, :] >= JAW_X[0] + 1) & (cols[None, :] <= JAW_X[1])   # seluruh dalam kerah di antara garis tepi leher
    need = zone & ~solid
    skin_src = solid & (lum(b_) > 120)
    known = cv2.erode(skin_src.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    hole = (zone | need) & ~known
    rgb = cv2.inpaint(np.clip(b_[..., :3], 0, 255).astype(np.uint8), (hole | (~known & (cv2.dilate(zone.astype(np.uint8), np.ones((9, 9), np.uint8)) > 0))).astype(np.uint8), 7, cv2.INPAINT_TELEA).astype(np.float32)
    b_[..., :3] = np.where(need[..., None], rgb, b_[..., :3]); b_[..., 3] = np.where(zone, 255.0, b_[..., 3])
    # sisa tepi lembut di luar daerah itu dibuang
    b_[..., 3] = np.where((rows > 1330) & ~zone & ~solid, 0.0, b_[..., 3])
    b_ = shadow_under_jaw(b_)
    b_ = edge_outline(b_, OUTLINE_R, 1, 14.0, thick=3.0)
    # sisa anti-alias garis asli tepat di dalam garis baru (tampak sebagai garis putus-putus) diganti warna kulit di sebelahnya
    xe = np.interp(rows[:, 0], [q[1] for q in OUTLINE_L], [q[0] for q in OUTLINE_L])
    for r in range(h):
        if not (1135 <= r + y0 <= 1345): continue
        c = int(round(xe[r])) - x0
        src = b_[r, c + 10:c + 13, :3].mean(axis=0)
        k = np.clip((c + 10 - np.arange(c - 1, c + 10)) / 2.0, 0, 1)[:, None]
        b_[r, c - 1:c + 10, :3] = b_[r, c - 1:c + 10, :3] * (1 - k) + src * k
        b_[r, c:c + 10, 3] = 255.0
    b_ = edge_outline(b_, OUTLINE_L, -1, 14.0)
    return crop_visible(b_, x0, y0)


def highlight_dot(side):
    """Titik-titik kilap bulat (kilap besar + kilap kecil); serpihan tipis lain dibuang."""
    img, x, y = L(f"Eye_Highlight_{side}"); a = np.array(img).astype(np.float32)
    n, lab, st, _ = cv2.connectedComponentsWithStats((a[..., 3] > 40).astype(np.uint8), 8)
    keep = [i for i in range(1, n) if st[i, 4] >= 20 and st[i, 4] / float(max(st[i, 2], st[i, 3]) ** 2) > 0.35]
    a[..., 3] *= cv2.dilate(np.isin(lab, keep).astype(np.uint8), np.ones((3, 3), np.uint8))
    return crop_visible(a, x, y)


# ----------------------------------------------------------------------------------------------- susunan (bawah -> atas)
def S(name, src, role=None):
    return (name, (lambda: L(src)), role)


STACK = (
    [S("facedetail 2", "Hair_Back_Fill"),
     # lengan layar kanan: di BELAKANG badan
     ("handwear-l 1", arm_back, "armL"),
     ("handwear-r 1", lambda: arm_front(True), "armR"),               # lengan atas layar kiri: di balik lengan baju
     ("topwear 5", collar_back, None),                                 # bagian dalam kerah (di balik leher)
     ("topwear 3", neck_body, "neckBend"),
     ("topwear 1", clothes_front, "clothes"),
     ("facedetail-r 2", ear, None),
     ("face", face_head, "face")]
    + eyes("R", "l") + eyes("L", "r")
    + [("facedetail 10", lambda: mouth_level(lower_lip()), "mouthLower"),
       ("facedetail 11", lambda: mouth_level(mouth_open()), "mouthCavity"),
       ("facedetail 14", lambda: mouth_level(mouth_teeth()), "mouthTeeth"),
       ("facedetail 16", lambda: mouth_level(upper_lip()), "mouthRef"),
       S("eyebrow-l", "Eyebrow_R"), S("eyebrow-r", "Eyebrow_L"),
       ("handwear-r 2", lambda: arm_front(False), "armR"),
       ("facedetail-r 3", lambda: cleaned("Hair_Side_L"), "hair"),
       ("facedetail 18", lambda: hair_front(True), None),
       ("facedetail 20", hair_front, "hair"),
       S("facedetail 21", "Hair_Top")]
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

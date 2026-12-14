"""
Merakit PSD khusus Cubism/PSD2Live untuk karakter "MCF#3" (Assets/Design/Live2D/MCF#3/MCF#3.psd): anak perempuan berhijab,
seragam SD lengan panjang & rok panjang, tampak 3/4 menghadap KANAN layar, tangan kanan-layar terulur terbuka.
 - Layer dibaca langsung dari PSD user (TIDAK diubah) dan di-cache di Tools/Live2DCubism/work/mcf3.
 - Akhiran _L = layar KIRI = karakter kanan ("-r").
 - Mata digambar dari geometri, kedip antar-lengkung (sama dengan karakter MCF lain).
 - Mulut bawaan PSD tersenyum TERTUTUP: bibir bawah & garis asli dipakai apa adanya; rongga, lidah, gigi dibuat (tak ada gambar
   acuan terbuka di PSD).
 - Hijab (di PSD satu lapis dengan baju) DIPISAH: hijab ikut kepala di sekitar wajah dan ikut badan di ujung juntaian
   (peran `braid` tanpa ayunan); kemeja diteruskan sedikit ke balik juntaian.
 - Garis tepi baju & tangan cacat dari upscale AI -> digambar ulang (`lineart.reline`), garis hitam tebal seperti gambarnya.
 - Lengan tertutup lengan baju panjang: hanya TANGAN yang bergerak (berputar di pergelangan).
Hasil: out/MCF3_Cubism.psd dan out/MCF3_roles.json.
"""
import json, os
import cv2
import numpy as np
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

from lineart import reline

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Design", "Live2D", "MCF#3", "MCF#3.psd")
WORK = os.path.join(ROOT, "Tools", "Live2DCubism", "work", "mcf3")
OUT = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "MCF3_Cubism.psd")
ROLES = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "MCF3_roles.json")

CX, CY, CW, CH = 49, -60, 2702, 5400               # kotak sama dengan MCM#1-3: skala anak-anak sebanding
SCALE = float(os.environ.get("L2D_SCALE", "0.55"))
W, H = round(CW * SCALE), round(CH * SCALE)
LID_LUM = 110.0                                    # goresan kelopak (tinta gelap)

# ------------------------------------------------------------------------------------------- mulut (px PSD)
MOUTH_X = (1430.0, 1612.0)
MOUTH_LINE = ((1430, 1392), (1445, 1400.4), (1461, 1405.6), (1480, 1409.8), (1500, 1412.8), (1520, 1414.6), (1541, 1415), (1560, 1413.6), (1579, 1409.8), (1595, 1403.8), (1606, 1397.6), (1612, 1393))
MOUTH_DEPTH = ((1436, 0.5), (1450, 9.5), (1470, 18), (1495, 24.5), (1520, 28), (1545, 28), (1566, 24.5), (1584, 18), (1599, 9.5), (1608, 0.5))
MOUTH_EDGE = (14.0, 6.0, 6.0); MOUTH_EDGE_W = 3.2
TEETH_X = (1458.0, 1588.0)
MOUTH_BOX = (1385, 1340, 1655, 1500)
LINE_INK = (8, 4, 4)
MOUTH_DARK = (92, 36, 36); MOUTH_TONGUE = (214, 124, 116); TOOTH = (253, 250, 246)
TONGUE_CX, TONGUE_HW, DARK_CORNER = 1526.0, 62.0, 1584.0    # pusat & setengah lebar lidah; sudut KANAN rongga gelap mulai kolom ini

# ------------------------------------------------------------------------------------------- wajah
SMUDGE_RANGES = ((1106, 1202, 1092, 1216), (1030, 1070, 1018, 1080))   # (baris awal, akhir, acuan atas, bawah): sisa bulu mata di tepi KANAN wajah
SMUDGE_D = 34

JAW_STUB = ((1124, 1353), (1151.5, 1353), (1154, 1380), (1152, 1392), (1136, 1380), (1124, 1360))   # potongan garis di bawah sambungan telinga
JAW_LINE_ZONE = ((1128, 1318), (1166, 1318), (1186, 1372), (1214, 1420), (1244, 1452), (1290, 1494), (1312, 1512), (1294, 1530), (1262, 1508), (1226, 1474), (1186, 1430), (1150, 1378), (1128, 1348))
JAW_LINE_END = 1508
JAW_BACK = ((1118, 1318), (1176, 1318), (1214, 1396), (1262, 1458), (1248, 1486), (1196, 1440), (1146, 1390), (1118, 1352))
JAW_SHADE = (222, 162, 139); SKIN = (252, 214, 190)
FACE_SKIP = 12                                      # tepi hijab sejauh ini dari wajah tidak digarisi (garis wajah di atasnya)
FACE_UNDER = 22                                     # wajah diteruskan sejauh ini ke balik hijab
OUTLINE_NEAR = 8; OUTLINE_FADE = 6; OUTLINE_BAND = 10.0   # garis tepi wajah (pita selebar ini) dalam jarak NEAR dari hijab dihapus, memudar sepanjang FADE

# ------------------------------------------------------------------------------------------- mata (bentuk dari gambar asli)
EYE_GEO = {
    "L": {"top": ((1297.1, 1150), (1304.3, 1140), (1314.3, 1131.4), (1325.7, 1123), (1340, 1117), (1354, 1114), (1368.6, 1113.4), (1383, 1114), (1397, 1116.4), (1408.6, 1119.4), (1420, 1124), (1431.4, 1131.4), (1443, 1141), (1451.4, 1153), (1453.8, 1161)),
          "low": ((1297.1, 1150), (1297.9, 1158.6), (1300.7, 1168.6), (1304.3, 1177), (1308.6, 1184), (1314.3, 1191.4), (1320, 1196.4), (1328.6, 1200.7), (1340, 1205.7), (1354, 1209), (1368.6, 1211), (1383, 1211.4), (1397, 1210.7), (1411.4, 1209), (1425.7, 1205.7), (1437, 1201.4), (1445.7, 1194.3), (1450.7, 1185.7), (1453.4, 1175.7), (1453.8, 1161)),
          "lid": ((1262, 1139), (1275, 1135), (1287, 1128.6), (1295, 1122.6), (1303, 1115), (1311.4, 1110), (1325.7, 1103), (1340, 1097), (1354, 1094), (1368.6, 1093), (1383, 1093.8), (1397, 1096), (1411.4, 1100.4), (1425.7, 1108.6), (1435.7, 1117), (1444.3, 1128.6), (1451.4, 1140), (1455.7, 1150), (1458, 1158.6)),
          "tail": ((1458, 1158.6), (1455, 1159.5), (1453.8, 1161)),
          "wedge": ((1297.5, 1151.4), (1298.6, 1163), (1301.4, 1171.4), (1305.4, 1179.6), (1295.7, 1173), (1288.6, 1164.3), (1281.4, 1154.3), (1271.4, 1148.6), (1260.5, 1139.5)), "line": (1322, 1414)},
    "R": {"top": ((1610, 1163), (1613.8, 1156), (1618.8, 1148.8), (1625, 1140), (1635, 1130), (1647.5, 1121), (1660, 1115.6), (1672.5, 1113.6), (1685, 1114.4), (1697.5, 1118), (1707.5, 1126), (1713.8, 1137.5), (1716.9, 1150), (1716.5, 1163)),
          "low": ((1610, 1163), (1610, 1172.5), (1612.5, 1183.8), (1617.5, 1193.8), (1625, 1202.5), (1635, 1207.5), (1647.5, 1209.6), (1660, 1210), (1672.5, 1209.4), (1685, 1206.9), (1695, 1202.5), (1702.5, 1197.5), (1708.8, 1188.8), (1712.5, 1178.8), (1715.6, 1170), (1716.5, 1163)),
          "lid": ((1608.5, 1163), (1612.5, 1152.5), (1618.8, 1142.5), (1627.5, 1130), (1637.5, 1117.5), (1647.5, 1108.8), (1660, 1102.5), (1672.5, 1099.4), (1685, 1098.8), (1697.5, 1102), (1707.5, 1106), (1717.5, 1113.8), (1727, 1119.5), (1735, 1130), (1741, 1142)),
          "tail": ((1741, 1142), (1735, 1148.8), (1730, 1155), (1722.5, 1167.5), (1716.2, 1176), (1713.4, 1178.8), (1715.6, 1171), (1716.7, 1163.6)), "wedge": (), "line": (1630, 1703)},
}
LID_CORNER = {"L": (1256, 1306), "R": (1708, 1746)}   # kolom sudut luar (baji) di tiap mata
WEDGE_FIRST = {"L": ((1297.1, 1150),), "R": ((1741, 1142), (1716.5, 1163))}
LID_CLOSED = {   # tepi bawah bulu mata tertutup (gambar artist)
    "L": ((1253.6, 1163), (1268.6, 1175), (1283, 1180.8), (1297, 1183.4), (1308.6, 1188.6), (1325.7, 1196.9), (1340, 1200.7), (1354, 1203), (1368.6, 1203.9), (1383, 1203), (1397, 1201), (1411.4, 1196.9), (1425.7, 1191), (1437, 1187), (1445.7, 1186), (1458, 1189)),
    "R": ((1602.5, 1191), (1611, 1190), (1620, 1192.5), (1630, 1197.5), (1641, 1202), (1653.8, 1205), (1666, 1206.6), (1678.8, 1206), (1691, 1205.4), (1703.8, 1202.5), (1716, 1198.8), (1727.5, 1194))}
LID_OPEN_ENDS = {   # tepi bawah kelopak terbuka di luar bukaan mata: (sisi kiri bukaan, sisi kanan bukaan)
    "L": (((1262, 1140), (1276, 1143), (1290, 1148)), ((1455, 1160), (1458.5, 1159))),
    "R": (((1601, 1170), (1607, 1166)), ((1722, 1157), (1741, 1142)))}
SCLERA = (254, 254, 254); SCLERA_SHADE = (203, 204, 210); SCLERA_CORNER = (244, 243, 243)
SCLERA_BAND = (19.0, 4.0)                           # tebal bayangan kelopak pada putih mata, lebar peralihan
LID_TOP_INK = (2, 2, 2); LID_LOW_INK = (6, 4, 4)
CHEEK_GLINTS = ()
LASH_MARGIN = 21; WEDGE_MARGIN = 17
CLOSED_TOP = 1100                                   # baris teratas gambar mata tertutup artist yang dipakai
CLOSED_ERASE = {"L": ((1285, 1070), (1470, 1070), (1470, 1154), (1445, 1154), (1425, 1132), (1380, 1114), (1335, 1124), (1296, 1134)),
                "R": ((1575, 1070), (1700, 1070), (1700, 1150), (1660, 1158), (1625, 1178), (1612, 1182), (1575, 1182))}   # lipatan pada gambar tertutup
IRIS_DISC = {"L": (1369.6, 1161.5, 49.6, 49.5), "R": (1652.0, 1164.0, 36.8, 46.5)}   # (cx, cy, rx, ry)
IRIS_TOP_N = {"L": 2.2, "R": 2.2}
IRIS_DARK = (4, 3, 4)
INNER_LIMIT = {}
LASH_TRIM = False
LID_ART_LUM = (36.0, 20.0)
CORNER_CUT = {}
LOWER_INK = (10, 6, 6)
LOWER_W = 5.6
LID_THICK = 17.0                                    # tebal bulan sabit bulu mata saat hampir tertutup
BLINK_AT = [0.2, 0.42, 0.64, 0.83, 1.0]
BLINK_SHADE = 0.45

# ------------------------------------------------------------------------------------------- hijab, baju, tangan
HIJAB_AREA = ((787, 1846), (812, 1800), (850, 1776), (900, 1779), (960, 1798), (1040, 1838), (1120, 1888), (1200, 1938), (1290, 1985), (1380, 2018), (1450, 2031),
              (1530, 2030), (1600, 2008), (1660, 1966), (1712, 1912), (1750, 1850), (1778, 1790), (1900, 1700), (1900, 520), (1000, 500), (800, 800), (700, 1500), (700, 1800))
HIJAB_GROW = 7                                      # garis tepi bawah juntaian ikut lapis hijab
SHIRT_UNDER = 70                                    # kemeja diteruskan sejauh ini ke balik juntaian
LINE_W = 6.0; LINE_W_SKIN = 4.6; LINE_SMOOTH = 7.0
INKS = ((20, 16, 18), (26, 5, 6), (52, 28, 24))     # (putih, merah, kulit): garis gambar ini hitam
LINE_SKIP = ((0, 4902, 2796, 5100),)                # potongan bawah rok: tidak digarisi

# hijab: baris (ke atas dari sini ikut kepala penuh, ke bawah dari sini ikut badan, ujung)
BRAID_ROWS = (1540, 1790, 4900)

# tangan: pangkal di balik manset, tengah telapak, pangkal jari, ujung jari (px PSD), sudut tambahan saat gestur (derajat)
JOINTS = {"L": [712, 3420, 716, 3570, 722, 3700, 740, 3950, 2], "R": [2165, 2835, 2300, 2905, 2420, 2965, 2600, 3045, 3]}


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
    a = dark_only(a, LID_ART_LUM[0], LID_ART_LUM[1])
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


def lower_stroke(xs, ys, x, y, w, h):
    """Garis kelopak bawah: goresan pekat yang MERUNCING di kedua ujung (gaya gambar ini; memudar membuatnya tampak buram)."""
    t = np.linspace(0, 1, len(xs)); half = 0.5 * LOWER_W * np.clip(np.minimum(t / 0.28, (1 - t) / 0.2), 0.08, 1.0) ** 0.8
    poly = np.vstack([np.stack([xs, ys - half], 1), np.stack([xs[::-1], (ys + half)[::-1]], 1)])
    return fill_poly(poly, x, y, w, h, k=8)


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
    la_, lb_ = EYE_GEO[side]["line"]                                           # garis bawah digambar utuh: tinta asli di bawahnya dibuang
    a[..., 3] *= 1.0 - ((cols > la_ - 3) & (cols < lb_ + 3))[None, :] * (rows > low[None, :] - 9.0)
    a = keep_components(a, min_frac=0.2, near=4)
    la, lb = EYE_GEO[side]["line"]; xs = np.linspace(la, lb, 200); ys = eye_curve(side, "low", xs) + 0.8
    cov = lower_stroke(xs, ys, x, y, w, h)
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
        if c >= 0.4 and LASH_TRIM:                                             # helai tipis lepas di ujung bulu mata jadi kait saat turun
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
            la, lb = EYE_GEO[side]["line"]                                                          # garis kelopak bawah di posisi barunya
            xs = np.linspace(la, lb, 200); ys = np.interp(xs, cols, lower) + 0.8
            cov = lower_stroke(xs, ys, x0, y0, w, h)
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
    """Lengan = satu gambar (atas + bawah + tangan). Hampir seluruhnya di balik lengan baju panjang; garis tepi tangan yang
    tampak digambar ulang (di bawah baju dibiarkan)."""
    parts = [L(f"Arm_Upper_{side}"), L(f"Arm_Lower_{side}"), L(f"Hand_{side}")]
    can, x0, y0 = paste_at(parts)
    a = np.array(can).astype(np.float32)
    cl, cx_, cy_ = clothes_front()
    covered = cv2.erode((np.array(cl)[..., 3] > 250).astype(np.uint8), np.ones((9, 9), np.uint8)) > 0
    a, x0, y0 = reline(a, x0, y0, hidden=(covered, cx_, cy_), width=LINE_W_SKIN, width_skin=LINE_W_SKIN, smooth=4.0, ink=INKS, drop_small=900)
    return crop_visible(a, x0, y0)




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








def mouth_layers():
    """Lapis bibir asli (rona bibir atas & bawah, bayangan dagu) dan garis bibir asli pada kisi MOUTH_BOX."""
    x, y, x1, y1 = MOUTH_BOX; w, h = x1 - x, y1 - y
    lip, lx, ly = L("Mouth_Lip_Lower"); line, nx, ny = L("Mouth_Line_Upper")
    return on_grid(np.array(lip).astype(np.float32), lx, ly, w, h, x, y), on_grid(np.array(line).astype(np.float32), nx, ny, w, h, x, y), x, y, w, h


def upper_lip():
    """Bibir atas = rona di atas garis + garis bibir ASLI; pejal di atas daerah gigi supaya gigi tertutup saat diam."""
    lip, line, x, y, w, h = mouth_layers()
    xs = np.arange(w) + x; rows = np.arange(h)[:, None] + y; mid = line_y(xs)[None, :]
    f, fx, fy = face_clean(); skin = on_grid(np.array(f).astype(np.float32), fx, fy, w, h, x, y)[..., :3]
    la = (lip[..., 3:4] / 255.0)
    rgb = skin * (1 - la) + lip[..., :3] * la
    above = np.clip(mid + 1.0 - rows, 0, 1)
    band = np.clip((rows - (mid - 17.0)) / 3.0, 0, 1) * above
    band = band * (np.clip((xs - (TEETH_X[0] - 10)) / 6.0, 0, 1) * np.clip(((TEETH_X[1] + 10) - xs) / 6.0, 0, 1))[None, :]
    alpha = np.maximum(band, np.clip(lip[..., 3] / 255.0 * 3.0, 0, 1) * above)
    out = Image.fromarray(np.clip(np.dstack([rgb, alpha * 255.0]), 0, 255).astype(np.uint8), "RGBA")
    ink = line.copy(); ink[..., 3] *= np.clip((105.0 - lum(ink)) / 45.0, 0, 1)          # hanya tinta pekat; rona kemerahan & pinggiran krem dibuang
    under = np.clip(2.8 - np.abs(rows - mid - 0.3), 0, 1) * np.clip(np.minimum(xs - MOUTH_X[0] - 8, MOUTH_X[1] - 6 - xs) / 6.0, 0, 1)[None, :]
    out.alpha_composite(Image.fromarray(np.clip(np.dstack([np.broadcast_to(np.array(LINE_INK, np.float32), (h, w, 3)), under * 255.0]), 0, 255).astype(np.uint8), "RGBA"))   # tak ada serpih terang di balik garis
    out.alpha_composite(Image.fromarray(np.clip(ink, 0, 255).astype(np.uint8), "RGBA"))
    return crop_visible(np.array(out).astype(np.float32), x, y)


def lower_lip():
    """Bibir bawah & bayangan dagu ASLI (bagian di bawah garis); di balik garis diisi warna bibir/kulit agar tak ada celah."""
    lip, line, x, y, w, h = mouth_layers()
    xs = np.arange(w) + x; rows = np.arange(h)[:, None] + y; mid = line_y(xs)[None, :]; d = rows - mid
    f, fx, fy = face_clean(); skin = on_grid(np.array(f).astype(np.float32), fx, fy, w, h, x, y)[..., :3]
    la = np.clip(lip[..., 3] / 255.0, 0, 1)
    span = (np.clip(np.minimum(xs - MOUTH_X[0] - 4, MOUTH_X[1] - 4 - xs) / 14.0, 0, 1))[None, :]
    ref_rows = np.clip((line_y(xs) + 18.0 - y).astype(int), 0, h - 1)                   # warna bibir sedikit di bawah garis
    ref = lip[ref_rows, np.arange(w)]; rk = np.clip(ref[:, 3:4] / 255.0, 0, 1)
    tint = skin[ref_rows, np.arange(w)] * (1 - rk) + ref[:, :3] * rk
    tint = cv2.GaussianBlur(tint.reshape(1, -1, 3).astype(np.float32), (0, 0), sigmaX=16.0, sigmaY=0.01)[0]   # tanpa belang tegak
    rgb = skin * (1 - la[..., None]) + lip[..., :3] * la[..., None]
    band = np.clip((d + 4.0) / 2.0, 0, 1) * np.clip((19.0 - d) / 10.0, 0, 1) * span
    rgb = rgb * (1 - band[..., None]) + tint[None, :, :] * band[..., None]
    alpha = np.maximum(np.clip(la * 3.0, 0, 1) * np.clip(d + 1.0, 0, 1), band)
    return crop_visible(np.dstack([rgb, alpha * 255.0]), x, y)


def mouth_open():
    """Rongga mengikuti gambar terbuka artist (atas = garis bibir), lidah besar, sudut kanan gelap, garis tepi bawah tegas."""
    S_ = 4
    x0, x1 = int(MOUTH_X[0]) - 2, int(MOUTH_X[1]) + 3; y0, y1 = int(MOUTH_LINE[0][1]) - 30, int(max(p[1] for p in MOUTH_LINE)) + 45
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
    x0, x1 = int(TEETH_X[0]), int(TEETH_X[1]); y0, y1 = int(MOUTH_LINE[0][1]) - 30, int(max(p[1] for p in MOUTH_LINE)) + 20
    xs = x0 + (np.arange((x1 - x0) * S_) + 0.5) / S_; ys = (y0 + (np.arange((y1 - y0) * S_) + 0.5) / S_)[:, None]
    cx = 0.5 * (x0 + x1); half = 0.5 * (x1 - x0); u = (xs - cx) / half
    slope = np.polyfit(xs, line_y(xs), 2)                                      # senyum: gigi mengikuti satu lengkung landai
    bottom = np.polyval(slope, xs) + 4.5 - 2.6 * u * u - 3.0 * np.clip((np.abs(u) - 0.75) / 0.25, 0, 1) ** 2
    bottom = np.minimum(bottom, line_y(xs) + 2.8)
    top = np.empty_like(xs)
    for i, X in enumerate(xs):
        k = int(X - ux); r = np.where(ua[:, k] > 200)[0] if 0 <= k < ua.shape[1] else []
        lip_top = uy + r.min() if len(r) else line_y(X) - 8
        top[i] = max(lip_top + 2.0, line_y(X) - 12.0)
    cover = ((ys >= top[None, :]) & (ys <= bottom[None, :])).astype(np.float32)
    cover *= np.clip((1.0 - np.abs(u)) / 0.12, 0, 1)[None, :]
    base = np.array(TOOTH, np.float32)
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
def face_under_hijab(a, x, y):
    """Lapis wajah = kepala utuh, hijab DI ATASNYA (seperti PSD asli). Tepi bukaan hijab dekat wajah tidak digambar ulang (piksel asli,
    menempel pada garis wajah). Di sini: potongan garis kecil di bawah telinga dibuang, dan wajah diteruskan beberapa piksel ke balik
    hijab (hanya di tempat yang tertutup hijab) sehingga saat kepala bergerak tak tampak latar di sela wajah-hijab."""
    pad = 40; a = np.pad(a, ((pad, pad), (pad, pad), (0, 0))); x -= pad; y -= pad; h, w = a.shape[:2]
    a[..., 3] *= 1.0 - fill_poly(JAW_STUB, x, y, w, h)
    rows = np.arange(h)[:, None] + y
    hij, hx, hy = split_clothes()[0]; cover = on_grid(np.array(hij)[..., 3].astype(np.float32), hx, hy, w, h, x, y)
    solid = a[..., 3] > 200
    ring = cv2.dilate(solid.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (FACE_UNDER * 2 + 1,) * 2)) > 0
    hidden = cv2.erode((cover > 250).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    union = ((cover > 128) | (a[..., 3] > 128)).astype(np.uint8)
    n_, lab, st, _ = cv2.connectedComponentsWithStats(1 - union, 4)
    slit = np.isin(lab, [i for i in range(1, n_) if st[i, 4] < 400 and st[i, 0] > 0 and st[i, 1] > 0])
    need = ((ring & hidden) | cv2.dilate(slit.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool)) & (a[..., 3] < 250) & (rows > 1000)
    col = np.where((rows > 1270)[..., None], np.array(JAW_SHADE, np.float32), np.array(SKIN, np.float32))
    # perpanjangan di balik hijab diberi WARNA HIJAB di atasnya (bukan warna kulit): kalau tepinya mengintip saat hijab bergeser / tekstur
    # disaring, yang terlihat tetap kain, bukan noda warna kulit yang menempel di hijab
    hcol = np.dstack([on_grid(np.array(hij)[..., c].astype(np.float32), hx, hy, w, h, x, y) for c in range(3)])
    col = np.where((ring & hidden)[..., None], hcol, np.broadcast_to(col, hcol.shape))
    al = a[..., 3:4] / 255.0
    a[..., :3] = np.where(need[..., None], a[..., :3] * al + col * (1 - al), a[..., :3]); a[..., 3] = np.where(need, 255.0, a[..., 3])
    return crop_to(a, x, y)


def crop_to(a, x, y):
    """Kembalikan ke bingkai lapis Face semula."""
    ox, oy = lay["Face"]["x"], lay["Face"]["y"]; w0, h0 = load("Face").size
    return a[oy - y:oy - y + h0, ox - x:ox - x + w0]


_FACE_RF = None
BROW_RF = (14, 60)          # isi ulang di balik alis: pelebaran tapak, panjang pudar ke bawah
BROW_FLAT = (45, 30)        # sisa bayangan merah muda di bawah alis: lebar goresan terbesar yang diratakan (px), jangkauan ke bawah alis (px)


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
        r = refill_behind_brows(img, x, y, [L("Eyebrow_L"), eyebrow_far()], grow=BROW_RF[0], down=BROW_RF[1], ink_lum=110.0)
        _FACE_RF = (brow_shade_flat(r[0], x, y),) + tuple(r[1:])
    return _FACE_RF[0].copy(), _FACE_RF[1], _FACE_RF[2]

def _face_clean_raw():
    """Face tanpa sisa bulu mata di tepi kanan (tampak saat berkedip)."""
    global _face
    if _face is not None: return _face[0].copy(), _face[1], _face[2]
    img, x, y = L("Face"); a = np.array(img).astype(np.float32)
    clean_edge(a, x, y)
    a = face_under_hijab(a, x, y)
    _face = (Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"), x, y)
    return _face[0].copy(), x, y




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
    return np.array(MOUTH_DARK, np.float32), np.array(MOUTH_TONGUE, np.float32)








_clothes = None
_split = None
def split_clothes():
    """Lapis Clothes (+ garis hijab) dipisah menjadi (hijab, kemeja-rok), tepinya digarisi ulang lebih dulu."""
    global _split
    if _split is None:
        img, x, y = L("Clothes"); a = np.array(img).astype(np.float32)
        n_, lab, st, _ = cv2.connectedComponentsWithStats((a[..., 3] < 128).astype(np.uint8), 4)       # lubang kecil di kain ditambal
        h_, w_ = lab.shape
        holes = np.isin(lab, [i for i in range(1, n_) if st[i, 4] < 2500 and st[i, 0] > 0 and st[i, 1] > 0 and st[i, 0] + st[i, 2] < w_ and st[i, 1] + st[i, 3] < h_])
        if holes.any():
            fill = cv2.inpaint(np.clip(a[..., :3], 0, 255).astype(np.uint8), cv2.dilate(holes.astype(np.uint8), np.ones((5, 5), np.uint8)), 4, cv2.INPAINT_TELEA).astype(np.float32)
            grown = cv2.dilate(holes.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
            a[..., :3] = np.where(grown[..., None], fill, a[..., :3]); a[..., 3] = np.where(grown, 255.0, a[..., 3])
        can, ax, ay = paste_at([L(n) for n in ("Arm_Upper_L", "Arm_Lower_L", "Hand_L", "Arm_Upper_R", "Arm_Lower_R", "Hand_R")])
        covered = cv2.erode((np.array(can)[..., 3] > 250).astype(np.uint8), np.ones((9, 9), np.uint8)) > 0      # tepi baju di atas lengan = bukan siluet
        fimg, fx_, fy_ = L("Face"); fa = cv2.dilate((np.array(fimg)[..., 3] > 128).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (FACE_SKIP * 2 + 1,) * 2)) > 0
        hid = np.zeros(a.shape[:2], bool)                                       # tepi hijab dekat wajah = sudah ada garis wajah di atasnya
        hid |= on_grid(covered.astype(np.float32), ax, ay, a.shape[1], a.shape[0], x, y) > 0.5
        hid |= on_grid(fa.astype(np.float32), fx_, fy_, a.shape[1], a.shape[0], x, y) > 0.5
        a, x, y = reline(a, x, y, skip=LINE_SKIP, hidden=(hid, x, y), width=LINE_W, width_skin=LINE_W_SKIN, smooth=LINE_SMOOTH, ink=INKS, drop_small=1500)
        base = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")
        for name in ("Hijab_Shape_2", "Hijab_Shape_1"):
            im_, px, py = L(name); t = Image.new("RGBA", base.size, (0, 0, 0, 0)); t.paste(im_, (px - x, py - y)); base.alpha_composite(t)
        a = np.array(base).astype(np.float32); h, w = a.shape[:2]
        area = fill_poly(HIJAB_AREA, x, y, w, h, k=2)
        area = np.maximum(area, cv2.dilate((area > 0.5).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (HIJAB_GROW * 2 + 1,) * 2)).astype(np.float32))
        hij = a.copy(); hij[..., 3] *= area
        red_ = (a[..., 0] - a[..., 1] > 45) & (np.arange(h)[:, None] + y > 1950)          # puncak dasi milik kemeja, bukan hijab
        hij[..., 3] *= 1.0 - cv2.dilate(red_.astype(np.uint8), np.ones((3, 3), np.uint8))
        shirt = a.copy(); shirt[..., 3] *= 1.0 - np.clip((area - 0.5) * 2.0, 0, 1)
        # kemeja diteruskan ke atas di balik juntaian hijab (warna kain putih dari bawahnya)
        solid = shirt[..., 3] > 245
        grow = cv2.dilate(solid.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (SHIRT_UNDER * 2 + 1,) * 2)) > 0
        rows = np.arange(h)[:, None] + y
        inside = cv2.erode((a[..., 3] > 250).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (29, 29))) > 0   # tak sampai ke siluet luar
        need = grow & (area > 0.5) & inside & ~solid & (rows > 1800)
        known = cv2.erode((solid & (lum(shirt) > 190)).astype(np.uint8), np.ones((9, 9), np.uint8)) > 0
        sub = np.where(need.any(axis=1))[0]
        if len(sub):
            r0, r1 = max(sub.min() - SHIRT_UNDER - 10, 0), min(sub.max() + SHIRT_UNDER + 10, h)
            fill = cv2.inpaint(np.clip(shirt[r0:r1, :, :3], 0, 255).astype(np.uint8), (~known[r0:r1]).astype(np.uint8), 5, cv2.INPAINT_TELEA).astype(np.float32)
            n_r = need[r0:r1]
            shirt[r0:r1, :, :3] = np.where(n_r[..., None], fill, shirt[r0:r1, :, :3]); shirt[r0:r1, :, 3] = np.where(n_r, 255.0, shirt[r0:r1, :, 3])
        _split = (crop_visible(hij, x, y), crop_visible(shirt, x, y))
    return _split


def clothes_front():
    """Seluruh baju (hijab + kemeja-rok) sebagai satu gambar - untuk mengetahui daerah yang menutupi lengan."""
    return paste_at([split_clothes()[1], split_clothes()[0]])


HIJAB_SIDE_ROWS = (1160.0, 1500.0)       # baris: tepi hijab kanan-layar yang di gambar asli tertutup pipi (terputus) disambung di sini
HIJAB_SIDE_W = (4.0, 10.0)               # lebar strip di luar garis pipi: di kedua ujung, tambahan di tengah
HIJAB_SIDE_INK = 4.6                     # tebal garis tepi luar strip


def hijab_side():
    """Strip hijab di BALIK wajah, sepanjang pipi kanan-layar. Di gambar asli tepi hijab kanan berhenti di setinggi mata lalu muncul lagi di
    bawah dagu (pipi menutupinya), sehingga hijab tampak terputus. Strip ini menyambung keduanya: kain putih + garis tepi luar."""
    f, fx_, fy_ = face_head(); F = np.array(f)[..., 3] > 128
    y0, y1 = int(HIJAB_SIDE_ROWS[0]), int(HIJAB_SIDE_ROWS[1]); ys = np.arange(y0, y1 + 1)
    xf = np.array([np.where(F[yy - fy_])[0].max() + fx_ for yy in ys], np.float32)
    xf = cv2.GaussianBlur(xf.reshape(-1, 1), (0, 0), 6.0).ravel()
    t = (ys - y0) / float(y1 - y0); d = HIJAB_SIDE_W[0] + HIJAB_SIDE_W[1] * np.sin(np.pi * t) ** 0.6
    outer = np.stack([xf + d, ys], 1); inner = np.stack([xf - 16.0, ys], 1)
    x = int(inner[:, 0].min()) - 6; y = y0 - 6; w = int(outer[:, 0].max()) + 8 - x; h = y1 - y0 + 12; k = 6
    body = fill_poly(np.vstack([outer, inner[::-1]]), x, y, w, h, k=k)
    ln = np.zeros((h * k, w * k), np.uint8)
    cv2.polylines(ln, [np.round((outer - (x, y)) * k).astype(np.int32)], False, 255, int(HIJAB_SIDE_INK * k), cv2.LINE_AA)
    ink = cv2.resize(ln, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
    al = np.maximum(body, ink)[..., None]
    rgb = np.array((250, 250, 251), np.float32) * (1 - ink[..., None]) + np.array(LINE_INK, np.float32) * ink[..., None]
    return crop_visible(np.dstack([np.broadcast_to(rgb, (h, w, 3)), al[..., 0] * 255.0]), x, y)


def hijab():
    i, x, y = split_clothes()[0]; return i.copy(), x, y


def shirt():
    i, x, y = split_clothes()[1]; return i.copy(), x, y
















# ----------------------------------------------------------------------------------------------- susunan (bawah -> atas)
def S(name, src, role=None):
    return (name, (lambda: L(src)), role)




BROW_FAR_CUT = 1690.0                    # dari kolom ini ke kanan gambar asli alis terpotong tepi hijab
BROW_FAR_TIP = (1757.0, 1055.0)          # ujung ekor alis yang dilukis ulang (berada di balik hijab saat diam)


def eyebrow_far():
    """Alis kanan-layar: di gambar asli ujung luarnya terpotong tepi hijab (tersisa potongan tumpul + noda kabur). Bagian dalam dipakai apa
    adanya; dari BROW_FAR_CUT ke kanan dilukis ulang sebagai ekor yang meruncing melengkung turun, seperti alis kiri."""
    im, x, y = L("Eyebrow_R"); pad = 60
    a = np.pad(np.array(im).astype(np.float32), ((pad, pad), (pad, pad + 40), (0, 0))); x -= pad; y -= pad; h, w = a.shape[:2]
    cols = np.arange(w) + x; rows = np.arange(h)[:, None] + y
    solid = a[..., 3] > 128
    def edge(c0):                                     # tepi atas & bawah alis asli di kolom c0
        col = solid[:, int(c0 - x)]; r = np.where(col)[0]
        return r.min() + y, r.max() + 1 + y
    xs = np.arange(BROW_FAR_CUT - 34, BROW_FAR_CUT - 3, 4.0); tb = np.array([edge(c) for c in xs], np.float64)
    kt = np.polyfit(xs, tb[:, 0], 1); kb = np.polyfit(xs, tb[:, 1], 1)                # arah tepi atas/bawah menjelang potongan
    c0 = BROW_FAR_CUT - 4; t0 = np.polyval(kt, c0); b0 = np.polyval(kb, c0); tx, ty = BROW_FAR_TIP
    def bez(p0, p1, p2, n=40):
        t = np.linspace(0, 1, n)[:, None]; return (1 - t) ** 2 * np.array(p0) + 2 * (1 - t) * t * np.array(p1) + t ** 2 * np.array(p2)
    d = 0.5 * (tx - c0)
    top = bez((c0, t0), (c0 + d, t0 + kt[0] * d + 0.5), (tx, ty)); bot = bez((c0, b0), (c0 + d * 0.9, b0 + kb[0] * d * 0.9 + 3.0), (tx, ty))
    tail = fill_poly(np.vstack([top, bot[::-1]]), x, y, w, h, k=6)
    keep = np.clip((BROW_FAR_CUT - cols) / 3.0, 0, 1)[None, :]                         # gambar asli hanya sampai garis potong
    al = np.maximum(a[..., 3] * keep, tail * 255.0)
    ink = np.array((14, 12, 12), np.float32); wt = (tail * (1 - keep * (a[..., 3] > 128)))[..., None]
    a[..., :3] = a[..., :3] * (1 - wt) + ink * wt; a[..., 3] = al
    return crop_visible(a, x, y)


STACK = (
    [S("topwear 7", "Neck"),                                            # leher: selalu tertutup (cadangan di balik baju)
     ("handwear-l 2", lambda: arm_merged("R"), "armL"),                 # kedua lengan di balik lengan baju panjang
     ("handwear-r 1", lambda: arm_merged("L"), "armR"),
     ("topwear 1", shirt, "clothes"),
     S("facedetail-r 2", "Ear_L"),
     ("topwear 8", hijab_side, "braid"),                                # sambungan tepi hijab kanan, di balik pipi
     ("face", face_head, "face")]
    + eyes("R", "l") + eyes("L", "r")
    + [("facedetail 10", lower_lip, "mouthLower"),
       ("facedetail 11", mouth_open, "mouthCavity"),
       ("facedetail 14", mouth_teeth, "mouthTeeth"),
       ("facedetail 16", upper_lip, "mouthRef"),
       ("eyebrow-l", eyebrow_far, None), S("eyebrow-r", "Eyebrow_L"),
       ("topwear 9", hijab, "braid")]                                   # hijab DI ATAS kepala (seperti PSD asli: lapis wajah = kepala botak utuh)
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


PSD_OVERRIDE = os.path.join(ROOT, "Tools", "Live2DCubism", "overrides", "mcf3", "MCF3_Cubism.psd")


def main():
    # PSD hasil edit manual pengguna (hijab kanan, strip penyambung, rahang) dipakai apa adanya: skrip ini TIDAK menimpanya.
    # Untuk kembali membangun dari skrip, pindahkan/ganti nama file override itu (roles.json dari bangun terakhir tetap dipakai).
    if os.path.exists(PSD_OVERRIDE) and not os.environ.get("L2D_IGNORE_OVERRIDE"):
        import shutil
        os.makedirs(os.path.dirname(OUT), exist_ok=True); shutil.copyfile(PSD_OVERRIDE, OUT)
        print("saved", OUT, "(PSD editan pengguna dari overrides/mcf3, tidak dibangun ulang)"); return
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

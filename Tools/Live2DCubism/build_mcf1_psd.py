"""
Merakit PSD khusus Cubism/PSD2Live untuk karakter "MCF#1" (Assets/Design/Live2D/MCF#1/MCF#1.psd): anak perempuan berseragam SD,
rambut panjang, tampak 3/4 menghadap KIRI layar (kebalikan MCM#1-3). Standar sama dengan MCM#3: mata digambar dari geometri,
kedip antar-lengkung, leher satu lapis, mulut susunan bibir bawah -> rongga -> gigi rata -> bibir atas, lengan satu gambar utuh.
 - Layer dibaca langsung dari PSD user (TIDAK diubah) dan di-cache di Tools/Live2DCubism/work/mcf1.
 - Akhiran _L = layar KIRI = karakter kanan ("-r").
 - Lapis acuan yang ikut tampak di PSD (Eye_Closed_*, Mouth_L46_Artist, Mouth_L47_Artist) TIDAK ditampilkan.
 - Mulut bawaan PSD TERBUKA. Mulut diam disusun dari gambar setengah terbuka artist (Mouth_L46_Artist).
 - Kulit leher yang ikut tergambar pada Clothes dan Collar_Skin dipindah ke lapis leher; baju depan berlubang tepat di kerah V.
 - Rambut panjang (Hair_Back): atas ikut kepala, bawah ikut badan, ujung berayun (peran `braid`).
 - Lengan layar kiri di belakang badan (hanya berayun); lengan layar kanan (beserta lengan baju) di depan dan bergestur.
Hasil: out/MCF1_Cubism.psd dan out/MCF1_roles.json.
"""
import json, os
import cv2
import numpy as np
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer

from lineart import reline

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Design", "Live2D", "MCF#1", "MCF#1.psd")
WORK = os.path.join(ROOT, "Tools", "Live2DCubism", "work", "mcf1")
OUT = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "MCF1_Cubism.psd")
ROLES = os.path.join(ROOT, "Tools", "Live2DCubism", "out", "MCF1_roles.json")

CX, CY, CW, CH = 49, -60, 2702, 5400               # kotak sama dengan MCM#1-3: skala anak-anak sebanding
SCALE = float(os.environ.get("L2D_SCALE", "0.55"))
W, H = round(CW * SCALE), round(CH * SCALE)
LID_LUM = 110.0                                    # goresan kelopak (tinta gelap)

# ------------------------------------------------------------------------------------------- mulut (px PSD)
MOUTH_X = (1180.0, 1330.0)
MOUTH_LINE = ((1180, 1163.6), (1193, 1163), (1206, 1162), (1219, 1162.8), (1232, 1164.6), (1246, 1163), (1261, 1162.2), (1278, 1163.6), (1297, 1165.8), (1314, 1167), (1330, 1167))
MOUTH_DEPTH = ((1182, 0.5), (1193, 9.5), (1206, 18), (1220, 24.5), (1236, 29), (1252, 31), (1266, 29.5), (1281, 25), (1296, 18.5), (1312, 10.5), (1328, 0.5))
MOUTH_EDGE = (54.0, 17.0, 15.0); MOUTH_EDGE_W = 2.6
TEETH_X = (1208.0, 1304.0)
MOUTH_BOX = (1140, 1095, 1385, 1262)
LINE_INK = (60, 22, 20)
MOUTH_ART = "Mouth_L46_Artist"                      # gambar setengah terbuka artist (acuan bibir)
ART_TOP = ((1176, 1168), (1188, 1164.5), (1195, 1161.5), (1205, 1154.5), (1212, 1151.5), (1220, 1152.5), (1232, 1155.5), (1245, 1154.5), (1260, 1151.5), (1275, 1153.5), (1290, 1157.5), (1300, 1159.5), (1312, 1162.5), (1322, 1164.5), (1335, 1165.5))
ART_LOW = ((1176, 1170), (1188, 1170), (1195, 1169), (1205, 1170.5), (1212, 1171.5), (1220, 1172.5), (1232, 1173), (1245, 1173.5), (1260, 1173.5), (1275, 1172.5), (1290, 1171.5), (1300, 1170.5), (1312, 1169), (1322, 1169.5), (1335, 1170))
ART_X = (1176.0, 1335.0)                            # lebar mulut pada gambar acuan
LOWER_BAND = (1190, 1318, 1232)                     # kolom kiri, kolom kanan, baris terbawah ciri bibir bawah/dagu yang dipakai
LIP_TINT = (243, 190, 178); LIP_TINT_K = 0.0        # rona bibir bawah sudah ada pada gambar acuan
PALETTE_DARK = (1196, 1165, 1210, 1176); PALETTE_TONGUE = (1238, 1182, 1288, 1196); PALETTE_ART = "Mouth_L47_Artist"
TEETH_BOX = (1235, 1163, 1275, 1169)
TONGUE_CX, TONGUE_HW, DARK_CORNER = 1262.0, 52.0, 1214.0    # pusat & setengah lebar lidah; sudut kiri rongga gelap sampai kolom ini

# ------------------------------------------------------------------------------------------- wajah
FACE_MOUTH = ((1160, 1136), (1200, 1118), (1250, 1122), (1300, 1126), (1345, 1148), (1346, 1176), (1322, 1204), (1298, 1232), (1272, 1252), (1238, 1256), (1206, 1244), (1182, 1218), (1164, 1186), (1154, 1160))
SMUDGE_ROWS = (872, 962); SMUDGE_REFS = (866, 968); SMUDGE_D = 50; SMUDGE_KEEP = 9      # noda abu sudut luar mata kiri-layar
EAR_STUB = ((1554, 1150), (1566, 1134), (1580, 1122), (1585, 1136), (1578, 1152), (1569, 1160), (1553, 1160))
EAR_STUB_BOX = (1540, 1110)
CHIN_EDGE = ((1256, 1317.6), (1270, 1318.4), (1280, 1318), (1284, 1316.8), (1288, 1315.4), (1294, 1313.6), (1302, 1311.2), (1310, 1308.8), (1318, 1306), (1326, 1303), (1336, 1299.6), (1348, 1295), (1366, 1288.6))

# ------------------------------------------------------------------------------------------- mata (bentuk dari gambar asli)
EYE_GEO = {
    "L": {"top": ((1032.5, 925), (1037.5, 912.5), (1045, 905), (1055, 897), (1065, 892), (1072.5, 890), (1084, 889), (1096, 889.5), (1109, 892), (1121, 896), (1131, 900), (1139, 905.5), (1144, 912), (1148, 921)),
          "low": ((1032.5, 925), (1033, 935), (1037, 946), (1042.5, 956.5), (1049, 965), (1057, 973), (1067.5, 980), (1077.5, 983.5), (1090, 985.5), (1102.5, 985.5), (1115, 984.5), (1125, 982.5), (1134, 979.5), (1140, 973), (1145, 963), (1148.5, 948), (1149.5, 935), (1148, 921)),
          "lid": ((1004, 918), (1015, 907), (1023, 897), (1031, 886.5), (1042.5, 877), (1055, 872.5), (1067.5, 869.5), (1084, 868.5), (1099, 871), (1112.5, 876), (1125, 882.5), (1135, 890.5), (1144, 899.5), (1153, 906)),
          "tail": ((1157, 915), (1158.5, 926), (1153, 920.5)),
          "wedge": ((1033.5, 935), (1038, 947), (1043.5, 958.5), (1037, 954), (1027, 942), (1017, 929), (1006, 920)), "line": (1069, 1131)},
    "R": {"top": ((1341.5, 905), (1347, 900), (1360, 891.5), (1374, 884), (1389, 878.5), (1403, 875.5), (1418.5, 874.5), (1433, 875.5), (1448.5, 878.5), (1461, 884), (1471.5, 890), (1481, 897), (1490, 904), (1495.5, 911)),
          "low": ((1341.5, 905), (1341.5, 922), (1342.5, 936), (1346, 949), (1353, 960), (1361.5, 967.5), (1371.5, 971.5), (1386, 973), (1400, 973.5), (1421.5, 973.5), (1440, 972), (1457, 969), (1468.5, 963.5), (1477, 956), (1485, 947), (1490, 936), (1494, 925), (1495.5, 911)),
          "lid": ((1325, 915), (1330, 906), (1337, 897), (1344, 887.5), (1352, 877.5), (1364, 869), (1378.5, 862), (1393, 858), (1411, 856.5), (1428.5, 857.5), (1443, 859.5), (1457, 863.5), (1471.5, 869), (1483, 874.5), (1492, 880), (1500, 887), (1510, 895), (1520, 902), (1529, 907)),
          "tail": ((1517, 915), (1507, 925.5), (1496, 938), (1486, 950), (1486.5, 944.5), (1490.5, 936), (1494, 925), (1495.5, 913)), "wedge": (), "line": (1371, 1459)},
}
LID_CORNER = {"L": (1002, 1046), "R": (1482, 1531)}   # kolom sudut luar (baji) di tiap mata
WEDGE_FIRST = {"L": ((1032.5, 925),), "R": ((1529, 907), (1495.5, 911))}
LID_CLOSED = {   # tepi bawah bulu mata tertutup (gambar artist)
    "L": ((1018.75, 954.5), (1027.5, 957.5), (1040, 960), (1050, 964.5), (1060, 969), (1071, 971.5), (1084, 972.5), (1097.5, 971), (1111, 968), (1125, 963.5), (1137.5, 959), (1149, 955), (1157.5, 954), (1162, 954)),
    "R": ((1336, 948), (1347, 946.5), (1360, 949), (1371.5, 953), (1385.7, 957), (1400, 960.7), (1417, 962.5), (1431.5, 962.4), (1445.7, 961), (1457, 958.5), (1471.5, 955), (1483, 951.5), (1494, 945.7), (1507, 940.7), (1518.5, 937), (1526.4, 934))}
LID_OPEN_ENDS = {   # tepi bawah kelopak terbuka di luar bukaan mata: (sisi kiri bukaan, sisi kanan bukaan)
    "L": (((1004, 918), (1015, 919.5), (1026, 922)), ((1154, 924), (1158.5, 927))),
    "R": (((1325, 915), (1333, 910)), ((1515, 914), (1529, 907)))}
SCLERA = (254, 253, 251); SCLERA_SHADE = (193, 190, 192); SCLERA_CORNER = (240, 236, 235)
SCLERA_BAND = (23.0, 5.0)                           # tebal bayangan kelopak pada putih mata, lebar peralihan
LID_TOP_INK = (6, 3, 3); LID_LOW_INK = (42, 21, 17)
CHEEK_GLINTS = ()
LASH_MARGIN = 21; WEDGE_MARGIN = 17
CLOSED_TOP = 914                                    # baris teratas gambar mata tertutup artist yang dipakai
IRIS_DISC = {"L": (1106.5, 937.0, 41.8, 48.5), "R": (1423.0, 926.0, 50.3, 50.5)}   # (cx, cy, rx, ry)
IRIS_TOP_N = {"L": 2.3, "R": 2.3}
IRIS_DARK = (22, 24, 28)
LOWER_INK = (40, 22, 20)
LOWER_W = 4.0
LID_THICK = 16.0                                    # tebal bulan sabit bulu mata saat hampir tertutup
BLINK_AT = [0.2, 0.42, 0.64, 0.83, 1.0]
BLINK_SHADE = 0.45

# ------------------------------------------------------------------------------------------- leher & kerah
NECK_BOX = (1080, 1060, 1780, 1780)
V_SKIN = ((1230, 1240), (1620, 1240), (1620, 1330), (1560, 1400), (1470, 1485), (1385, 1545), (1345, 1600), (1300, 1620), (1262, 1560), (1262, 1440), (1270, 1340))   # daerah kulit di dalam kerah V pada Clothes
OUTLINE_R = ((1564.5, 1066), (1564.5, 1120), (1566, 1140), (1565, 1160), (1563, 1195), (1561.8, 1230), (1561.5, 1262), (1562.5, 1292), (1564.5, 1316), (1566.8, 1332), (1569.5, 1350))
OUTLINE_L = ((1286.5, 1268), (1286.5, 1300), (1286.8, 1320), (1288, 1340), (1290, 1360), (1292, 1380), (1293.5, 1395), (1295, 1410), (1296, 1428))
OUTLINE_INK = (52, 18, 16)
OUTLINE_W = 6.0
JAW_X = (1286, 1566)                                # kolom rahang di atas leher
JAW_LIMIT = 1328                                    # alpha wajah di bawah baris ini diabaikan saat mencari garis rahang
COLLAR_ROWS = (1262, 1460)                          # baris tempat kerah belakang disisipkan di balik tepi leher
COLLAR_UNDER = 22
STRIP_L = ((1283, 1352), (1292, 1352), (1300, 1366), (1306, 1384), (1308, 1402), (1303, 1412), (1297, 1398), (1292, 1380), (1285, 1364))   # garis leher kiri pada Clothes
STRIP_R = ((1555, 1295), (1565, 1294), (1573, 1305), (1576, 1320), (1577.5, 1338), (1575, 1347), (1569, 1352.5), (1565, 1354), (1559, 1330))   # garis leher kanan pada Clothes
STRIP_CLEAN = (1336, 1456)                           # baris pita kulit di samping garis leher kiri yang diwarnai ulang
COLLAR_EDGE_L = ((1287.6, 1353), (1290.6, 1359), (1293.8, 1366), (1295.8, 1375), (1297.3, 1385), (1298.4, 1394), (1299.1, 1402), (1299.5, 1412), (1299.5, 1428), (1299, 1438), (1297, 1445), (1292.5, 1453))
CRUMB_L = ((1282, 1344), (1297, 1344), (1297, 1360), (1291, 1358), (1287, 1355), (1282, 1353))
CRUMB_R = ((1515, 1262), (1566, 1262), (1567, 1295), (1556, 1297), (1548, 1306), (1530, 1318), (1515, 1328))   # serpihan helai abu di atas kulit kerah

# garis tepi baju (cacat upscale AI) digambar ulang: lapis Clothes dan lengan baju kanan (di lapis Arm_Upper_R)
LINE_SKIP = ((1240, 1230, 1610, 1640),             # bagian dalam kerah: garisnya sudah dibuat tersendiri
             (0, 4901, 2796, 5100))                # potongan bawah betis: tidak digarisi
SLEEVE_SKIP = ((0, 2397, 2796, 5100), (1806, 2386, 1824, 5100))             # di bawah ujung lengan baju = kulit lengan: dibiarkan
SLEEVE_THIN = ((((1640, 1560), (1945, 1560), (1900, 1700), (1830, 1860), (1800, 2020), (1700, 2020)), 2.6),)   # jahitan bahu: garis tipis
SLEEVE_JOIN = (((1792, 2386.8), (1804, 2388.6), (1814, 2389.8), (1828, 2389)),)   # sambungan ke garis ujung lengan
LINE_W = 4.2; LINE_W_SKIN = 3.2; LINE_SMOOTH = 7.0

# rambut panjang: baris (atas ikut kepala, bawah ikut badan, ujung)
BRAID_ROWS = (1000, 1560, 2530)

# sendi lengan: bahu, siku, pergelangan, ujung jari (px PSD), tekukan siku terbesar (derajat)
JOINTS = {"L": [925, 2120, 805, 2860, 705, 3455, 690, 3820, 5], "R": [1855, 1850, 1945, 2850, 1962, 3465, 1925, 3880, 13]}
ARM_EXT = 150
HEM_FILL = 18
SLEEVE_GROW = 30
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
        open_ = cv2.dilate((grid(*eye_white(side))[..., 3] > 128).astype(np.uint8), np.ones((5, 5), np.uint8)) * (rows > upper[None, :] - 0.5) * (rows < lower[None, :] - 1.0)
        vac = np.maximum(old_wedge * white_, cv2.dilate(old_wedge, np.ones((11, 11), np.uint8)) * open_) * (rows > upper[None, :] + 0.5) * (rows < lower[None, :] - 1.5)
        vac = np.maximum(cv2.GaussianBlur(vac.astype(np.float32), (0, 0), 0.8), cv2.dilate(old_wedge, np.ones((11, 11), np.uint8)) * open_)[..., None]  # tepi tambalan di dalam mata juga putih mata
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
    if side == "R":                                                             # lengan baju ikut di lapis ini: garis tepinya dibuat ulang
        im_, px, py = parts[0]
        r_, px, py = reline(np.array(im_).astype(np.float32), px, py, skip=SLEEVE_SKIP, thin=SLEEVE_THIN, extra=SLEEVE_JOIN, width=LINE_W, smooth=LINE_SMOOTH)
        parts[0] = (Image.fromarray(np.clip(r_, 0, 255).astype(np.uint8), "RGBA"), px, py)
    x0 = min(p[1] for p in parts) - 30; y0 = min(p[2] for p in parts) - ARM_EXT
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
    # perpanjangan ke atas searah lengan (siluetnya digeser, jadi tak ada potongan kotak yang menyembul), hanya di balik baju
    if side == "R": return a, x0, y0                                             # lengan depan sudah memuat lengan bajunya
    ua = grids[0][..., 3] > 200; cx = np.where(ua.any(axis=0))[0]
    tops = np.array([np.argmax(ua[:, c]) for c in cx])
    sel = tops <= tops.min() + 80                                                # hanya kolom potongan atas (bukan tepi samping yang miring)
    cut_ = np.polyfit(cx[sel][4:-4], tops[sel][4:-4], 1)                         # garis potong atas (miring lurus)
    r0 = int(tops[sel].max()) + 5
    under_ = np.clip(np.polyval(cut_, np.arange(w)) + 16.0, 0, h - 1)            # warna tepat di bawah potongan = bayangan lengan baju
    cs_ = np.clip(np.arange(w), cx[sel][4], cx[sel][-5])
    ref = np.stack([a[int(under_[c]):int(under_[c]) + 5, c].mean(axis=0) for c in cs_])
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
    top_ = np.minimum(np.polyval(cut_, np.arange(w)) + 15.0, r0 + 14)           # tepi samping di bawah garis itu tetap asli
    f = np.clip((top_[None, :] - np.arange(h)[:, None]) / 5.0, 0, 1)             # 1 = pakai perpanjangan
    allow = np.maximum(hidden, np.clip(a[..., 3] / 255.0, 0, 1))
    ea = ext[..., 3] * allow
    new_a = a[..., 3] * (1 - f) + ea * f
    wa_ = a[..., 3] * (1 - f); wb_ = ea * f
    rgb = (a[..., :3] * wa_[..., None] + ext[..., :3] * wb_[..., None]) / np.maximum(wa_ + wb_, 1e-3)[..., None]
    a = np.dstack([rgb, new_a]).astype(np.float32)
    return a, x0, y0


def cleaned(name, frac=0.004, near=14):
    img, x, y = L(name)
    return crop_visible(keep_components(np.array(img).astype(np.float32), min_frac=frac, near=near), x, y)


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
    tw = np.clip((t - ttop[None, :]) / 0.06, 0, 1) * np.clip((xs - DARK_CORNER - 6.0 * t) / 5.0, 0, 1)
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


def cut_stub(a, x, y):
    """Potongan pendek garis leher yang menempel di bawah sambungan telinga-rahang dibuang: kalau ikut kepala, saat miring ia lepas
    dari garis leher (garis ganda / celah). Garis itu sudah digambar utuh pada lapis leher."""
    h, w = a.shape[:2]; x0, y0 = EAR_STUB_BOX
    m = np.zeros((60, 60), np.float32); f = fill_poly(EAR_STUB, x0, y0, 60, 60); m[:f.shape[0], :f.shape[1]] = f
    g = on_grid(m, x0, y0, w, h, x, y)
    a[..., 3] *= 1.0 - g


_face = None
_FACE_RF = None
def face_clean():
    """Face bersih + kulit di BALIK alis diisi ulang (sisa bentuk alis & bayangan yang menempel di bawahnya tampak begitu alis bergerak).
    Semua pemakai Face (lapis wajah, bingkai kedip, dsb.) memakai versi yang sama supaya warnanya tetap cocok."""
    global _FACE_RF
    if _FACE_RF is None:
        from brow_refill import refill_behind_brows
        img, x, y = _face_clean_raw()
        _FACE_RF = refill_behind_brows(img, x, y, [L("Eyebrow_L"), L("Eyebrow_R")], grow=8, down=40, ink_lum=110.0)
    return _FACE_RF[0].copy(), _FACE_RF[1], _FACE_RF[2]

def _face_clean_raw():
    """Face tanpa noda abu di sudut luar mata kanan-layar (tampak saat berkedip) dan tanpa bekas mulut/dagu terbuka."""
    global _face
    if _face is not None: return _face[0].copy(), _face[1], _face[2]
    img, x, y = L("Face"); a = np.array(img).astype(np.float32)
    am = a[:, ::-1]                                                            # noda di tepi KIRI wajah: dikerjakan pada cermin
    def edge(row):                                                              # posisi tepi wajah sub-piksel (dari cakupan alpha)
        line = am[row - y, :, 3]; last = int(np.where(line > 200)[0].max())
        return last - 4 + float(np.clip(line[last - 4:last + 8] / 255.0, 0, 1).sum()) - 1.0
    rows = np.arange(SMUDGE_ROWS[0] - 12, SMUDGE_ROWS[1] + 12)
    exs = np.array([edge(r_) for r_ in rows], np.float32)
    exs = cv2.GaussianBlur(exs.reshape(-1, 1), (0, 0), sigmaX=0.01, sigmaY=4.0)[:, 0]   # tepi halus (tak bertangga)
    D = SMUDGE_D; ds = np.arange(0, D + 6)
    profiles = []
    for ref_y in SMUDGE_REFS:                                                   # satu baris bersih di atas & di bawah noda
        ref = am[ref_y - y - 2:ref_y - y + 3].mean(axis=0)
        profiles.append(np.stack([np.interp(edge(ref_y) - ds, np.arange(ref.shape[0]), ref[:, ch]) for ch in range(3)], axis=1))
    for row in range(SMUDGE_ROWS[0], SMUDGE_ROWS[1]):
        ex = float(exs[row - rows[0]]); t = (row - SMUDGE_REFS[0]) / float(SMUDGE_REFS[1] - SMUDGE_REFS[0])
        prof = profiles[0] * (1 - t) + profiles[1] * t
        w_row = min(1.0, (row - SMUDGE_ROWS[0]) / 5.0, (SMUDGE_ROWS[1] - row) / 5.0)
        for c in range(int(ex) - D - 1, int(ex) + 1):
            d = ex - c                                                          # jarak dari tepi; px terluar = garis tepi asli
            k = w_row * float(np.clip(min((d - SMUDGE_KEEP + 1) / 1.5, (D + 1 - d) / 14.0), 0, 1))
            if k <= 0: continue
            col = np.array([np.interp(d, ds, prof[:, ch]) for ch in range(3)])
            am[row - y, c, :3] = am[row - y, c, :3] * (1 - k) + col * k
    # bekas mulut: isian harmonik (rata & mulus) dari kulit di sekelilingnya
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
    cut_stub(a, x, y)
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


def sleeve_under(a, x, y):
    """Badan baju diteruskan sedikit ke balik lengan baju kanan (lengan di depan badan): saat lengan berayun tak tampak celah."""
    arm, ax, ay = L("Arm_Upper_R")
    over = on_grid(np.array(arm).astype(np.float32), ax, ay, a.shape[1], a.shape[0], x, y)[..., 3] > 252
    over = cv2.erode(over.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
    solid = a[..., 3] > 245
    grow = cv2.dilate(solid.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (SLEEVE_GROW * 2 + 1,) * 2)) > 0
    need = grow & over & ~solid
    rows = np.arange(a.shape[0])[:, None] + y; need &= (rows > 1560) & (rows < 2460)
    if not need.any(): return a
    ys_, xs_ = np.where(need); sub = (slice(max(ys_.min() - 20, 0), ys_.max() + 21), slice(max(xs_.min() - 20, 0), xs_.max() + 21))
    known = solid[sub] & (lum(a[sub]) > 170)
    fill = cv2.inpaint(np.clip(a[sub][..., :3], 0, 255).astype(np.uint8), (~known).astype(np.uint8), 5, cv2.INPAINT_TELEA).astype(np.float32)
    a[sub][..., :3] = np.where(need[sub][..., None], fill, a[sub][..., :3]); a[sub][..., 3] = np.where(need[sub], 255.0, a[sub][..., 3])
    return a


def collar_edge(a, x, y):
    """Tepi kanan kerah kiri (berbatasan dengan kulit leher): dipangkas rata dan diberi garis tepi utuh, meneruskan garis leher."""
    h, w = a.shape[:2]; ys = np.arange(h) + y; cols = np.arange(w)[None, :] + x
    xe = cv2.GaussianBlur(np.interp(ys, [p[1] for p in COLLAR_EDGE_L], [p[0] for p in COLLAR_EDGE_L]).astype(np.float32).reshape(-1, 1), (0, 0), 1.6).ravel()
    y0_, y1_ = COLLAR_EDGE_L[0][1], COLLAR_EDGE_L[-1][1]
    band = ((ys >= y0_) & (ys <= y1_))[:, None]
    over = cols - xe[:, None] - 1.8
    a[..., 3] *= 1.0 - (band & (over < 22)) * np.clip(over + 0.5, 0, 1)          # serpihan di kanan garis dibuang
    for r in np.where((ys >= y0_ + 8) & (ys <= y1_ - 8))[0]:                    # celah kecil antara kain kerah dan garisnya diisi
        e = int(round(xe[r] - x)); ref = a[r, e - 8]
        if ref[3] < 250 or lum(ref) < 110: continue
        for c in range(e - 7, e + 1):
            if a[r, c, 3] < 250 or lum(a[r, c]) < lum(ref) - 25: a[r, c] = ref
    k = 4; line = np.zeros((h * k, w * k), np.uint8)
    rs = np.where(band[:, 0])[0]
    cv2.polylines(line, [np.array([[(xe[r] - x) * k, r * k] for r in rs], np.int32)], False, 255, int(3.6 * k), cv2.LINE_AA)
    cov = cv2.resize(line, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
    cov *= (np.clip((ys - y0_) / 6.0, 0, 1) * np.clip((y1_ - ys) / 8.0, 0, 1))[:, None]
    t = np.clip((ys - 1370.0) / 40.0, 0, 1)[:, None]
    ink = np.array(OUTLINE_INK, np.float32) * (1 - t) + np.array((14, 6, 6), np.float32) * t
    al = a[..., 3] / 255.0; na = cov + al * (1 - cov)
    a[..., :3] = (ink[:, None, :] * cov[..., None] + a[..., :3] * (al * (1 - cov))[..., None]) / np.maximum(na, 1e-4)[..., None]
    a[..., 3] = na * 255.0
    return a


_clothes = None
def clothes_front():
    """Baju depan: tanpa kulit leher di kerah V (dipindah ke lapis leher); badan diteruskan sedikit ke balik lengan baju kanan."""
    global _clothes
    if _clothes is None:
        m, a, x, y = skin_of_clothes()
        a[..., 3] *= 1.0 - np.clip(cv2.GaussianBlur(m, (0, 0), 0.6) * 1.2, 0, 1)
        n_, lab, st, _ = cv2.connectedComponentsWithStats((a[..., 3] > 12).astype(np.uint8), 8)          # serpihan lepas di dalam kerah
        area = fill_poly(V_SKIN, x, y, a.shape[1], a.shape[0], k=2) > 0.5
        crumb = np.isin(lab, [i for i in range(1, n_) if st[i, 4] < 400 and area[lab == i].mean() > 0.6])
        a[..., 3][crumb] = 0
        for poly, keep_black in ((STRIP_L, True), (STRIP_R, False)):
            m_ = fill_poly(poly, x, y, a.shape[1], a.shape[0], k=3)
            brown = ((a[..., 0] - a[..., 2] > 7) & (lum(a) < 175)) | (lum(a) > 175) & (a[..., 0] - a[..., 2] > 20)
            if not keep_black: brown = np.ones(brown.shape, bool)
            a[..., 3] *= 1.0 - np.clip(cv2.GaussianBlur((m_ * brown).astype(np.float32), (0, 0), 0.6) * 1.3, 0, 1)
        a[..., 3] *= 1.0 - fill_poly(CRUMB_R, x, y, a.shape[1], a.shape[0], k=3)
        a[..., 3] *= 1.0 - fill_poly(CRUMB_L, x, y, a.shape[1], a.shape[0], k=3) * (lum(a) > 120)    # ujung abu kerah kiri di atas garis leher
        a = collar_edge(a, x, y)
        arm, ax, ay = L("Arm_Upper_R")                                          # tepi yang selalu tertutup lengan baju tak digarisi
        covered = cv2.erode((np.array(arm)[..., 3] > 250).astype(np.uint8), np.ones((9, 9), np.uint8)) > 0
        a, x, y = reline(a, x, y, skip=LINE_SKIP, hidden=(covered, ax, ay), width=LINE_W, width_skin=LINE_W_SKIN, smooth=LINE_SMOOTH, drop_small=1500)
        a = sleeve_under(a, x, y)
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


def clean_strip(b_, pts, side, rows_, width=18, fade=6):
    """Pita kulit tepat di dalam garis tepi leher diwarnai ulang dari kulit bersih sedikit lebih ke dalam, diambil miring mengikuti
    arah batas terang-bayangan (batasnya tetap melengkung wajar, serpihan garis lama hilang)."""
    h, w = b_.shape[:2]; X0, Y0 = NECK_BOX[0], NECK_BOX[1]
    ys = np.arange(h) + Y0; cols = (np.arange(w) + X0).astype(np.float32)
    xe = np.interp(ys, [p[1] for p in pts], [p[0] for p in pts])
    slope = np.interp(ys, [1330, 1372, 1392, 1460], [0.65, 0.65, 0.2, 0.2])          # kemiringan batas bayangan (dy/dx)
    src = b_[..., :3].copy(); rr = np.arange(rows_[0] - 6, rows_[1] + 7) - Y0
    taps = []
    for off in (width + fade, width + fade + 3, width + fade + 6):
        cs = (xe[rr] - X0 - side * off)[:, None] * np.ones((1, w))
        rs = rr[:, None] + slope[rr][:, None] * (cs - np.arange(w)[None, :])
        taps.append(cv2.remap(src, cs.astype(np.float32), rs.astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE))
    tone = np.median(np.stack(taps), axis=0)
    for i, r in enumerate(rr):
        inward = (xe[r] - cols) * side
        k = np.clip((width + fade - inward) / fade, 0, 1) * (inward > -4) * np.clip(min((ys[r] - rows_[0]) / 5.0 + 1.0, (rows_[1] - ys[r]) / 18.0), 0, 1)
        b_[r, :, :3] = b_[r, :, :3] * (1 - k[:, None]) + tone[i] * k[:, None]
        b_[r, :, 3] = np.where((k > 0.5) & (inward >= 0), 255.0, b_[r, :, 3])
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
    topr = 1128 - y0
    ref = b_[topr:topr + 6].mean(axis=0)
    upper = (rows < 1128) & (cols[None, :] >= JAW_X[0] - 2) & (cols[None, :] <= JAW_X[1])
    b_ = np.where(upper[..., None], np.broadcast_to(ref[None, :, :], b_.shape), b_)
    b_[..., 3] = np.where(upper & (rows >= 1068), 255.0, b_[..., 3])
    b_[..., 3] = np.where(rows < 1068, 0.0, b_[..., 3])
    b_ = shadow_under_jaw(b_)
    b_ = edge_outline(b_, OUTLINE_R, 1, 14.0)
    b_ = clean_strip(b_, OUTLINE_L, -1, STRIP_CLEAN)                            # serpihan gelap kulit kerah di samping garis kiri
    b_ = edge_outline(b_, OUTLINE_L, -1, 14.0, thick=4.4)                       # garis kiri utuh sampai masuk ke garis kerah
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
    strip = cv2.dilate((fill_poly(STRIP_R, x0, y0, w, h, k=3) > 0.4).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    zone |= strip & ~solid
    known = cv2.erode((solid & (lum(c) > 165)).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    fill = cv2.inpaint(np.clip(c[..., :3], 0, 255).astype(np.uint8), (~known).astype(np.uint8), 5, cv2.INPAINT_TELEA).astype(np.float32)
    return crop_visible(np.dstack([fill, zone.astype(np.float32) * 255.0]), x0, y0)


def arm_back():
    """Lengan layar kiri (di belakang badan): satu lapis utuh."""
    return crop_visible(*arm_merged("L"))


def arm_front():
    """Lengan layar kanan beserta lengan bajunya (di depan badan): satu lapis utuh."""
    return crop_visible(*arm_merged("R"))


def hair_back():
    img, x, y = L("Hair_Back")
    return crop_visible(np.array(img).astype(np.float32), x, y)


# ----------------------------------------------------------------------------------------------- susunan (bawah -> atas)
def S(name, src, role=None):
    return (name, (lambda: L(src)), role)


STACK = (
    [("topwear 9", hair_back, "braid"),                                # rambut panjang di belakang semuanya
     ("handwear-r 1", arm_back, "armR"),                               # lengan layar kiri: di belakang badan
     ("topwear 5", collar_back, None),
     ("topwear 3", neck_body, "neckBend"),
     ("topwear 1", clothes_front, "clothes"),
     S("facedetail-l 2", "Ear_R"),
     ("face", face_head, "face")]
    + eyes("R", "l") + eyes("L", "r")
    + [("facedetail 10", lower_lip, "mouthLower"),
       ("facedetail 11", mouth_open, "mouthCavity"),
       ("facedetail 14", mouth_teeth, "mouthTeeth"),
       ("facedetail 16", upper_lip, "mouthRef"),
       S("eyebrow-l", "Eyebrow_R"), S("eyebrow-r", "Eyebrow_L"),
       ("handwear-l 2", arm_front, "armL"),
       ("facedetail-r 3", lambda: cleaned("Hair_Side_L"), None),
       ("facedetail-l 3", lambda: cleaned("Hair_Side_R"), "braidAnchor"),   # pangkal rambut panjang mengikuti lapis ini
       ("facedetail 20", lambda: cleaned("Hair_Front", 0.01, 6), "hair")]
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

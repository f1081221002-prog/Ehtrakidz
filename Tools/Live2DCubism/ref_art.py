"""
Mengekstrak lapisan mata & mulut Used#3 dari gambar acuan yang dibuat user (Downloads/eye fix i want.png, Mouth i want 1/2.png).
Acuan = gambar datar (tanpa alpha) -> dipisah jadi lapisan (sclera, iris, bulu mata, kelopak bawah, mata tertutup, bibir, rongga mulut)
lalu didaftarkan (skala + geser) ke koordinat PSD asli Used#3. Hasil: dict nama -> (PIL RGBA, x, y) dalam koordinat PSD asli (3500x7000).
Mata kiri-layar dibuat dengan mencerminkan mata kanan-layar (diposisikan pada pusat bukaan mata kiri asli).
"""
import os, sys
import cv2, numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from register_ref import register

R = os.path.join(HERE, "work", "used3_ref")
COMP = os.path.join(R, "composite.png")


def _prepare_tiles():
    """Potong lembar acuan jadi tile (sekali) dan simpan composite PSD untuk registrasi."""
    dl = os.path.join(os.path.expanduser("~"), "Downloads")
    os.makedirs(R, exist_ok=True)
    eye = os.path.join(dl, "eye fix i want.png")
    if not os.path.isfile(os.path.join(R, "eye_0.png")):
        im = Image.open(eye).convert("RGB"); W, H = im.size; tw, th = W // 2, H // 3
        for r in range(3):
            for c in range(2): im.crop((c * tw, r * th, (c + 1) * tw, (r + 1) * th)).save(os.path.join(R, f"eye_{r * 2 + c}.png"))
        for k in (1, 2):
            m = Image.open(os.path.join(dl, f"Mouth i want {k}.png")).convert("RGB"); W, H = m.size; tw, th = W // 3, H // 2
            for r in range(2):
                for c in range(3): m.crop((c * tw, r * th, (c + 1) * tw, (r + 1) * th)).save(os.path.join(R, f"mouth{k}_{r * 3 + c}.png"))
    if not os.path.isfile(COMP):
        from psd_tools import PSDImage
        PSDImage.open(os.path.join(HERE, "..", "..", "Assets", "Design", "Live2D", "Used#3", "Used#3.psd")).composite().convert("RGB").save(COMP)


def _lum(bgr): return cv2.cvtColor(bgr, cv2.COLOR_BGR2GRAY).astype(np.float32)


def _to_psd(bgr, alpha, reg):
    """Tile (BGR float32 0..255, alpha 0..1) -> PIL RGBA pada skala PSD. Kembalikan (img, x, y)."""
    s = reg["scale"]; T = reg["tile_to_psd"]; ox, oy = T[0][2], T[1][2]
    ix, iy = int(np.floor(ox)), int(np.floor(oy)); fx, fy = ox - ix, oy - iy
    h, w = alpha.shape
    pm = np.dstack([bgr * alpha[..., None], alpha]).astype(np.float32)             # premultiplied
    M = np.float32([[1 / s, 0, fx], [0, 1 / s, fy]])
    ow, oh = int(np.ceil(w / s + fx)) + 1, int(np.ceil(h / s + fy)) + 1
    out = cv2.warpAffine(pm, M, (ow, oh), flags=cv2.INTER_AREA if False else cv2.INTER_LINEAR)
    # perkecil dengan area-averaging dulu agar tidak aliasing
    pre = cv2.GaussianBlur(pm, (0, 0), max(0.1, 0.5 * s * 0.8))
    out = cv2.warpAffine(pre, M, (ow, oh), flags=cv2.INTER_LINEAR)
    a = out[..., 3]; rgb = out[..., :3] / np.maximum(a[..., None], 1e-4)
    rgba = np.dstack([np.clip(rgb[..., ::-1], 0, 255), np.clip(a * 255, 0, 255)]).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA"), ix, iy


def _hair_mask(bgr, lum, sat):
    m = ((sat > 0.28) & (lum < 175)).astype(np.uint8)
    m = cv2.morphologyEx(m, cv2.MORPH_OPEN, np.ones((9, 9), np.uint8))
    n, lab, st, _ = cv2.connectedComponentsWithStats(m, 8)
    out = np.zeros_like(m)
    for i in range(1, n):
        if st[i, 4] > 2500 and st[i, 0] + st[i, 2] >= bgr.shape[1] - 3: out[lab == i] = 1   # menyentuh tepi kanan
    return cv2.dilate(out, np.ones((5, 5), np.uint8)) > 0


def _fit_circle(pts):
    x, y = pts[:, 0], pts[:, 1]
    A = np.c_[2 * x, 2 * y, np.ones(len(x))]; b = x * x + y * y
    c, *_ = np.linalg.lstsq(A, b, rcond=None); cx, cy = c[0], c[1]
    return cx, cy, float(np.sqrt(max(c[2] + cx * cx + cy * cy, 1)))


def analyze_eye(tile_name, closed=False):
    """Pecah satu tile mata menjadi lapisan (di ruang tile)."""
    bgr = cv2.imread(os.path.join(R, tile_name)).astype(np.float32); u8 = bgr.astype(np.uint8)
    h, w = lum_shape = bgr.shape[:2]
    lum = _lum(u8); hsv = cv2.cvtColor(u8, cv2.COLOR_BGR2HSV).astype(np.float32); sat = hsv[..., 1] / 255
    hair = _hair_mask(u8, lum, sat)
    bg = cv2.GaussianBlur(cv2.dilate(lum, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (61, 61))), (0, 0), 12)   # kulit terang di sekitar
    bg = np.minimum(bg, 232)
    ink = np.clip((bg - lum - 38) / 62, 0, 1); ink[hair] = 0
    out = dict(bgr=bgr, lum=lum, sat=sat, ink=ink, hair=hair, size=(w, h))
    if closed: return out
    roi = np.zeros((h, w), bool); roi[85:235, 95:560] = True
    white = (lum > 195) & (sat < 0.2) & roi
    irm = ((sat > 0.33) & (lum > 60) & (lum < 205) & roi & ~hair).astype(np.uint8)
    n, lab, st, _ = cv2.connectedComponentsWithStats(irm, 8)
    best = max(range(1, n), key=lambda i: st[i, 4]); iris_vis = lab == best
    g = cv2.GaussianBlur(u8, (0, 0), 2); gg = cv2.cvtColor(g, cv2.COLOR_BGR2GRAY)
    ys0, xs0 = np.where(iris_vis); cxg, cyg = xs0.mean(), ys0.mean()
    circ = cv2.HoughCircles(gg, cv2.HOUGH_GRADIENT, 1.2, 50, param1=80, param2=18, minRadius=78, maxRadius=118)
    cand = [] if circ is None else [c for c in circ[0] if abs(c[0] - cxg) < 45 and abs(c[1] - cyg) < 60]
    if cand: cx, cy, r = cand[0]
    else: cx, cy, r = cxg, cyg + 10, 95.0
    out.update(iris_vis=iris_vis, circle=(float(cx), float(cy), float(r)), white=white)
    # bukaan mata = poligon antara tepi dalam bulu mata atas (tinta) dan tepi atas garis bawah (tinta), per kolom
    yy_, xx_ = np.mgrid[0:h, 0:w]
    disc = np.sqrt((xx_ - cx) ** 2 + (yy_ - cy) ** 2) < r + 4
    inkm = (ink > 0.4) & ~disc & roi
    inkm = cv2.morphologyEx(inkm.astype(np.uint8), cv2.MORPH_OPEN, np.ones((2, 2), np.uint8)) > 0
    n, lab, st, _ = cv2.connectedComponentsWithStats(inkm.astype(np.uint8), 8)
    inkk = np.zeros((h, w), bool)
    for i in range(1, n):
        if st[i, 4] >= 150 and st[i, 1] + st[i, 3] > cy - 50 and st[i, 1] < cy + 100: inkk |= lab == i
    yU = np.full(w, np.nan); yL = np.full(w, np.nan)
    for x in range(w):
        col = inkk[:, x]
        up = np.where(col[: int(cy) - 5])[0]; dn = np.where(col[int(cy) + 5:])[0]
        if len(up): yU[x] = up.max()
        if len(dn): yL[x] = dn.min() + int(cy) + 5
    both = ~np.isnan(yU) & ~np.isnan(yL) & (yL - yU > 30)
    xs_ = np.where(both)[0]; xa, xb = int(xs_.min()), int(xs_.max())
    idx = np.arange(xa, xb + 1)
    gu = ~np.isnan(yU[idx]); gl = ~np.isnan(yL[idx])
    U = np.interp(idx, idx[gu], yU[idx][gu]); L = np.interp(idx, idx[gl], yL[idx][gl])
    U = cv2.GaussianBlur(U.astype(np.float32).reshape(1, -1), (0, 0), 3).ravel(); L = cv2.GaussianBlur(L.astype(np.float32).reshape(1, -1), (0, 0), 3).ravel()
    poly = np.zeros((h, w), np.uint8)
    pts = np.array([[x, y - 6] for x, y in zip(idx, U)] + [[x, y + 6] for x, y in zip(idx[::-1], L[::-1])], np.int32)
    # ujung sudut mata (saluran air mata & ekor) dipersempit: sclera di sana sebagian besar tertutup garis tinta
    tap = np.clip(np.minimum(idx - xa, xb - idx) / 45.0, 0, 1); tap = tap * tap * (3 - 2 * tap)
    cmid = (U + L) / 2; U2 = cmid + (U - cmid) * (0.15 + 0.85 * tap); L2 = cmid + (L - cmid) * (0.15 + 0.85 * tap)
    pts = np.array([[x, y - 5] for x, y in zip(idx, U2)] + [[x, y + 5] for x, y in zip(idx[::-1], L2[::-1])], np.int32)
    cv2.fillPoly(poly, [pts], 1)
    out["aperture"] = poly > 0
    return out


def build_eye_right(reg_open, reg_closed):
    """Lapisan mata kanan-layar dalam ruang PSD. Kembalikan dict nama -> (img,x,y) + info aperture."""
    A = analyze_eye("eye_0.png"); C = analyze_eye("eye_5.png", closed=True)
    bgr, lum, ink, ap, hair = A["bgr"], A["lum"], A["ink"], A["aperture"], A["hair"]
    h, w = lum.shape
    # --- tengah bukaan (sumbu y per kolom) untuk memisah bulu mata atas | kelopak bawah
    ys, xs = np.where(ap); x0, x1 = xs.min(), xs.max()
    top = np.full(w, np.nan); bot = np.full(w, np.nan)
    for x in range(x0, x1 + 1):
        c = np.where(ap[:, x])[0]
        if len(c): top[x], bot[x] = c.min(), c.max()
    mid = (top + bot) / 2
    # interpolasi untuk kolom kosong
    idx = np.arange(w); good = ~np.isnan(mid); mid = np.interp(idx, idx[good], mid[good])
    Y = np.arange(h)[:, None]
    # --- ink dekat bukaan
    near = cv2.dilate(ap.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (45, 45))) > 0
    inkn = (ink > 0.05)
    n, lab, st, _ = cv2.connectedComponentsWithStats((inkn).astype(np.uint8), 8)
    ap_d = cv2.dilate(ap.astype(np.uint8), np.ones((9, 9), np.uint8)) > 0
    keep = np.zeros((h, w), bool)
    for i in range(1, n):
        comp = lab == i
        if st[i, 4] < 12: continue
        if (comp & ap_d).any() or (comp & near).sum() > 0.5 * st[i, 4]: keep |= comp
    ink_k = np.where(keep, ink, 0)
    upper = ink_k * (Y < (mid[None, :] + 0))          # atas garis tengah
    lower = ink_k * (Y >= (mid[None, :] + 0))
    # lipatan kelopak di atas bulu mata (komponen terpisah, di atas bukaan, bukan alis)
    crease = np.zeros((h, w), np.float32)
    cr_zone = (Y < (top[None, :] if False else (np.nanmin(top) + 6))) & (Y > np.nanmin(top) - 75)
    n2, lab2, st2, _ = cv2.connectedComponentsWithStats(((ink > 0.05) & ~hair & cr_zone).astype(np.uint8), 8)
    for i in range(1, n2):
        if st2[i, 4] < 60 or st2[i, 4] > 2600: continue
        if st2[i, 1] + st2[i, 3] > np.nanmin(top) + 8: continue
        comp = lab2 == i
        if (comp & keep).any(): continue
        crease = np.maximum(crease, np.where(comp, ink, 0))
    # --- sclera: isi putih mulus
    wmask = A["white"]
    col = bgr.copy()
    miss = (~wmask).astype(np.uint8) * 255
    inp = cv2.inpaint(np.clip(bgr, 0, 255).astype(np.uint8), cv2.dilate(miss, np.ones((3, 3), np.uint8)), 7, cv2.INPAINT_TELEA).astype(np.float32)
    sc_alpha = cv2.GaussianBlur(cv2.dilate(ap.astype(np.uint8), np.ones((9, 9), np.uint8)).astype(np.float32), (0, 0), 1.2)
    # warna sclera = putih terdekat yang kemudian dihaluskan, plus bayangan lembut di bawah kelopak atas
    wcol = np.median(bgr[wmask], axis=0) if wmask.sum() > 50 else np.array([240, 238, 245], np.float32)
    yy0, xx0 = np.mgrid[0:h, 0:w].astype(np.float32)
    topy = np.nanmin(top)
    shade = np.clip((yy0 - topy) / 35.0, 0, 1)[..., None]                   # bayangan lembut tepat di bawah kelopak atas
    scol = (wcol * (0.80 + 0.20 * shade)).astype(np.float32)
    scol = np.broadcast_to(scol, bgr.shape).copy()
    # --- iris penuh (lingkaran) dengan penyelesaian radial untuk bagian tertutup kelopak
    cx, cy, r = A["circle"]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
    vis = A["iris_vis"].copy()
    vis = cv2.dilate(cv2.erode(vis.astype(np.uint8), np.ones((3, 3), np.uint8)), np.ones((3, 3), np.uint8)) > 0
    nb = 40; prof = np.zeros((nb, 3), np.float32); cntb = np.zeros(nb)
    rb = np.clip((d / r * (nb - 1)).astype(int), 0, nb - 1)
    for b in range(nb):
        sel = vis & (rb == b)
        if sel.sum() > 6: prof[b] = np.median(bgr[sel], axis=0); cntb[b] = sel.sum()
    ok = cntb > 0; ib = np.arange(nb)
    for c in range(3): prof[:, c] = np.interp(ib, ib[ok], prof[ok, c])
    radial = prof[np.clip((d / r * (nb - 1)).astype(int), 0, nb - 1)]
    # piksel nyata (termasuk kilau & pupil) dipakai di area terlihat; sisanya radial
    iris_a = np.clip((r + 0.5 - d) / 1.5, 0, 1)
    vis_soft = cv2.GaussianBlur(vis.astype(np.float32), (0, 0), 1.0)
    # pupil gelap / kilau yang terlihat sudah ada di piksel nyata
    hole_fill = cv2.morphologyEx(vis.astype(np.uint8), cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (35, 35)))
    iris_rgb = radial * (1 - hole_fill[..., None] * vis_soft[..., None]) + bgr * (hole_fill[..., None] * vis_soft[..., None])
    iris_rgb = np.where((hole_fill > 0)[..., None], bgr, radial)
    # sambungan halus antara nyata dan radial
    sm = cv2.GaussianBlur(hole_fill.astype(np.float32), (0, 0), 2.0)[..., None]
    iris_rgb = bgr * sm + radial * (1 - sm)
    # gelap/kilau di dalam lingkaran tetap piksel nyata: sudah tercakup (hole_fill menutup lubang)
    # --- keluaran ruang PSD
    res = {}
    def put(name, rgb, alpha): res[name] = _to_psd(rgb, alpha.astype(np.float32), reg_open)
    put("white", scol, sc_alpha)
    put("iris", iris_rgb, iris_a)
    # buang tinta milik iris (cincin tepi iris, pupil) : di kolom yang memuat iris terlihat, tinta di antara tepi atas & bawah iris dibuang
    pts_ = cv2.findNonZero(A["iris_vis"].astype(np.uint8)); hull = cv2.convexHull(pts_)      # pupil/kilau (lubang di dalam iris) ikut tercakup
    hm = np.zeros((h, w), np.uint8); cv2.fillConvexPoly(hm, hull, 1)
    iv = cv2.dilate(hm, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (17, 17))) > 0
    cxi, cyi, ri = A["circle"]
    yy_, xx_ = np.mgrid[0:h, 0:w]
    indisc = np.sqrt((xx_ - cxi) ** 2 + (yy_ - cyi) ** 2) < ri + 14
    drop = np.zeros((h, w), bool)
    for x in range(w):
        c = np.where(iv[:, x])[0]
        if len(c): drop[c.min() + 3:c.max() + 2, x] = True
    drop &= indisc
    ring = ink_k * (~drop)
    ring = cv2.GaussianBlur(ring, (0, 0), 0.6)
    put("lash", bgr, ring)                            # cincin tinta utuh: bulu mata atas + garis bawah + ujung (satu lapis, tak terpotong)
    put("crease", bgr, crease)                        # lipatan kelopak: statis
    put("lid", bgr, lower)
    # mata tertutup (tile 5) memakai registrasinya sendiri
    Cink = C["ink"]; Cb = C["bgr"]; ch, cw = Cink.shape
    Y2 = np.arange(ch)[:, None]
    # zona sekitar bukaan menutup: kolom sama dengan bukaan terbuka (dengan toleransi), baris ~ sekitar y bukaan
    zone = np.zeros((ch, cw), bool); zone[:, max(0, x0 - 40):x1 + 40] = True
    ycen = int(np.nanmean(mid)); zone &= (Y2 > ycen - 6) & (Y2 < ycen + 70)
    n3, lab3, st3, _ = cv2.connectedComponentsWithStats(((Cink > 0.05) & zone & ~C["hair"]).astype(np.uint8), 8)
    cl = np.zeros((ch, cw), np.float32)
    big = max(range(1, n3), key=lambda i: st3[i, 4])
    for i in range(1, n3):
        if st3[i, 4] >= 0.1 * st3[big, 4]: cl = np.maximum(cl, np.where(lab3 == i, Cink, 0))
    res["closed"] = _to_psd(Cb, cl, reg_closed)
    res["_debug"] = dict(open=A, closed=C, mid=mid, top=top, bot=bot)
    return res


def mirror_layer(img, x, y, axis_x):
    """Cermin layer terhadap garis x=axis_x (koordinat PSD) -> (img', x')."""
    im = img.transpose(Image.FLIP_LEFT_RIGHT)
    return im, int(round(2 * axis_x - (x + img.width)))


def analyze_mouth(tile_name, box=(150, 95, 580, 300)):
    """Bibir (+rongga) sebagai alpha dari selisih warna terhadap kulit sekitar. Kembalikan (bgr, alpha_atas, alpha_bawah, y_potong)."""
    bgr = cv2.imread(os.path.join(R, tile_name)).astype(np.float32)
    h, w = bgr.shape[:2]; x0, y0, x1, y1 = box
    skin = np.median(bgr[50:92, 230:500].reshape(-1, 3), axis=0)           # pipi tepat di bawah hidung (tanpa bibir)
    # kulit lokal: gradasi halus dari piksel mirip kulit
    d0 = np.sqrt(((bgr - skin) ** 2).sum(axis=2))
    near_skin = (d0 < 26).astype(np.float32)
    num = cv2.GaussianBlur(bgr * near_skin[..., None], (0, 0), 30); den = cv2.GaussianBlur(near_skin, (0, 0), 30)[..., None]
    bgskin = np.where(den > 0.03, num / np.maximum(den, 1e-3), skin)
    dist = np.sqrt(((bgr - bgskin) ** 2).sum(axis=2))
    al = np.clip((dist - 12.0) / 26.0, 0, 1)
    al = cv2.GaussianBlur(al, (0, 0), 0.8)
    # zona = kotak sekitar bibir (dari piksel kuat) + bibir bawah + guratan dagu; garis rahang di luar zona
    seed = (dist > 45); seed[:, :x0 + 60] = False; seed[:, x1 - 100:] = False; seed[:y0] = False; seed[y0 + 105:] = False
    ys_, xs_ = np.where(seed)
    zx0, zx1, zy0, zy1 = xs_.min() - 14, xs_.max() + 14, ys_.min() - 10, ys_.max() + 52
    zone = np.zeros((h, w), np.float32); zone[max(0, zy0):zy1, max(0, zx0):zx1] = 1
    zone = cv2.GaussianBlur(zone, (0, 0), 5)
    # rongga mulut (bila terbuka): isi seluruh bagian dalam kontur -> opak penuh (gigi putih di atas kulit terang tidak jadi transparan)
    edge = (al > 0.6).astype(np.uint8) * (zone > 0.5)
    edge = cv2.morphologyEx(edge.astype(np.uint8), cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7)))
    ff = edge.copy(); m2 = np.zeros((h + 2, w + 2), np.uint8); cv2.floodFill(ff, m2, (0, 0), 1)
    holes = (1 - ff).astype(np.float32)
    nh, labh, sth, _ = cv2.connectedComponentsWithStats(holes.astype(np.uint8), 8)
    hole_c = None
    for i in range(1, nh):
        if 600 < sth[i, 4] < 30000:
            al = np.maximum(al, cv2.GaussianBlur((labh == i).astype(np.float32), (0, 0), 0.8))
            yy_, xx_ = np.where(labh == i); hole_c = (float(xx_.mean()), float(yy_.mean()))
    al *= zone
    # garis potong antara bibir bawah dan guratan dagu: baris dengan jumlah alpha minimum setelah garis bibir
    lum = _lum(bgr.astype(np.uint8)); dark = (lum < 120) & (zone > 0.9)
    ys = np.where(dark[:, x0:x1].sum(axis=1) > 6)[0]
    lip_y = int(np.median(ys[(ys > y0 + 20) & (ys < y0 + 120)])) if len(ys) else (y0 + 60)
    rows = (al[:, x0:x1] > 0.25).sum(axis=1).astype(np.float32); rows = cv2.GaussianBlur(rows.reshape(-1, 1), (0, 0), 2).ravel()
    lo, hi = lip_y + 28, min(y1 - 5, lip_y + 95)
    cut = int(lo + np.argmin(rows[lo:hi]))
    if hole_c is None:      # rongga = piksel merah-gelap jenuh terbesar di zona
        hsv = cv2.cvtColor(bgr.astype(np.uint8), cv2.COLOR_BGR2HSV).astype(np.float32)
        cav = ((hsv[..., 1] > 105) & (lum < 175) & (zone > 0.9)).astype(np.uint8)
        cav = cv2.morphologyEx(cav, cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8))
        nn, ll, ss, cc = cv2.connectedComponentsWithStats(cav, 8)
        if nn > 1 and ss[1:, 4].max() > 1500:
            k = 1 + int(np.argmax(ss[1:, 4])); hole_c = (float(ss[k, 0] + ss[k, 2] / 2), float(ss[k, 1] + ss[k, 3] / 2))
    dx = np.where(dark[:, x0:x1].any(axis=0))[0]
    line_cx = float(dx.mean() + x0) if len(dx) else (x0 + x1) / 2
    return bgr, al, cut, lip_y, hole_c, line_cx


def build_mouth(reg_closed, reg_open):
    """
    Mulut rakitan 4 bagian (seperti rig Live2D profesional, buka-tutup NYATA, bukan cross-fade):
      cavity (rongga: gigi/lidah/rim gelap, di BELAKANG bibir)  <- tile terbuka
      upper  (bibir atas + garis bibir, statis)                  <- tile tertutup
      lower  (bibir bawah, turun saat mulut membuka)             <- tile tertutup
      chin   (guratan dagu di bawah bibir, ikut turun)           <- tile tertutup
    Rongga disejajarkan: tepi atasnya tepat di garis bibir tertutup, pusat-x sama dengan garis bibir.
    """
    out = {}
    bgr_c, al_c, cut_c, lip_c, _hc, cx_c = analyze_mouth("mouth2_0.png")
    bgr_o, al_o, cut_o, lip_o, hole_o, cx_o = analyze_mouth("mouth1_4.png")
    h, w = al_c.shape; Y = np.arange(h)[:, None]
    sc, so = reg_closed["scale"], reg_open["scale"]
    # --- bibir tertutup -> upper / lower / chin (rampa komplementer di tiap batas)
    b1 = lip_c + 2.0
    r1 = np.clip((b1 + 1.5 - Y) / 3.0, 0, 1)
    r2 = np.clip((cut_c + 3 - Y) / 6.0, 0, 1)
    out["upper"] = _to_psd(bgr_c, al_c * r1, reg_closed)
    out["lower"] = _to_psd(bgr_c, al_c * (1 - r1) * r2, reg_closed)
    out["chin"] = _to_psd(bgr_c, al_c * (1 - r2), reg_closed)
    # --- rongga dari tile terbuka: hull(rongga merah + gigi atas) diperbesar tipis (rim gelap ikut)
    hsv = cv2.cvtColor(bgr_o.astype(np.uint8), cv2.COLOR_BGR2HSV).astype(np.float32); lum_o = _lum(bgr_o.astype(np.uint8))
    zone = (al_o > 0.05)
    cav = ((hsv[..., 1] > 105) & (lum_o < 175) & zone).astype(np.uint8)
    cav = cv2.morphologyEx(cav, cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8))
    nn, ll, ss, cc = cv2.connectedComponentsWithStats(cav, 8)
    k = 1 + int(np.argmax(ss[1:, 4])); comp = (ll == k)
    ys, xs = np.where(comp)
    teeth = ((lum_o > 195) & (hsv[..., 1] < 70) & (np.arange(h)[:, None] < ys.min() + 6) & (np.arange(h)[:, None] > ys.min() - 26)
             & (np.arange(bgr_o.shape[1])[None, :] > xs.min()) & (np.arange(bgr_o.shape[1])[None, :] < xs.max()))
    pts = cv2.findNonZero((comp | teeth).astype(np.uint8)); hull = cv2.convexHull(pts)
    hm = np.zeros((h, bgr_o.shape[1]), np.uint8); cv2.fillConvexPoly(hm, hull, 1)
    hm = cv2.dilate(hm, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7)))
    cavity_a = cv2.GaussianBlur(hm.astype(np.float32), (0, 0), 0.9)
    ytop, xmid = float(np.where(hm)[0].min()), float((np.where(hm)[1].min() + np.where(hm)[1].max()) / 2)
    # registrasi rongga: tepi atas = garis bibir tertutup, pusat-x = pusat garis bibir
    tx_c = reg_closed["tile_to_psd"][0][2] + cx_c / sc; ty_c = reg_closed["tile_to_psd"][1][2] + lip_c / sc
    ro = dict(reg_open); T = [list(r) for r in reg_open["tile_to_psd"]]
    T[0][2] = tx_c - xmid / so; T[1][2] = ty_c - ytop / so; ro["tile_to_psd"] = T
    out["cavity"] = _to_psd(bgr_o, cavity_a, ro)
    out["_dbg"] = dict(lip_c=lip_c, cut_c=cut_c, ytop=ytop)
    return out

"""
Garis tepi (lineart) yang cacat karena upscale AI - putus-putus, bergerigi, bergumpal - digambar ulang. Dipakai builder MCF#1/#2.

`reline` menghaluskan siluet lapis (sudut tajam dipertahankan), mengganti pita tepi dengan warna kain/kulit dari dalam, lalu
menggambar SATU garis utuh sepanjang tepi: kelabu gelap pada kemeja, merah gelap pada rok, cokelat tipis pada kulit.
Semua koordinat dalam piksel PSD.
"""
import cv2
import numpy as np

INK_WHITE = (46, 38, 44)
INK_RED = (58, 10, 12)
INK_SKIN = (104, 56, 48)


def spline(pts, n=24):
    """Kurva Catmull-Rom halus melalui titik-titik."""
    P = np.array(pts, np.float64); P = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); out = []
    for i in range(1, len(P) - 2):
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]; t = np.linspace(0, 1, n, endpoint=False)[:, None]
        out.append(0.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t ** 2 + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    out.append(P[-2][None])
    return np.vstack(out)


def smooth_open(p, sigma):
    """Penghalusan titik berurutan dengan ujung tetap (perpanjangan ganjil di kedua ujung)."""
    r = min(int(3 * sigma) + 1, len(p) - 1)
    if r < 2: return p
    q = np.vstack([2 * p[0] - p[r:0:-1], p, 2 * p[-1] - p[-2:-r - 2:-1]]).astype(np.float32)
    return cv2.GaussianBlur(q.reshape(-1, 1, 2), (0, 0), sigmaX=0.01, sigmaY=sigma).reshape(-1, 2)[r:r + len(p)]


def find_corners(c, k=22, deg=48.0, near=28):
    """Indeks sudut tajam pada kontur tertutup (sudut lengan baju, ujung rok): tidak ikut dibulatkan."""
    s = cv2.GaussianBlur(np.vstack([c[-40:], c, c[:40]]).reshape(-1, 1, 2), (0, 0), sigmaX=0.01, sigmaY=4.0).reshape(-1, 2)[40:-40]
    u = s - np.roll(s, k, axis=0); v = np.roll(s, -k, axis=0) - s
    ang = np.degrees(np.abs(np.arctan2(u[:, 0] * v[:, 1] - u[:, 1] * v[:, 0], (u * v).sum(1))))
    out = []
    for i in np.argsort(-ang):
        if ang[i] < deg: break
        if all(min(abs(i - j), len(c) - abs(i - j)) > near for j in out): out.append(int(i))
    return sorted(out)


def _poly(pts, x0, y0, w, h, k=3):
    m = np.zeros((h * k, w * k), np.uint8)
    cv2.fillPoly(m, [np.round((np.asarray(pts, np.float64) - (x0, y0)) * k).astype(np.int32)], 255)
    return cv2.resize(m, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0


def reline(a, x0, y0, skip=(), guides=(), extra=(), hidden=None, thin=(), width=4.2, width_skin=3.2, smooth=7.0, drop_small=0,
           ink=(INK_WHITE, INK_RED, INK_SKIN)):
    """a: RGBA float di (x0, y0) -> (rgba baru, x0, y0).
    skip   : kotak (x0, y0, x1, y1) yang garisnya dibiarkan (sudah baik, atau potongan gambar yang memang tak bergaris)
    guides : ruas tepi yang bentuknya ditentukan tangan (deret titik; ujungnya menempel pada tepi lama)
    extra  : goresan tambahan (mis. menyambung jahitan ke garis tepi)
    hidden : (mask bool, x, y) daerah yang selalu tertutup lapis lain -> tidak digarisi
    thin   : (poligon, lebar) daerah dengan garis lebih tipis (mis. jahitan bahu)
    drop_small : serpihan lepas yang lebih kecil dari ini (piksel) dibuang
    ink    : warna garis (pada putih, merah, kulit)"""
    a = np.pad(a, ((8, 8), (8, 8), (0, 0))).astype(np.float32); x0 -= 8; y0 -= 8
    h, w = a.shape[:2]
    if drop_small:
        n_, lab, st, _ = cv2.connectedComponentsWithStats((a[..., 3] > 40).astype(np.uint8), 8)
        small = np.isin(lab, [i for i in range(1, n_) if st[i, 4] < drop_small]).astype(np.uint8)
        a[..., 3] *= 1 - cv2.dilate(small, np.ones((3, 3), np.uint8))
    cs, _ = cv2.findContours((a[..., 3] > 128).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    c = max(cs, key=len)[:, 0, :].astype(np.float32); n = len(c)
    for guide in guides:
        i0, i1 = (int(np.argmin(np.hypot(c[:, 0] + x0 - p[0], c[:, 1] + y0 - p[1]))) for p in (guide[0], guide[-1]))
        fwd = (i1 - i0) % n
        if fwd <= n // 2: idx = (i0 + np.arange(fwd + 1)) % n; q = spline(guide)
        else: idx = (i1 + np.arange(n - fwd + 1)) % n; q = spline(guide)[::-1]
        ln = np.r_[0, np.cumsum(np.hypot(*np.diff(q, axis=0).T))]; t = np.linspace(0, ln[-1], len(idx))
        c[idx] = np.stack([np.interp(t, ln, q[:, 0]) - x0, np.interp(t, ln, q[:, 1]) - y0], 1)
    cuts = find_corners(c) or [0]; sm = c.copy()
    for j, i in enumerate(cuts):
        k_ = cuts[(j + 1) % len(cuts)]
        idx = np.arange(i, k_ + 1) if k_ > i else np.r_[np.arange(i, n), np.arange(0, k_ + 1)]
        sm[idx] = smooth_open(c[idx], smooth)
    S = 4
    big = np.zeros((h * S, w * S), np.uint8); cv2.fillPoly(big, [np.round((sm + 0.5) * S).astype(np.int32)], 255)
    cov = cv2.resize(big, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0
    S2 = 2
    b2 = cv2.resize(big, (w * S2, h * S2), interpolation=cv2.INTER_AREA)
    edge = np.zeros_like(b2); cv2.polylines(edge, [np.round((sm + 0.5) * S2).astype(np.int32)], True, 255, 1, cv2.LINE_8)
    dist = cv2.distanceTransform(255 - edge, cv2.DIST_L2, 5) / S2
    d = cv2.resize(np.where(b2 > 127, dist, -dist).astype(np.float32), (w, h), interpolation=cv2.INTER_AREA)
    off = np.zeros((h, w), np.float32)
    for bx0, by0, bx1, by1 in skip:
        off[max(by0 - y0, 0):max(by1 - y0, 0), max(bx0 - x0, 0):max(bx1 - x0, 0)] = 1
    if hidden is not None:
        m, mx, my = hidden; mh, mw = m.shape
        sx0, sy0 = max(x0, mx), max(y0, my); sx1, sy1 = min(x0 + w, mx + mw), min(y0 + h, my + mh)
        if sx1 > sx0 and sy1 > sy0:
            sub = off[sy0 - y0:sy1 - y0, sx0 - x0:sx1 - x0]
            np.maximum(sub, m[sy0 - my:sy1 - my, sx0 - mx:sx1 - mx].astype(np.float32), out=sub)
    use = 1.0 - cv2.GaussianBlur(off, (0, 0), 6.0)
    CLEAN = 8.5
    bad = ((d > -7) & (d < CLEAN) & (use > 0.01)) | ((a[..., 3] < 250) & (cov > 0) & (use > 0.01))
    rgb = cv2.inpaint(np.clip(a[..., :3], 0, 255).astype(np.uint8), (bad | (cov <= 0)).astype(np.uint8), 4, cv2.INPAINT_TELEA).astype(np.float32)
    k = (np.clip(CLEAN - d, 0, 1.5) / 1.5 * use * (d > -7))[..., None]
    out = a.copy(); out[..., :3] = a[..., :3] * (1 - k) + rgb * k
    out[..., 3] = np.where((d > -7) & (d < 6), a[..., 3] * (1 - use) + cov * 255.0 * use, a[..., 3])
    for guide in guides:                                         # sisa gumpalan di LUAR tepi baru dibuang
        near = np.zeros((h, w), np.uint8); cv2.polylines(near, [np.round(spline(guide) - (x0, y0)).astype(np.int32)], False, 1, 56)
        out[..., 3] *= np.where((near > 0) & (d < 0), cov, 1.0)
    # jenis bahan di tepi: kulit / merah (rok, dasi) / putih
    inner = cv2.GaussianBlur(rgb, (0, 0), 6.0)
    rg = inner[..., 0] - inner[..., 1]
    skin = np.clip((inner[..., 1] - 140.0) / 40.0, 0, 1) * np.clip((rg - 14.0) / 10.0, 0, 1)
    red = np.clip((rg - 30.0) / 40.0, 0, 1) * (1.0 - skin)
    white_, red_, skin_ = (np.array(c_, np.float32) for c_ in ink)
    ink = white_ * (1 - skin - red)[..., None] + red_ * red[..., None] + skin_ * skin[..., None]
    wmap = width * (1 - skin) + width_skin * skin
    for poly, tw in thin:
        m = cv2.GaussianBlur(_poly(poly, x0, y0, w, h), (0, 0), 5.0)
        wmap = wmap * (1 - m) + tw * m
    lc = cov * np.clip(wmap + 0.5 - d, 0, 1) * use * (d > -3)
    if extra:
        e = np.zeros((h * 4, w * 4), np.uint8)
        for seg in extra: cv2.polylines(e, [np.round((spline(seg) - (x0, y0)) * 4).astype(np.int32)], False, 255, int(width * 4), cv2.LINE_AA)
        lc = np.maximum(lc, cv2.resize(e, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32) / 255.0 * cov)
    lc = (lc * 0.94)[..., None]
    out[..., :3] = out[..., :3] * (1 - lc) + ink * lc
    return out, x0, y0

"""
Isi ulang kulit di BALIK alis pada lapis Face.
Di PSD hasil pemisahan, tapak alis di Face berisi sisa (bayangan abu/merah muda berbentuk alis). Begitu alis naik/miring, sisa itu tampak.
Di sini tapak alis (dilebarkan) diisi gradasi halus dari kulit sekelilingnya. Dipakai build_*_psd.py (lihat face_head()).
"""
import numpy as np
import cv2
from PIL import Image


def refill_behind_brows(face, fx, fy, brows, grow=8, down=0, keep_lines=False, ink_lum=None, sigmas=(3, 6, 12, 24, 48, 96)):
    """face: PIL RGBA di (fx, fy). brows: [(PIL RGBA, x, y), ...]. grow: pelebaran tapak alis (px).
    down: bayangan yang menempel di BAWAH alis (dilukis mengikuti tepi bawah alis) ikut dipudarkan sejauh ini (px), memudar bertahap.
    keep_lines: garis tipis gelap yang melintas di balik alis dipertahankan. ink_lum: piksel Face lebih gelap dari ini (rambut/garis tepi)
    tidak dipakai sebagai sumber warna dan tidak ditimpa."""
    a = np.array(face); rgb = np.ascontiguousarray(a[..., :3]); f = rgb.astype(np.float32)
    mask = np.zeros(a.shape[:2], np.uint8)
    for b, bx, by in brows:
        ba = (np.array(b)[..., 3] > 10).astype(np.uint8)
        ox, oy = bx - fx, by - fy; hh, ww = ba.shape
        ya, xa = max(0, oy), max(0, ox); yb, xb = min(mask.shape[0], oy + hh), min(mask.shape[1], ox + ww)
        if yb > ya and xb > xa: mask[ya:yb, xa:xb] |= ba[ya - oy:yb - oy, xa - ox:xb - ox]
    k = 2 * int(grow) + 1; mask = cv2.dilate(mask, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (k, k)))
    wdown = np.zeros(mask.shape, np.float32)
    if down > 0:
        rws = np.arange(mask.shape[0], dtype=np.float32)[:, None]
        last = np.maximum.accumulate(np.where(mask > 0, rws, -1e6), axis=0)        # baris tapak alis terakhir di atas tiap piksel
        wdown = np.clip(1.0 - (rws - last) / float(down), 0, 1) * (mask == 0)
        wdown = cv2.GaussianBlur(wdown.astype(np.float32), (0, 0), 3.0)
    lumv = 0.3 * f[..., 0] + 0.59 * f[..., 1] + 0.11 * f[..., 2]
    ink = np.zeros(mask.shape, bool)
    if ink_lum is not None: ink = cv2.dilate((lumv < ink_lum).astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
    line = np.zeros(mask.shape, np.float32)
    if keep_lines:
        bh = cv2.morphologyEx(cv2.cvtColor(rgb, cv2.COLOR_RGB2GRAY), cv2.MORPH_BLACKHAT, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9)))
        line = np.clip((bh.astype(np.float32) - 22.0) / 30.0, 0, 1)
    opaque = a[..., 3] > 200
    hole = ((mask > 0) | (wdown > 0.02) | (cv2.dilate((line > 0.05).astype(np.uint8), np.ones((5, 5), np.uint8)) > 0)) & (a[..., 3] > 0)
    known = ((~hole) & opaque & ~ink).astype(np.float32); src = f * known[..., None]
    fill = np.zeros_like(src); done = np.zeros(known.shape, bool)
    for sg in sigmas:                       # isian bertingkat (konvolusi ternormalisasi): kulit sah terdekat dulu, makin jauh makin halus
        w = cv2.GaussianBlur(known, (0, 0), sg); c = cv2.GaussianBlur(src, (0, 0), sg)
        ok = (w > 0.08) & ~done; fill[ok] = c[ok] / w[ok][:, None]; done |= ok
    fill[~done] = f[~done]
    fill = cv2.GaussianBlur(fill, (0, 0), max(2.0, grow * 0.4))
    soft = np.maximum(cv2.GaussianBlur((mask > 0).astype(np.float32), (0, 0), max(1.5, grow * 0.3)), wdown) * done * ~ink
    soft = soft[..., None]; keep = (line * (mask > 0))[..., None]
    out = f * (1 - soft) + fill * soft
    out = out * (1 - keep) + f * keep
    a[..., :3] = np.clip(out, 0, 255).astype(np.uint8)
    return Image.fromarray(a, "RGBA"), fx, fy

"""
Leher SATU lapis (dipakai build_used1_psd.py & build_used2_psd.py).

Masalah yang diatasi: leher tersusun dari beberapa lapis (potongan leher pada Face, Neck, Neck_Inner) yang geraknya berbeda -
bagian atas ikut kepala, bawahnya ikut badan - sehingga leher tampak patah / punya garis dagu kedua.

Cara: semua kulit leher DI BAWAH garis rahang digabung menjadi satu gambar (persis tampilan diam), diteruskan ke atas di balik wajah
(tersembunyi saat diam), tanpa salinan garis rahang. Garis rahang hanya milik Face. Di Unity lapis ini melentur halus: bawah menempel
badan/kerah, atas mengikuti sebagian gerak dagu (Live2DCubismFx.neckBend).
"""
import cv2
import numpy as np
from PIL import Image


def _grid(img, x, y, box):
    x0, y0, x1, y1 = box
    a = np.array(img.convert("RGBA")).astype(np.float32)
    out = np.zeros((y1 - y0, x1 - x0, 4), np.float32)
    sx0, sy0 = max(x0, x), max(y0, y); sx1, sy1 = min(x1, x + a.shape[1]), min(y1, y + a.shape[0])
    if sx1 > sx0 and sy1 > sy0: out[sy0 - y0:sy1 - y0, sx0 - x0:sx1 - x0] = a[sy0 - y:sy1 - y, sx0 - x:sx1 - x]
    return out


def _over(bottom, top):
    ta = top[..., 3:4] / 255.0; ba = bottom[..., 3:4] / 255.0
    oa = ta + ba * (1 - ta)
    rgb = (top[..., :3] * ta + bottom[..., :3] * ba * (1 - ta)) / np.maximum(oa, 1e-4)
    return np.concatenate([rgb, oa * 255.0], axis=2)


def jaw_from_polyline(face, x, y, points, search=18, lum_max=80.0):
    """Titik perkiraan garis rahang -> tepi bawah goresan gelap sebenarnya per kolom (koordinat PSD)."""
    a = np.array(face.convert("RGBA")).astype(np.float32)
    lum = 0.3 * a[..., 0] + 0.59 * a[..., 1] + 0.11 * a[..., 2]
    px = [p[0] for p in points]; py = [p[1] for p in points]
    cols = np.arange(px[0], px[-1] + 1); guess = np.interp(cols, px, py); found = guess.copy()
    for i, c in enumerate(cols):
        k = c - x
        if not (0 <= k < a.shape[1]): continue
        r0 = max(0, int(guess[i] - search - y)); r1 = min(a.shape[0], int(guess[i] + search - y))
        rows = np.where((lum[r0:r1, k] < lum_max) & (a[r0:r1, k, 3] > 150))[0]
        if len(rows): found[i] = y + r0 + rows.max() + 1.5
    pad = np.pad(found - guess, 10, mode="edge")
    delta = np.array([np.median(pad[i:i + 21]) for i in range(len(cols))], np.float32)
    delta = cv2.GaussianBlur(delta.reshape(1, -1), (0, 0), 3).ravel()
    return cols, guess + delta


def jaw_from_alpha(face, x, y, x_from, x_to):
    """Untuk Face yang berakhir di dagu: baris terbawah wajah per kolom."""
    a = np.array(face.convert("RGBA"))[..., 3]
    cols = np.arange(x_from, x_to + 1); v = np.full(len(cols), np.nan)
    for i, c in enumerate(cols):
        k = c - x
        if 0 <= k < a.shape[1]:
            r = np.where(a[:, k] > 128)[0]
            if len(r): v[i] = y + r.max() + 1.0
    idx = np.arange(len(v)); good = ~np.isnan(v)
    return cols, cv2.GaussianBlur(np.interp(idx, idx[good], v[good]).astype(np.float32).reshape(1, -1), (0, 0), 1.5).ravel()


def below_mask(box, cols, jaw):
    """1 = di bawah garis rahang (daerah leher), hanya pada rentang kolom rahang."""
    x0, y0, x1, y1 = box
    xs = np.arange(x0, x1); rows = np.arange(y0, y1)[:, None]
    j = np.interp(xs, cols, jaw)
    m = np.clip(rows - j[None, :] + 0.5, 0, 1)
    return m * ((xs >= cols[0]) & (xs <= cols[-1]))[None, :], j


def make_neck(box, face, under, cols, jaw, face_in_neck=True, extend=150, sample=9):
    """box=(x0,y0,x1,y1) PSD; face=(img,x,y); under=[(img,x,y),...] lapis leher di bawah Face (urut bawah->atas).
    face_in_neck: True bila Face punya perpanjangan leher di bawah rahang (dipindah ke lapis leher).
    -> (img, x, y) lapis leher utuh."""
    x0, y0, x1, y1 = box
    F = _grid(face[0], face[1], face[2], box)
    below, j = below_mask(box, cols, jaw)
    rest = np.zeros_like(F)
    for img, x, y in under: rest = _over(rest, _grid(img, x, y, box))
    if face_in_neck:
        fb = F.copy(); fb[..., 3] *= below; rest = _over(rest, fb)
    rows = np.arange(y0, y1)[:, None]
    # terusan ke atas: warna tiap kolom tepat di bawah rahang (garis tepi leher ikut diteruskan)
    ext = np.zeros_like(F)
    for k in range(x1 - x0):
        s0 = int(j[k] + sample - y0); s1 = s0 + 6
        if s0 < 0 or s1 > y1 - y0: continue
        seg = rest[s0:s1, k]
        if seg[:, 3].min() < 200: continue
        r0 = max(0, int(j[k] - extend - y0)); r1 = min(y1 - y0, s1)
        ext[r0:r1, k, :3] = seg[:, :3].mean(axis=0); ext[r0:r1, k, 3] = 255.0
    ext[..., :3] = cv2.GaussianBlur(ext[..., :3] * (ext[..., 3:4] / 255.0), (0, 0), sigmaX=2.0, sigmaY=0.6) / np.maximum(
        cv2.GaussianBlur(ext[..., 3] / 255.0, (0, 0), sigmaX=2.0, sigmaY=0.6), 1e-3)[..., None]
    head = F[..., 3] * ((1 - below) if face_in_neck else 1.0)
    hidden = cv2.erode((head > 248).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7))).astype(np.float32)
    keep = np.maximum(hidden, np.clip(rows - (j[None, :] - 8.0), 0, 1))        # terusan: tersembunyi di balik wajah & menyambung (di bawah goresan rahang) ke bawah
    ext[..., 3] *= keep
    # bagian yang terlihat saat diam = tampilan asli, mulai sedikit di bawah rahang (salinan garis rahang tidak ikut)
    vis = rest.copy(); vis[..., 3] *= np.clip((rows - (j[None, :] + sample - 4.0)) / 4.0, 0, 1)
    out = _over(ext, vis)
    # kolom di luar rentang rahang: tampilan asli apa adanya hanya di bawah baris terendah rahang tepi
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA"), x0, y0


def cut_face(face, x, y, cols, jaw):
    """Face tanpa apa pun di bawah garis rahang."""
    a = np.array(face.convert("RGBA")).astype(np.float32)
    below, _ = below_mask((x, y, x + a.shape[1], y + a.shape[0]), cols, jaw)
    a[..., 3] *= 1.0 - below
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"), x, y

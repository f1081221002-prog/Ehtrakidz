"""Daftarkan (register) gambar acuan hasil user ke koordinat PSD asli Used#3: python register_ref.py <tile.png> <x0,y0,x1,y1 area cari> <skala awal list>"""
import sys, json, cv2, numpy as np
def register(tile_path, box, scales, comp_path="Tools/Live2DCubism/work/used3_ref/composite.png"):
    comp = cv2.imread(comp_path); x0, y0, x1, y1 = box
    reg = comp[y0:y1, x0:x1]
    tile = cv2.imread(tile_path)
    g = lambda im: cv2.GaussianBlur(cv2.cvtColor(im, cv2.COLOR_BGR2GRAY), (0, 0), 1.5)
    best = None
    for s in scales:      # s = piksel tile per piksel PSD
        t = cv2.resize(tile, None, fx=1 / s, fy=1 / s, interpolation=cv2.INTER_AREA)
        if t.shape[0] > reg.shape[0] or t.shape[1] > reg.shape[1]: continue
        r = cv2.matchTemplate(g(reg), g(t), cv2.TM_CCOEFF_NORMED); _, mv, _, ml = cv2.minMaxLoc(r)
        if best is None or mv > best[0]: best = (mv, s, ml)
    mv, s, ml = best
    # tile -> PSD: p_psd = p_tile / s + (ml)  (hanya skala seragam + geser; ECC affine terbukti tidak stabil)
    T = [[1 / s, 0, x0 + ml[0]], [0, 1 / s, y0 + ml[1]]]
    return dict(score=float(mv), scale=float(s), tile_to_psd=T)
if __name__ == "__main__":
    box = tuple(map(int, sys.argv[2].split(","))); sc = [float(x) for x in sys.argv[3].split(",")]
    print(json.dumps(register(sys.argv[1], box, sc)))

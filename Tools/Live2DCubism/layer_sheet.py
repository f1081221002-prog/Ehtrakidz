"""Lembar kontak layer PSD-export untuk inspeksi: python layer_sheet.py <structure.json> <assets_dir> <out.png> <cols> <maxside> nama1 nama2 ..."""
import json, os, sys
from PIL import Image, ImageDraw
st, assets, out, cols, ms = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4]), int(sys.argv[5]); names = sys.argv[6:]
J = json.load(open(st, encoding="utf8")); lay = {}
def walk(n):
    for c in n.get("children", []):
        if c["type"] == "png": lay[c["name"]] = os.path.join(assets, c["relativePath"].replace("/", os.sep) + ".png")
        walk(c)
walk(J)
tiles = []
for n in names:
    im = Image.open(lay[n]).convert("RGBA"); s = min(1.0, ms / max(im.size)); im = im.resize((max(1, int(im.width * s)), max(1, int(im.height * s))))
    t = Image.new("RGBA", (ms + 8, ms + 24), (120, 170, 120, 255)); t.alpha_composite(im, (4, 20)); ImageDraw.Draw(t).text((4, 4), n, fill=(0, 0, 0, 255)); tiles.append(t)
rows = (len(tiles) + cols - 1) // cols; sh = Image.new("RGB", (cols * (ms + 8), rows * (ms + 24)))
for i, t in enumerate(tiles): sh.paste(t.convert("RGB"), ((i % cols) * (ms + 8), (i // cols) * (ms + 24)))
sh.save(out); print(sh.size)

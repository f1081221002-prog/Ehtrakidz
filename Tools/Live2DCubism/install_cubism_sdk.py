"""
Memasang Cubism SDK for Unity dari .unitypackage ke Assets/ TANPA membuka Unity (mempertahankan GUID/.meta aslinya).
Folder Samples dilewati. Pemakaian:
    python Tools/Live2DCubism/install_cubism_sdk.py "C:/Users/<user>/Downloads/CubismSdkForUnity-5-r.5.unitypackage"
SDK ini milik Live2D Inc. (lisensi: Assets/Live2D/Cubism/LICENSE.md); jangan didistribusikan ulang di luar ketentuannya.
"""
import os, shutil, sys, tarfile, tempfile

pkg = sys.argv[1]
root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
skip_parts = ("/Samples/",)
tmp = tempfile.mkdtemp(prefix="cubismpkg_")
with tarfile.open(pkg, "r:gz") as t: t.extractall(tmp)
n = skipped = 0
for guid in os.listdir(tmp):
    d = os.path.join(tmp, guid); pn = os.path.join(d, "pathname")
    if not os.path.isfile(pn): continue
    rel = open(pn, encoding="utf8").read().strip().splitlines()[0]
    if any(s in "/" + rel + "/" for s in skip_parts) or rel.endswith("/Samples"):
        skipped += 1; continue
    dest = os.path.join(root, rel.replace("/", os.sep))
    asset = os.path.join(d, "asset"); meta = os.path.join(d, "asset.meta")
    if os.path.isfile(asset):
        os.makedirs(os.path.dirname(dest), exist_ok=True); shutil.copyfile(asset, dest)
    else:
        os.makedirs(dest, exist_ok=True)       # entri folder
    if os.path.isfile(meta): shutil.copyfile(meta, dest + ".meta")
    n += 1
shutil.rmtree(tmp, ignore_errors=True)
print(f"terpasang {n} entri, dilewati {skipped} (Samples) -> {os.path.join(root, 'Assets', 'Live2D', 'Cubism')}")

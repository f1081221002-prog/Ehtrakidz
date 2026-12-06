"""
Satu perintah: layer PNG -> PSD (skala terkontrol) -> PSD2Live CLI -> Tools/Live2DCubism/out/final
    python Tools/Live2DCubism/run_pipeline.py [--atlas 4096] [--scale 0.6667]
Hasil: .cmo3 .moc3 .model3.json .physics3.json .cdi3.json motion3.json + tekstur.
"""
import argparse, os, shutil, subprocess, sys

ap = argparse.ArgumentParser()
ap.add_argument("--char", default="ethrakidz", choices=["ethrakidz", "used8", "used3", "used1", "used2", "used4", "used7", "mcm1", "mcm2", "mcm3", "mcf1", "mcf2", "mcf3"])
ap.add_argument("--atlas", type=int, default=4096)
ap.add_argument("--mesh", type=int, default=28)
ap.add_argument("--scale", type=float, default=None)      # bawaan per karakter
ap.add_argument("--psd2live", default=r"C:\Users\rachm\Live2DTools\PSD2Live\PSD2Live\PSD2Live.exe")
a = ap.parse_args()

root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
env = dict(os.environ, L2D_SCALE=str(a.scale or (0.55 if a.char in ("used1", "used2", "used4", "used7", "mcm1", "mcm2", "mcm3", "mcf1", "mcf2", "mcf3") else 0.6667)))
CHARS = {"ethrakidz": ("build_cubism_psd.py", "Ethrakidz_Cubism.psd", "final"), "used8": ("build_used8_psd.py", "Used8_Cubism.psd", "final_used8"), "used3": ("build_used3_psd.py", "Used3_Cubism.psd", "final_used3"), "used1": ("build_used1_psd.py", "Used1_Cubism.psd", "final_used1"), "used2": ("build_used2_psd.py", "Used2_Cubism.psd", "final_used2"), "used4": ("build_used4_psd.py", "Used4_Cubism.psd", "final_used4"), "used7": ("build_used7_psd.py", "Used7_Cubism.psd", "final_used7"), "mcm1": ("build_mcm1_psd.py", "MCM1_Cubism.psd", "final_mcm1"), "mcm2": ("build_mcm2_psd.py", "MCM2_Cubism.psd", "final_mcm2"), "mcm3": ("build_mcm3_psd.py", "MCM3_Cubism.psd", "final_mcm3"), "mcf1": ("build_mcf1_psd.py", "MCF1_Cubism.psd", "final_mcf1"), "mcf2": ("build_mcf2_psd.py", "MCF2_Cubism.psd", "final_mcf2"), "mcf3": ("build_mcf3_psd.py", "MCF3_Cubism.psd", "final_mcf3")}
build, psdname, finaldir = CHARS[a.char]
subprocess.run([sys.executable, os.path.join(root, "Tools", "Live2DCubism", build)], check=True, env=env)
psd = os.path.join(root, "Tools", "Live2DCubism", "out", psdname)
out = os.path.join(root, "Tools", "Live2DCubism", "out", finaldir)
shutil.rmtree(out, ignore_errors=True); os.makedirs(out)
r = subprocess.run([a.psd2live, "--input", psd, "--output", out, "--atlas", str(a.atlas), "--mesh-spacing", str(a.mesh), "--lang", "en"],
                   capture_output=True, text=True, timeout=900)
print(r.stdout[-900:]); 
if r.returncode not in (0, None): print("exit", r.returncode, r.stderr[-400:])
for dp, _, fs in os.walk(out):
    for f in sorted(fs):
        p = os.path.join(dp, f); print(f"{os.path.relpath(p, out):55s} {os.path.getsize(p)/1024:9.0f} KB")

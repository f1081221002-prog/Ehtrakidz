"""
Membuat Assets/Live2D/Resources/<Nama>_FxMap.json: peta peran -> ID drawable (ArtMesh...) untuk Live2DCubismFx.
ID drawable dibuat PSD2Live berdasarkan urutan, jadi dibaca dari out/<final>/*.psd2live.json setiap model dibangun ulang.
    python Tools/Live2DCubism/make_fxmap.py [--char ethrakidz|used8]
"""
import argparse, json, os
ap = argparse.ArgumentParser(); ap.add_argument("--char", default="ethrakidz", choices=["ethrakidz", "used8", "used3", "used1", "used2", "used4", "used7", "mcm1", "mcm2", "mcm3", "mcf1", "mcf2", "mcf3"]); a = ap.parse_args()
root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
out_dir = os.path.join(root, "Tools", "Live2DCubism", "out")

if a.char == "ethrakidz":
    d = json.load(open(os.path.join(out_dir, "final", "Ethrakidz_Cubism.psd2live.json"), encoding="utf8"))
    m = {l["source"]: l["drawable"] for l in d["layers"]}
    def ids(*names):
        miss = [n for n in names if n not in m]
        if miss: raise SystemExit("layer tidak ada di model: %s" % miss)
        return [m[n] for n in names]
    fx = {
        "armR": ids("handwear-r 1", "handwear-r 2", "handwear-r 3"),
        "armL": ids("handwear-l 1", "handwear-l 2", "handwear-l 3"),
        "ribbon": ids("objects"),
        "hair": ids("facedetail 3", "facedetail 4"),          # Bangs, Hair_Strands
        "mouth": ids("mouth open", "mouth open / Upper lip outline", "mouth open / Lower lip outline"),
        "iris": ids("irides-r", "irides-l"),
        "eyeWhite": ids("eyewhite-r", "eyewhite-l"),
        "lid": ids("facedetail-r", "facedetail-l"),
        "face": ids("face")[0],
        "neck": ids("facedetail")[0],
        "neckTail": ids("neckwear 3")[0],
    }
    name = "Ethrakidz_FxMap.json"
elif a.char == "used8":
    d = json.load(open(os.path.join(out_dir, "final_used8", "Used8_Cubism.psd2live.json"), encoding="utf8"))
    roles = json.load(open(os.path.join(out_dir, "Used8_roles.json"), encoding="utf8"))["roles"]
    m = {l["source"]: l["drawable"] for l in d["layers"]}
    def R(role): return [m[n] for n in roles[role]]
    fx = {
        # armR = lengan KARAKTER-kanan = layar-kiri, berada di BELAKANG badan -> hanya goyang halus, tidak diangkat
        "armR": R("armR"), "armL": R("armL"), "noGestureR": True,
        "armElbow": 0.43, "armWrist": 0.77, "armFinger": 0.89,
        "ribbon": R("ribbon"),
        "hair": R("hair") + R("hairSide"), "hairUp": R("hairUp"),
        "mouth": R("mouthOpen") + [m["mouth open / Upper lip outline"], m["mouth open / Lower lip outline"]],
        "mouthFollow": R("mouthFollow"),
        "iris": [m[roles["irisR"][0]], m[roles["irisL"][0]]],
        "eyeWhite": [m[roles["eyeWhiteR"][0]], m[roles["eyeWhiteL"][0]]],
        "lid": [m[roles["lidR"][0]], m[roles["lidL"][0]]],
        "face": R("face")[0], "neck": R("neck")[0], "neckPin": R("clothes")[0],
        "neckFaceRow": 600.0, "neckFreeRow": 700.0,
    }
    name = "Used8_FxMap.json"
elif a.char == "used1":
    d = json.load(open(os.path.join(out_dir, "final_used1", "Used1_Cubism.psd2live.json"), encoding="utf8"))
    rj = json.load(open(os.path.join(out_dir, "Used1_roles.json"), encoding="utf8")); roles = rj["roles"]
    scale = rj["canvas"]["scale"]; crop = rj["crop"]
    m = {l["source"]: l["drawable"] for l in d["layers"]}
    def R(role): return [m[n] for n in roles.get(role, [])]
    def row(y_psd): return round((y_psd - crop[1]) * scale, 1)       # baris PSD asli -> baris kanvas model
    fx = {
        # lengan: [lengan atas, tangan, lengan bawah] - keduanya di depan badan
        "armR": R("armR"), "armL": R("armL"),
        "armElbow": 0.395, "armWrist": 0.715, "armFinger": 0.855,
        "hair": R("hair"), "hairUp": R("hairUp"),
        "mouthCavity": R("mouthCavity"), "mouthLower": R("mouthLower"), "mouthDropK": 0.82, "mouthRef": R("mouthRef")[0], "mouthCurve": True, "mouthUpper": 0.34,
        "iris": [m[roles["irisR"][0]], m[roles["irisL"][0]]],
        "eyeWhite": [m[roles["eyeWhiteR"][0]], m[roles["eyeWhiteL"][0]]],
        "eyeLash": [m[roles["lashR"][0]], m[roles["lashL"][0]]],
        "eyeClosed": [m[roles["closedR"][0]], m[roles["closedL"][0]]],
        "fxBlink": True,
        "face": R("face")[0],
        # leher SATU lapis: bawah menempel badan, atas mengikuti sebagian dagu (neck_blend.py)
        "neckBend": R("neckBend"), "neckBendRows": [row(1230), row(1530)], "neckFollow": 0.5,
        # hiasan kepala satu lapis (Aksesoris_Depan): [pivotX,pivotY, akarBuluX,akarBuluY, garisBagiX,garisBagiY,kemiringan, pitaMulai,pitaPenuh]
        "ornament": R("ornament")[0], "ornP": [0.40, 0.43, 0.45, 0.36, 0.47, 0.45, 0.425, 0.44, 0.62],
    }
    name = "Used1_FxMap.json"
elif a.char == "used2":
    d = json.load(open(os.path.join(out_dir, "final_used2", "Used2_Cubism.psd2live.json"), encoding="utf8"))
    rj = json.load(open(os.path.join(out_dir, "Used2_roles.json"), encoding="utf8")); roles = rj["roles"]; piv = rj["pivots"]
    scale = rj["canvas"]["scale"]; crop = rj["crop"]
    m = {l["source"]: l["drawable"] for l in d["layers"]}
    def R(role): return [m[n] for n in roles.get(role, [])]
    def row(y_psd): return round((y_psd - crop[1]) * scale, 1)
    def pts(v): return [round((c - crop[i % 2]) * scale, 1) for i, c in enumerate(v)]     # pasangan (x,y) PSD -> kanvas model
    fx = {
        # lengan menekuk dengan tangan bertumpuk di depan badan -> lengan BERSENDI (bahu, siku, pergelangan, ujung jari)
        "armR": R("armR"), "armL": R("armL"), "armJointR": pts(rj["joints"]["armR"]), "armJointL": pts(rj["joints"]["armL"]),
        "mouthCavity": R("mouthCavity"), "mouthLower": R("mouthLower"), "mouthDropK": 0.82, "mouthRef": R("mouthRef")[0], "mouthCurve": True,
        "mouthTeeth": R("mouthTeeth"), "mouthUpper": 0.38, "mouthLowerK": 0.86, "mouthDepth": 1.65,
        "blinkR": R("blinkR"), "blinkL": R("blinkL"), "blinkAt": rj["blinkAt"],
        "iris": [m[roles["irisR"][0]], m[roles["irisL"][0]]],
        "eyeWhite": [m[roles["eyeWhiteR"][0]], m[roles["eyeWhiteL"][0]]],
        "fxBlink": True,
        "face": R("face")[0],
        "neckBend": R("neckBend"), "neckBendRows": [row(1075), row(1245)], "neckFollow": 0.5,
        "braid": R("braid"), "braidAnchor": R("braidAnchor")[0], "braidRows": [row(y) for y in rj["braidRows"]],
        "dangle": R("dangle"), "dangleP": [v for n in roles["dangle"] for v in piv[n]],
    }
    name = "Used2_FxMap.json"
elif a.char == "used4":
    d = json.load(open(os.path.join(out_dir, "final_used4", "Used4_Cubism.psd2live.json"), encoding="utf8"))
    rj = json.load(open(os.path.join(out_dir, "Used4_roles.json"), encoding="utf8")); roles = rj["roles"]
    scale = rj["canvas"]["scale"]; crop = rj["crop"]
    m = {l["source"]: l["drawable"] for l in d["layers"]}
    def R(role): return [m[n] for n in roles.get(role, [])]
    def row(y_psd): return round((y_psd - crop[1]) * scale, 1)
    def joint(v): return [round((c - crop[i % 2]) * scale, 1) for i, c in enumerate(v[:8])] + v[8:]      # titik PSD -> kanvas model; ke-9 = derajat siku
    fx = {
        # hanya lengan layar kiri yang bergestur (armR = karakter kanan); tangan di pinggang diam
        "armR": R("armR"), "armJointR": joint(rj["joints"]["armR"]),
        "mouthCavity": R("mouthCavity"), "mouthLower": R("mouthLower"), "mouthDropK": 0.82, "mouthRef": R("mouthRef")[0], "mouthCurve": True,
        "mouthTeeth": R("mouthTeeth"), "mouthUpper": 0.36, "mouthLowerK": 0.64, "mouthDepth": 1.6, "mouthTeethAt": [0.24, 0.44], "mouthGate": [0.1, 0.34],
        "iris": [m[roles["irisR"][0]], m[roles["irisL"][0]]],
        "eyeWhite": [m[roles["eyeWhiteR"][0]], m[roles["eyeWhiteL"][0]]],
        "fxBlink": True, "blinkR": R("blinkR"), "blinkL": R("blinkL"), "blinkAt": rj["blinkAt"],
        "face": R("face")[0],
        "neckBend": R("neckBend"), "neckBendRows": [row(1665), row(1865)], "neckFollow": 0.5,
        "hair": R("hair"), "hairUp": R("hairUp"),
    }
    name = "Used4_FxMap.json"
elif a.char == "used7":
    d = json.load(open(os.path.join(out_dir, "final_used7", "Used7_Cubism.psd2live.json"), encoding="utf8"))
    rj = json.load(open(os.path.join(out_dir, "Used7_roles.json"), encoding="utf8")); roles = rj["roles"]
    scale = rj["canvas"]["scale"]; crop = rj["crop"]
    m = {l["source"]: l["drawable"] for l in d["layers"]}
    def R(role): return [m[n] for n in roles.get(role, [])]
    def row(y_psd): return round((y_psd - crop[1]) * scale, 1)
    def joint(v): return [round((c - crop[i % 2]) * scale, 1) for i, c in enumerate(v[:8])] + v[8:]
    fx = {
        # mata tertutup visor: tidak ada kedip / iris
        "armR": R("armR"), "armL": R("armL"), "armJointR": joint(rj["joints"]["armR"]), "armJointL": joint(rj["joints"]["armL"]),
        "mouthCavity": R("mouthCavity"), "mouthLower": R("mouthLower"), "mouthDropK": 0.82, "mouthRef": R("mouthRef")[0], "mouthCurve": True,
        "mouthTeeth": R("mouthTeeth"), "mouthUpper": 0.36, "mouthLowerK": 0.70, "mouthDepth": 1.45, "mouthTeethAt": [0.24, 0.44], "mouthGate": [0.1, 0.34],
        "face": R("face")[0],
        "neckBend": R("neckBend"), "neckBendRows": [row(900), row(1075)], "neckFollow": 0.5,
        "braid": R("braid"), "braidAnchor": R("braidAnchor")[0], "braidRows": [row(y) for y in rj["braidRows"]], "braidSway": 0.0045,
        "armShoulderDeg": 1.5, "armWristDeg": 5.0,        # lengan baju lebar: gestur kecil agar lis biru tidak bergelombang
        "hair": R("hair"),
        # lampu biru visor berdenyut pelan (pengganti "hidup"-nya kedip)
        "glow": R("glow"), "glowDim": R("glowDim"), "glowBase": R("glowBase")[0], "glowPeriod": 1.5, "glowMax": 1.0, "glowDimMax": 0.92,
    }
    name = "Used7_FxMap.json"
elif a.char == "mcm1":
    d = json.load(open(os.path.join(out_dir, "final_mcm1", "MCM1_Cubism.psd2live.json"), encoding="utf8"))
    rj = json.load(open(os.path.join(out_dir, "MCM1_roles.json"), encoding="utf8")); roles = rj["roles"]
    scale = rj["canvas"]["scale"]; crop = rj["crop"]
    m = {l["source"]: l["drawable"] for l in d["layers"]}
    def R(role): return [m[n] for n in roles.get(role, [])]
    def row(y_psd): return round((y_psd - crop[1]) * scale, 1)
    def joint(v): return [round((c - crop[i % 2]) * scale, 1) for i, c in enumerate(v[:8])] + v[8:]
    fx = {
        # armR = lengan layar kiri (di depan badan, bergestur); armL = lengan layar kanan (di belakang badan, hanya goyang halus)
        "armR": R("armR"), "armL": R("armL"), "armJointR": joint(rj["joints"]["armR"]), "armJointL": joint(rj["joints"]["armL"]), "noGestureL": True,
        "armShoulderDeg": 1.0, "armWristDeg": 8.0,
        "mouthCavity": R("mouthCavity"), "mouthLower": R("mouthLower"), "mouthDropK": 0.82, "mouthRef": R("mouthRef")[0], "mouthCurve": True,
        "mouthTeeth": R("mouthTeeth"), "mouthUpper": 0.34, "mouthLowerK": 0.66, "mouthDepth": 1.25, "mouthTeethAt": [0.24, 0.44], "mouthGate": [0.1, 0.34],
        "iris": [m[roles["irisR"][0]], m[roles["irisL"][0]]],
        "eyeWhite": [m[roles["eyeWhiteR"][0]], m[roles["eyeWhiteL"][0]]],
        "fxBlink": True, "blinkR": R("blinkR"), "blinkL": R("blinkL"), "blinkAt": rj["blinkAt"],
        # putih mata tidak boleh turun melewati garis kelopak bawah (deformer keduanya berbeda saat kepala menoleh)
        "lid": [m[roles["lidR"][0]], m[roles["lidL"][0]]],
        "gazeK": 0.32,                             # mata 3/4 yang sempit: lirikan diperkecil agar iris tetap di dalam kelopak
        "face": R("face")[0],
        "neckBend": R("neckBend"), "neckBendRows": [row(1500), row(1665)], "neckFollow": 0.5,
        "hair": R("hair"),
    }
    name = "MCM1_FxMap.json"
elif a.char == "mcm2":
    d = json.load(open(os.path.join(out_dir, "final_mcm2", "MCM2_Cubism.psd2live.json"), encoding="utf8"))
    rj = json.load(open(os.path.join(out_dir, "MCM2_roles.json"), encoding="utf8")); roles = rj["roles"]
    scale = rj["canvas"]["scale"]; crop = rj["crop"]
    m = {l["source"]: l["drawable"] for l in d["layers"]}
    def R(role): return [m[n] for n in roles.get(role, [])]
    def row(y_psd): return round((y_psd - crop[1]) * scale, 1)
    def joint(v): return [round((c - crop[i % 2]) * scale, 1) for i, c in enumerate(v[:8])] + v[8:]
    fx = {
        # armR = lengan layar kiri (di depan badan, bergestur); armL = lengan layar kanan (di belakang badan, hanya goyang halus)
        "armR": R("armR"), "armL": R("armL"), "armJointR": joint(rj["joints"]["armR"]), "armJointL": joint(rj["joints"]["armL"]), "noGestureL": True,
        "armShoulderDeg": 1.0, "armWristDeg": 8.0,
        "mouthCavity": R("mouthCavity"), "mouthLower": R("mouthLower"), "mouthDropK": 0.82, "mouthRef": R("mouthRef")[0], "mouthCurve": True,
        "mouthTeeth": R("mouthTeeth"), "mouthUpper": 0.34, "mouthLowerK": 0.66, "mouthDepth": 1.25, "mouthTeethAt": [0.24, 0.44], "mouthGate": [0.1, 0.34],
        "iris": [m[roles["irisR"][0]], m[roles["irisL"][0]]],
        "eyeWhite": [m[roles["eyeWhiteR"][0]], m[roles["eyeWhiteL"][0]]],
        "fxBlink": True, "blinkR": R("blinkR"), "blinkL": R("blinkL"), "blinkAt": rj["blinkAt"],
        # putih mata tidak boleh turun melewati garis kelopak bawah (deformer keduanya berbeda saat kepala menoleh)
        "lid": [m[roles["lidR"][0]], m[roles["lidL"][0]]],
        "gazeK": 0.32,                             # mata 3/4 yang sempit: lirikan diperkecil agar iris tetap di dalam kelopak
        "face": R("face")[0],
        "neckBend": R("neckBend"), "neckBendRows": [row(1175), row(1350)], "neckFollow": 0.5,
        "hair": R("hair"),
    }
    name = "MCM2_FxMap.json"
elif a.char == "mcm3":
    d = json.load(open(os.path.join(out_dir, "final_mcm3", "MCM3_Cubism.psd2live.json"), encoding="utf8"))
    rj = json.load(open(os.path.join(out_dir, "MCM3_roles.json"), encoding="utf8")); roles = rj["roles"]
    scale = rj["canvas"]["scale"]; crop = rj["crop"]
    m = {l["source"]: l["drawable"] for l in d["layers"]}
    def R(role): return [m[n] for n in roles.get(role, [])]
    def row(y_psd): return round((y_psd - crop[1]) * scale, 1)
    def joint(v): return [round((c - crop[i % 2]) * scale, 1) for i, c in enumerate(v[:8])] + v[8:]
    fx = {
        # armR = lengan layar kiri (di depan badan, bergestur); armL = lengan layar kanan (di belakang badan, hanya goyang halus)
        "armR": R("armR"), "armL": R("armL"), "armJointR": joint(rj["joints"]["armR"]), "armJointL": joint(rj["joints"]["armL"]), "noGestureL": True,
        "armShoulderDeg": 1.0, "armWristDeg": 8.0,
        "mouthCavity": R("mouthCavity"), "mouthLower": R("mouthLower"), "mouthDropK": 0.82, "mouthRef": R("mouthRef")[0], "mouthCurve": True,
        "mouthTeeth": R("mouthTeeth"), "mouthUpper": 0.34, "mouthLowerK": 0.66, "mouthDepth": 1.25, "mouthTeethAt": [0.24, 0.44], "mouthGate": [0.1, 0.34],
        "iris": [m[roles["irisR"][0]], m[roles["irisL"][0]]],
        "eyeWhite": [m[roles["eyeWhiteR"][0]], m[roles["eyeWhiteL"][0]]],
        "fxBlink": True, "blinkR": R("blinkR"), "blinkL": R("blinkL"), "blinkAt": rj["blinkAt"],
        # putih mata tidak boleh turun melewati garis kelopak bawah (deformer keduanya berbeda saat kepala menoleh)
        "lid": [m[roles["lidR"][0]], m[roles["lidL"][0]]],
        "gazeK": 0.32,                             # mata 3/4 yang sempit: lirikan diperkecil agar iris tetap di dalam kelopak
        "face": R("face")[0],
        "neckBend": R("neckBend"), "neckBendRows": [row(1180), row(1365)], "neckFollow": 0.5,
        "hair": R("hair"),
    }
    name = "MCM3_FxMap.json"
elif a.char == "mcf1":
    d = json.load(open(os.path.join(out_dir, "final_mcf1", "MCF1_Cubism.psd2live.json"), encoding="utf8"))
    rj = json.load(open(os.path.join(out_dir, "MCF1_roles.json"), encoding="utf8")); roles = rj["roles"]
    scale = rj["canvas"]["scale"]; crop = rj["crop"]
    m = {l["source"]: l["drawable"] for l in d["layers"]}
    def R(role): return [m[n] for n in roles.get(role, [])]
    def row(y_psd): return round((y_psd - crop[1]) * scale, 1)
    def joint(v): return [round((c - crop[i % 2]) * scale, 1) for i, c in enumerate(v[:8])] + v[8:]
    fx = {
        # armR = lengan layar kiri (di belakang badan, hanya goyang halus); armL = lengan layar kanan beserta lengan bajunya (di depan, bergestur)
        "armR": R("armR"), "armL": R("armL"), "armJointR": joint(rj["joints"]["armR"]), "armJointL": joint(rj["joints"]["armL"]), "noGestureR": True,
        "armShoulderDeg": 1.0, "armWristDeg": 8.0,
        "mouthCavity": R("mouthCavity"), "mouthLower": R("mouthLower"), "mouthDropK": 0.82, "mouthRef": R("mouthRef")[0], "mouthCurve": True,
        "mouthTeeth": R("mouthTeeth"), "mouthUpper": 0.34, "mouthLowerK": 0.66, "mouthDepth": 1.25, "mouthTeethAt": [0.24, 0.44], "mouthGate": [0.1, 0.34],
        "iris": [m[roles["irisR"][0]], m[roles["irisL"][0]]],
        "eyeWhite": [m[roles["eyeWhiteR"][0]], m[roles["eyeWhiteL"][0]]],
        "fxBlink": True, "blinkR": R("blinkR"), "blinkL": R("blinkL"), "blinkAt": rj["blinkAt"],
        # putih mata tidak boleh turun melewati garis kelopak bawah (deformer keduanya berbeda saat kepala menoleh)
        "lid": [m[roles["lidR"][0]], m[roles["lidL"][0]]],
        "gazeK": 0.32,                             # mata 3/4 yang sempit: lirikan diperkecil agar iris tetap di dalam kelopak
        "face": R("face")[0],
        "neckBend": R("neckBend"), "neckBendRows": [row(1150), row(1320)], "neckFollow": 0.5,
        "hair": R("hair"),
        # rambut panjang: pangkal ikut kepala, bawah ikut badan, ujung berayun pelan
        "braid": R("braid"), "braidAnchor": R("braidAnchor")[0], "braidRows": [row(y) for y in rj["braidRows"]], "braidSway": 0.0045,
        "lidStick": 16.0,
    }
    name = "MCF1_FxMap.json"
elif a.char == "mcf2":
    d = json.load(open(os.path.join(out_dir, "final_mcf2", "MCF2_Cubism.psd2live.json"), encoding="utf8"))
    rj = json.load(open(os.path.join(out_dir, "MCF2_roles.json"), encoding="utf8")); roles = rj["roles"]
    scale = rj["canvas"]["scale"]; crop = rj["crop"]
    m = {l["source"]: l["drawable"] for l in d["layers"]}
    def R(role): return [m[n] for n in roles.get(role, [])]
    def row(y_psd): return round((y_psd - crop[1]) * scale, 1)
    def joint(v): return [round((c - crop[i % 2]) * scale, 1) for i, c in enumerate(v[:8])] + v[8:]
    fx = {
        # kedua lengan di belakang badan: hanya goyang halus (gestur ke dalam akan tersembunyi di balik rok)
        "armR": R("armR"), "armL": R("armL"), "armJointR": joint(rj["joints"]["armR"]), "armJointL": joint(rj["joints"]["armL"]), "noGestureR": True, "noGestureL": True,
        "armShoulderDeg": 1.0, "armWristDeg": 8.0,
        "mouthCavity": R("mouthCavity"), "mouthLower": R("mouthLower"), "mouthDropK": 0.82, "mouthRef": R("mouthRef")[0], "mouthCurve": True,
        "mouthTeeth": R("mouthTeeth"), "mouthUpper": 0.34, "mouthLowerK": 0.66, "mouthDepth": 1.25, "mouthTeethAt": [0.24, 0.44], "mouthGate": [0.1, 0.34],
        "iris": [m[roles["irisR"][0]], m[roles["irisL"][0]]],
        "eyeWhite": [m[roles["eyeWhiteR"][0]], m[roles["eyeWhiteL"][0]]],
        "fxBlink": True, "blinkR": R("blinkR"), "blinkL": R("blinkL"), "blinkAt": rj["blinkAt"],
        # putih mata tidak boleh turun melewati garis kelopak bawah (deformer keduanya berbeda saat kepala menoleh)
        "lid": [m[roles["lidR"][0]], m[roles["lidL"][0]]],
        "gazeK": 0.32,                             # mata 3/4 yang sempit: lirikan diperkecil agar iris tetap di dalam kelopak
        "face": R("face")[0],
        "neckBend": R("neckBend"), "neckBendRows": [row(1170), row(1385)], "neckFollow": 0.5,
        "hair": R("hair"),
        # rambut bob: hampir seluruhnya ikut kepala, ujung bawah sedikit tertinggal dan berayun
        "braid": R("braid"), "braidAnchor": R("braidAnchor")[0], "braidRows": [row(y) for y in rj["braidRows"]], "braidSway": 0.0028,
        "lidStick": 16.0,
    }
    name = "MCF2_FxMap.json"
elif a.char == "mcf3":
    d = json.load(open(os.path.join(out_dir, "final_mcf3", "MCF3_Cubism.psd2live.json"), encoding="utf8"))
    rj = json.load(open(os.path.join(out_dir, "MCF3_roles.json"), encoding="utf8")); roles = rj["roles"]
    scale = rj["canvas"]["scale"]; crop = rj["crop"]
    m = {l["source"]: l["drawable"] for l in d["layers"]}
    def R(role): return [m[n] for n in roles.get(role, [])]
    def row(y_psd): return round((y_psd - crop[1]) * scale, 1)
    def joint(v): return [round((c - crop[i % 2]) * scale, 1) for i, c in enumerate(v[:8])] + v[8:]
    fx = {
        # lengan di balik lengan baju panjang: hanya TANGAN yang berputar di pergelangan; yang bergestur tangan kanan-layar (terulur)
        "armR": R("armR"), "armL": R("armL"), "armJointR": joint(rj["joints"]["armR"]), "armJointL": joint(rj["joints"]["armL"]), "noGestureR": True,
        "armShoulderDeg": 1.0, "armWristDeg": 3.0,
        "mouthCavity": R("mouthCavity"), "mouthLower": R("mouthLower"), "mouthDropK": 0.82, "mouthRef": R("mouthRef")[0], "mouthCurve": True,
        "mouthTeeth": R("mouthTeeth"), "mouthUpper": 0.34, "mouthLowerK": 0.66, "mouthDepth": 1.25, "mouthTeethAt": [0.24, 0.44], "mouthGate": [0.1, 0.34],
        "iris": [m[roles["irisR"][0]], m[roles["irisL"][0]]],
        "eyeWhite": [m[roles["eyeWhiteR"][0]], m[roles["eyeWhiteL"][0]]],
        "fxBlink": True, "blinkR": R("blinkR"), "blinkL": R("blinkL"), "blinkAt": rj["blinkAt"],
        # putih mata tidak boleh turun melewati garis kelopak bawah (deformer keduanya berbeda saat kepala menoleh)
        "lid": [m[roles["lidR"][0]], m[roles["lidL"][0]]],
        "gazeK": 0.32,                             # mata 3/4 yang sempit: lirikan diperkecil agar iris tetap di dalam kelopak
        "face": R("face")[0],
        "neckBend": R("neckBend"), "neckBendRows": [row(1170), row(1385)], "neckFollow": 0.5,
        "hair": R("hair"),
        # hijab: di sekitar wajah ikut kepala (jangkar = wajah), ujung juntaian ikut badan; nyaris tanpa ayunan
        "braid": R("braid"), "braidAnchor": R("face")[0], "braidRows": [row(y) for y in rj["braidRows"]], "braidSway": 0.0004,
        "lidStick": 16.0,
    }
    name = "MCF3_FxMap.json"
else:  # used3
    d = json.load(open(os.path.join(out_dir, "final_used3", "Used3_Cubism.psd2live.json"), encoding="utf8"))
    rj = json.load(open(os.path.join(out_dir, "Used3_roles.json"), encoding="utf8")); roles = rj["roles"]; piv = rj["pivots"]
    m = {l["source"]: l["drawable"] for l in d["layers"]}
    def R(role): return [m[n] for n in roles.get(role, [])]
    fx = {
        "armR": R("armR"), "armL": R("armL"),
        "armElbow": 0.34, "armWrist": 0.71, "armFinger": 0.87,
        "dangle": R("dangle"), "dangleP": [v for n in roles["dangle"] for v in piv[n]],
        "hair": R("hair") + R("hairSide"), "hairUp": R("hairUp"),
        "mouthCavity": R("mouthCavity"), "mouthLower": R("mouthLower"), "mouthDropK": 0.82, "mouthRef": R("mouthRef")[0],
        "iris": [m[roles["irisR"][0]], m[roles["irisL"][0]]],
        "eyeWhite": [m[roles["eyeWhiteR"][0]], m[roles["eyeWhiteL"][0]]],
        "eyeLash": [m["eyelash-r"], m["eyelash-l"]],
        "eyeClosed": [m["facedetail-r 6"], m["facedetail-l 6"]],
        "fxBlink": True,
        "face": R("face")[0], "neck": R("neck")[0], "neckPin": R("clothes")[0],
        "neckFaceRow": 560.0, "neckFreeRow": 640.0,
    }
    name = "Used3_FxMap.json"
os.makedirs(os.path.join(root, "Assets", "Live2D", "Resources"), exist_ok=True)
dst = os.path.join(root, "Assets", "Live2D", "Resources", name)
json.dump(fx, open(dst, "w", encoding="utf8"), indent=1)
print("FxMap ->", dst)

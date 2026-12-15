# APK Orbitarium, build ke-12: success

- Waktu: 2026-12-16 01:56 WIB
- Commit: 6a2f3393 (build/orbitarium-ringan)
- Halaman: https://github.com/f1081221002-prog/Ehtrakidz/actions/runs/49617455385

## Langkah

- Set up job: success (4 detik)
- Cek lisensi Unity: success (0 detik)
- Kosongkan ruang disk: success (139 detik)
- Ambil proyek: success (7 detik)
- Simpanan Library: success (81 detik)
- Simpanan kunci uji: success (1 detik)
- Buat kunci uji: skipped (0 detik)
- Build APK: success (774 detik)
- Kosongkan disk untuk simpanan: success (1 detik)
- Simpan Library: success (29 detik)
- Ukuran APK: success (0 detik)
- Unggah APK: success (4 detik)
- Post Simpanan kunci uji: success (0 detik)
- Post Ambil proyek: success (0 detik)
- Complete job: success (0 detik)

## Pesan penting

```
  skipActivation: false
Licensing method: personal
Trying to activate all seats ...
Activation processed successfully.
Activation complete.
[BUILD] jenis=harian arsitektur=ARM64 kompilasi=Release/OptimizeSpeed
[BUILD] splash Unity=False
Dependency assembly - System.ServiceModel.Activation.dll
/opt/unity/Editor/Data/il2cpp/build/deploy/UnityLinker --out=Library/Bee/artifacts/Android/ManagedStripped/arm64 --include-link-xml=/github/workspace/Library/Bee/artifacts/UnityLinkerInputs/TypesInScenes.xml --include-link-xml=/github/workspace/Library/Bee/artifacts/UnityLinkerInputs/SerializedTypes.
 0.1 kb	 0.0% Packages/com.unity.timeline/Runtime/Playables/ActivationControlPlayable.cs
 0.1 kb	 0.0% Packages/com.unity.timeline/Runtime/Activation/ActivationPlayableAsset.cs
 0.1 kb	 0.0% Packages/com.unity.timeline/Runtime/Activation/ActivationMixerPlayable.cs
 0.1 kb	 0.0% Packages/com.unity.timeline/Runtime/Activation/ActivationTrack.cs
[BUILD] waktu 00:09:32 Build player
[BUILD] waktu 00:09:06 -Postprocess built player
[BUILD] waktu 00:07:53 --Incremental player build
[BUILD] waktu 00:01:12 --Building Gradle project
[BUILD] hasil=Succeeded semua berkas termasuk simbol debug=1194.0 MB waktu=00:09:32 galat=0 berkas=/github/workspace/build/Android/Orbitarium.apk
[BUILD] APK 106.5 MB
Returning personal license seat
No ULF license file to return - this seat is entitlement-based; returning it through the editor instead.
##[group]Run find build -name '*.apk' -printf '[BUILD] APK final %f %s byte\n'
find build -name '*.apk' -printf '[BUILD] APK final %f %s byte\n'
echo "[BUILD] pustaka ARCore: $(unzip -l "$apk" | grep -oiE 'lib/[^ ]*(arcore|arpresto)[^ ]*' | sort | tr '\n' ' ')"
sudo find Library/Bee -name AndroidManifest.xml -exec grep -hoE '<[^>]*(com\.google\.ar\.core"|camera\.ar|permission\.CAMERA)[^>]*>' {} + | sort -u | sed 's/^/[BUILD] manifest: /' || true
[BUILD] APK final Orbitarium.apk 111627800 byte
[BUILD] pustaka ARCore: lib/arm64-v8a/libUnityARCore.so lib/arm64-v8a/libarcore_sdk_c.so lib/arm64-v8a/libarcore_sdk_jni.so lib/arm64-v8a/libarpresto_api.so 
[BUILD] manifest: <meta-data android:name="com.google.ar.core" android:value="optional" />
[BUILD] manifest: <package android:name="com.google.ar.core" />
[BUILD] manifest: <uses-permission android:name="android.permission.CAMERA" />
```

## Waktu kompilasi shader (detik)

```
       9 TOTAL
       3 Ethrakidz/Orbitarium/PlanetSurface
       2 Hidden/Universal/CoreBlit
```

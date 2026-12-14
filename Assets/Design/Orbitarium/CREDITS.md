# Orbitarium – Sumber & Lisensi

## Tekstur planet, cincin Saturnus, dan langit
Sumber: **Solar System Scope**, https://www.solarsystemscope.com/textures/
Lisensi: **Creative Commons Attribution 4.0 International (CC BY 4.0)**, https://creativecommons.org/licenses/by/4.0/
Tekstur SSS disusun dari data NASA (Blue Marble, Visible Earth, MESSENGER, Magellan, Viking/MGS, Cassini, Voyager, dsb.).

Atribusi wajib (tampilkan juga di layar kredit aplikasi):
> Planet & star textures © Solar System Scope (www.solarsystemscope.com), CC BY 4.0. Modified.

| File proyek | Berkas asli (SSS) | Perubahan |
|---|---|---|
| Textures/Sun/Sun_Color_2k.jpg | 2k_sun.jpg | tidak diubah (warna dipetakan ulang di shader) |
| Textures/Mercury/Mercury_Color_2k.jpg | 2k_mercury.jpg | tidak diubah |
| Textures/Mercury/Mercury_Normal_2k.png | 2k_mercury.jpg | **turunan**: normal map dari high-pass luminans albedo (pendekatan relief kawah) |
| Textures/Venus/Venus_Color_2k.jpg | 2k_venus_atmosphere.jpg | tidak diubah (lapisan awan tebal yang tampak dari luar) |
| Textures/Earth/Earth_Day_2k.jpg | 2k_earth_daymap.jpg | tidak diubah |
| Textures/Earth/Earth_Normal_2k.png | 2k_earth_normal_map.tif | konversi ke PNG |
| Textures/Earth/Earth_Masks_2k.png | 2k_earth_specular_map.tif, 2k_earth_nightmap.jpg, 2k_earth_clouds.jpg | dikemas: R = laut (specular), G = lampu kota (kanal merah peta malam, latar dibuang), B = awan |
| Textures/Mars/Mars_Color_2k.jpg | 2k_mars.jpg | tidak diubah |
| Textures/Mars/Mars_Normal_2k.png | ~~2k_mars.jpg~~ | **diganti 2026-12-10**: sekarang dari data ketinggian MOLA (lihat bagian "Relief & bentuk" di bawah) |
| Textures/Jupiter/Jupiter_Color_2k.jpg | 2k_jupiter.jpg | tidak diubah (saturasi/kontras dinaikkan di material) |
| Textures/Saturn/Saturn_Color_2k.jpg | 2k_saturn.jpg | tidak diubah |
| Textures/Saturn/Saturn_Ring_2k.png | 2k_saturn_ring_alpha.png | diperkecil tingginya menjadi strip 2048×16 |
| Textures/Uranus/Uranus_Color_2k.jpg | 2k_uranus.jpg | tidak diubah |
| Textures/Neptune/Neptune_Color_2k.jpg | 2k_neptune.jpg | tidak diubah |
| Textures/Sky/Sky_MilkyWay_4k.jpg | 8k_stars_milky_way.jpg | **diolah**: diperkecil ke 4K; bintang dipisah dari awan galaksi; awan diregangkan (asinh, soft-clip) dan diwarnai gradien biru tua → ungu → emas; dither anti-banding. Struktur dan posisi tetap dari data asli. |

## Cincin samar (dibuat dari data, bukan gambar)
`Jupiter_Ring_1k.png`, `Uranus_Ring_1k.png`, `Neptune_Ring_1k.png` adalah strip radial yang **disusun dari radius cincin** di:
- NASA NSSDCA *Jovian Rings Fact Sheet*:
  - halo 1,29–1,71 RJ, tebal ±12.500 km
  - cincin utama 1,72–1,806 RJ, tebal < 30 km, tepi luar tajam di orbit Adrastea
  - gossamer Amalthea sampai 2,54 RJ (tebal 2.300 km)
  - gossamer Thebe sampai 3,11 RJ (tebal 8.400 km)

  Ketebalan vertikal dimodelkan dengan 5 lapisan bertumpuk (kurva `ringThickness` di `PlanetData/Jupiter.asset`).
- NASA NSSDCA *Uranian Rings Fact Sheet*: cincin 6, 5, 4, α, β, η, γ, δ, λ, ε (ε = 51.149 km ≈ 2,00 RU). Ditambah cincin debu ν (2,59–2,74 RU, kemerahan) dan μ (3,37–4,03 RU, biru, puncak di orbit Mab), keduanya ditemukan Hubble (Showalter & Lissauer, 2006, *Science* 311:973).
- NASA NSSDCA *Neptunian Rings Fact Sheet*: Galle (41.900 km), Le Verrier (53.200 km), Lassell, Arago (57.200 km), Adams (62.932 km). Lima busur Adams (Courage, Liberté, Égalité 1 & 2, Fraternité, rentang ±40°) mengikuti pengamatan Voyager 2 (1989); posisi sudutnya pendekatan.
https://nssdc.gsfc.nasa.gov/planetary/planetfact.html

Kepekatan sengaja dibuat sangat rendah (material: Jupiter 0,22; Uranus 0,35; Neptunus 0,35 × alpha strip) karena cincin ini sangat redup dibanding Saturnus.

## Satelit, Pluto, Ceres (ditambahkan 2026-12-04)
Peta asli NASA/JPL/USGS/ESA adalah **domain publik**. Kredit tetap dicantumkan.
| File proyek | Sumber | Perubahan |
|---|---|---|
| Moons/Moon_Color_2k.jpg | Solar System Scope 2k_moon.jpg (CC BY 4.0) | tidak diubah |
| Moons/Phobos, Deimos_Color_1k.jpg | Caltech/JPL/USGS (Viking), maps.jpl.nasa.gov mar1kuu2/mar2kuu2 | diwarnai abu kecokelatan |
| Moons/Io_Color_1k.jpg | Caltech/JPL/USGS + warna Galileo (D. Seal, JPL), jup1vss2 | diperkecil |
| Moons/Europa, Ganymede_Color_1k.jpg | Caltech/JPL/USGS (Voyager), jup2vss2/jup3vss2 | diwarnai (Europa krem + garis cokelat-merah) |
| Moons/Mimas_Color_1k.jpg | NASA/JPL-Caltech/Space Science Institute/LPI, PIA17214 (Cassini) | diwarnai abu |
| Moons/Enceladus_Color_1k.jpg | NASA/JPL-Caltech/SSI/LPI, PIA18435 (Cassini) | dicerahkan (albedo ±1) |
| Moons/Titan_Color_1k.jpg | **prosedural** | kabut jingga (penampakan cahaya tampak; permukaan tertutup kabut) |
| Moons/Titania, Oberon, Miranda_Color_1k.jpg | Caltech/JPL/USGS (Voyager 2), ura3/4/5vuu2 | **belahan utara belum pernah dipotret → diisi** warna sekitar + detail dari belahan selatan (pendekatan) |
| Moons/Triton_Color_1k.jpg | NASA/JPL/USGS/LPI (P. Schenk), PIA18668 (Voyager 2) | diwarnai putih–merah muda; wilayah belum terpotret diisi (pendekatan) |
| Moons/Proteus, Nereid (_Color, _Normal) | **prosedural** (kawah acak) | belum ada peta global → **ilustrasi** |
| Pluto/Pluto_Color_2k.jpg | NASA/JHUAPL/SwRI, PIA19858 (New Horizons) | diwarnai krem–cokelat kemerahan; kutub selatan belum terpotret → diisi (pendekatan) |
| Moons/Charon_Color_1k.jpg | NASA/JHUAPL/SwRI, PIA19866 (New Horizons) | diwarnai abu + kutub utara kemerahan (Mordor Macula); wilayah belum terpotret diisi |
| Ceres/Ceres_Color_2k.jpg, Ceres_Normal_2k.png | NASA/JPL-Caltech/UCLA/MPS/DLR/IDA (Dawn FC), USGS Ceres_Dawn_FC_DLR_global_20ppd_Oct2015 | diperkecil; normal map dari high-pass albedo |

Data orbit: Ceres dari **JPL Small-Body Database API** (presisi penuh, epoch JD 2461200,5). Pluto dari JPL Approximate Positions Tabel 1. Elemen rata-rata satelit dari JPL SSD "Planetary Satellite Mean Elements". Ukuran dan periode dari dokumen profil planet. Bulan: elemen rata-rata J2000 (Meeus, *Astronomical Algorithms*).

## Komet Halley (ditambahkan 2026-12-04)
| Berkas / data | Sumber | Catatan |
|---|---|---|
| Halley/Halley_Color_1k.jpg, Halley_Normal_1k.png | **prosedural** (noise + cekungan acak, CPU) | ilustrasi; inti Halley hanya dipotret sebagian oleh Giotto/Vega 1986 → tidak ada peta global. Dicerahkan dari albedo asli 0,04 |
| Elemen orbit 1P/Halley | **JPL Small-Body Database** (ssd.jpl.nasa.gov/tools/sbdb_lookup.html, 1P) | a, e, i, Ω, ω, tp presisi penuh; periode dari perihelion 1986-02-09 & 2061-07-28 |
| Ukuran inti 16 × 8 × 7,5 km, albedo 0,04, rotasi ±52,8 jam | Keller dkk. 1986 (*Nature* 321:320, Giotto HMC); NASA Solar System Exploration "Comet Halley" | |
| Batas aktivitas & panjang ekor | NASA "Comets" (science.nasa.gov/solar-system/comets); pengamatan Halley 1910/1986 (ekor ±0,2–0,3 SA) | model disederhanakan, lihat SKALA.md §3B |
| Ekor & koma | **shader prosedural** (tanpa tekstur) | |

## Relief & bentuk (ditambahkan 2026-12-10)
Data ketinggian NASA adalah **domain publik**. Kredit tetap dicantumkan.
| File proyek | Sumber | Pengolahan |
|---|---|---|
| Textures/Moons/Moon_Normal_2k.png, Moon_Height_2k.png | **LRO LOLA** via NASA Scientific Visualization Studio, *CGI Moon Kit* (SVS ID 4720; Ernie Wright, Noah Petro), berkas `ldem_16_uint.tif` (16 piksel/derajat) | diperkecil ke 2048×1024 (rata-rata kotak); diselaraskan ke peta warna dengan korelasi silang (geser 1 piksel); normal map dari gradien ketinggian (dilebihkan ×2,9 agar terbaca di layar, rata di dekat kutub); peta ketinggian 8-bit linear, rentang −8.657…+10.495 m |
| Textures/Mars/Mars_Normal_2k.png, Mars_Height_2k.png | **MGS MOLA** MEGDR (PDS Geosciences Node, Washington University), berkas `megt90n000eb.img` (meg016, 16 piksel/derajat) | sama seperti Bulan; geser 180° (MOLA mulai di 0° BT, peta warna di 180° BB); dilebihkan ×8,2 di normal map; rentang −8.118…+21.148 m (Hellas sampai Olympus Mons) |
| Textures/Moons/{Phobos, Deimos, Mimas, Ganymede, Charon, Oberon, Titania}_Normal_1k.png | peta warna masing-masing (tabel satelit di atas) | **turunan**: high-pass luminans albedo (pendekatan relief kawah, bukan data ketinggian) |
| Textures/Detail/Rock_Detail_1k.png | **prosedural** (CPU, mulus diulang) | R/G = normal mikro (kawah kecil + butiran), B = variasi albedo; hanya tampak saat kamera sangat dekat |
| Resources/Orbitarium/Jupiter_Color_4k.jpg, Saturn_Color_4k.jpg | Solar System Scope `8k_jupiter.jpg`, `8k_saturn.jpg` (CC BY 4.0) | diperkecil ke 4096×2048; hanya dimuat di grafis Tinggi; posisi sama persis dengan versi 2K (korelasi 0,999, geser 0) |
| Meshes/Shape_{Phobos, Deimos, Proteus, Nereid, Halley}.asset | **prosedural** (ShapeMeshBuilder) | **ilustrasi**: ukuran triaksial dari data satelit/komet; Phobos dengan kawah Stickney & Limtoc, Deimos dengan cekungan kutub selatan, Proteus dengan Pharos, Halley berbentuk kacang (Keller dkk. 1986, *Nature* 321:320); letak & kedalaman kawah pendekatan |

Model cahaya & warna (tanpa berkas data):
- **Lommel–Seeliger** (I ∝ μ0/(μ0+μ)) untuk regolit benda tanpa atmosfer, ditambah lonjakan oposisi saat sudut fase < ±5° (Hapke, *Theory of Reflectance and Emittance Spectroscopy*, 2012).
- **Cahaya pantulan planet** (earthshine, Jupiter-shine): albedo geometrik dari NASA Planetary Fact Sheet (Bumi 0,434; Mars 0,170; Jupiter 0,538; Saturnus 0,499; Uranus 0,488; Neptunus 0,442; Pluto 0,52); kekuatan ∝ log10(albedo·(R/d)²), dibatasi agar sisi malam tetap gelap.
- **Warna asteroid menurut jenis spektral**: tipe S (batuan, kemerahan) dominan di sabuk dalam, tipe C (karbon, gelap) di sabuk luar, tipe M (logam) ±6%, mengikuti pola DeMeo & Carry (2014, *Nature* 505:629). Warna pendekatan.

## Data fisik & orbit
- **NASA Planetary Fact Sheet** (NSSDCA, D. R. Williams): radius rata-rata, periode rotasi sideris, kemiringan sumbu, periode revolusi, flattening.
  https://nssdc.gsfc.nasa.gov/planetary/factsheet/
- **JPL Solar System Dynamics – Approximate Positions of the Planets** (E. M. Standish), Tabel 1, elemen Kepler J2000 (a, e, I, L, ϖ, Ω), berlaku 1800–2050.
  https://ssd.jpl.nasa.gov/planets/approx_pos.html
- **IAU WGCCRE 2015** (Archinal dkk., 2018, *Celestial Mechanics and Dynamical Astronomy* 130:22): arah kutub rotasi (RA/Dec J2000), dikonversi ke bujur ekliptika (ε = 23,4392911°).
- Orientasi Bima Sakti: matriks ekuatorial → galaktik IAU (J2000), digabung dengan rotasi ekliptika.

Diunduh: 2026-12-03. Skrip pengolah (Pillow + numpy, CPU) tidak disimpan di proyek; langkahnya tercatat di tabel di atas.
Semua angka disimpan di aset `PlanetData/*.asset` dan bisa diganti (misalnya dengan data jurnal Scopus) tanpa mengubah kode.

// Korona Matahari: quad billboard di pusat Matahari (satu pass, aditif HDR, ikut bloom di Medium/High).
// Semua pola dijangkarkan ke permukaan Matahari yang BERPUTAR (bukan ke layar):
// arah tepi di layar diubah ke ruang Matahari lewat _OrbitariumSunWorldToSpin (diisi SunBody).
// - Streamer korona: noise 3D pada arah tepi, ikut berputar dan berubah pelan.
// - Kromosfer: cincin tipis merah tepat di tepi cakram, dengan spikula halus.
// - Korona luar: pendar samar yang jauh.
// - Prominensa: lengkung plasma merah-jingga berakar di titik tetap pada permukaan; terbawa rotasi,
//   muncul dari balik tepi lalu tenggelam di sisi lain, dan tumbuh/pudar dalam siklusnya.
// - Lidah api di sepanjang tepi (_Flames): menjilat naik-turun terus-menerus.
// - Prominensa bergerak: plasma mengalir sepanjang lengkungnya, lengkungnya bergoyang dan berdenyut.
// Satuan q = radius siluet Matahari (1 = tepi cakram yang terlihat, sudah dikoreksi perspektif).
// Tingkat grafis Rendah (_OrbitariumLowTier = 1): satu oktaf streamer, tanpa prominensa/spikula.
Shader "Ethrakidz/Orbitarium/SunCorona"
{
    Properties
    {
        [NoScaleOffset] _NoiseTex ("Noise 3D", 3D) = "" {}
        [HDR] _CoronaColor ("Warna Korona", Color) = (1.0, 0.72, 0.38, 1)
        _Intensity ("Intensitas", Range(0, 6)) = 1.4
        _SunRadius ("Radius Matahari (dunia)", Float) = 7
        _Extent ("Luas Korona (× radius)", Range(1.2, 6)) = 3.2
        _Falloff ("Laju Pudar", Range(0.5, 12)) = 5
        _Rays ("Kekuatan Streamer", Range(0, 1)) = 0.7
        _RaySpeed ("Kecepatan Streamer", Range(0, 1)) = 0.05
        _OuterGlow ("Korona Luar", Range(0, 1)) = 0.35
        [HDR] _ChromoColor ("Warna Kromosfer", Color) = (1.0, 0.32, 0.14, 1)
        _Chromo ("Kekuatan Kromosfer", Range(0, 4)) = 1.6
        [HDR] _PromColor ("Warna Prominensa", Color) = (1.0, 0.3, 0.12, 1)
        _Prominence ("Kekuatan Prominensa", Range(0, 4)) = 2.5
        _Flames ("Lidah Api di Tepi", Range(0, 3)) = 1.2
        _PromSpeed ("Kecepatan Siklus Prominensa", Range(0.1, 4)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-30" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Corona"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #define ORB_NOISE_TEXTURE
            #include "OrbitariumNoise.hlsl"

            #define PROM_COUNT 5

            CBUFFER_START(UnityPerMaterial)
                float4 _CoronaColor, _ChromoColor, _PromColor;
                float _Intensity, _SunRadius, _Extent, _Falloff, _Rays, _RaySpeed;
                float _OuterGlow, _Chromo, _Prominence, _PromSpeed, _Flames;
            CBUFFER_END

            float4x4 _OrbitariumSunWorldToSpin;   // global dari SunBody (rotasi saja)

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 q : TEXCOORD0;
                // Kolom matriks view → ruang Matahari: sama untuk semua piksel, cukup dihitung sekali per titik sudut.
                nointerpolation float3 spinX : TEXCOORD1;
                nointerpolation float3 spinY : TEXCOORD2;
                // Tiap prominensa: (sudut, jarak akar, setengah lebar, tinggi) dan (terang, benih, tebal, goyangan).
                nointerpolation float4 promA[PROM_COUNT] : TEXCOORD3;
                nointerpolation float4 promB[PROM_COUNT] : TEXCOORD8;
            };

            // View → ruang Matahari berputar. Jika global belum diisi (mis. mode Edit), pakai ruang dunia.
            float3x3 ViewToSpin()
            {
                float3x3 w2s = (float3x3)_OrbitariumSunWorldToSpin;
                if (abs(determinant(w2s)) < 0.5) w2s = float3x3(1, 0, 0, 0, 1, 0, 0, 0, 1);
                float3x3 v2w = (float3x3)UNITY_MATRIX_I_V;
                return mul(w2s, v2w);
            }

            // Bentuk satu prominensa berakar di titik permukaan (ruang Matahari), sama untuk semua piksel → dihitung di titik sudut.
            // s2v = ruang Matahari → view.
            void ProminenceShape(float idx, float t, float3x3 s2v, out float4 A, out float4 B)
            {
                float period = 26.0 + idx * 7.0;
                float ph = t / period + OrbHash11(idx * 3.7 + 0.5);
                float cyc = floor(ph);
                float life = frac(ph);
                float fade = smoothstep(0.0, 0.18, life) * (1.0 - smoothstep(0.62, 1.0, life));
                float seed = cyc * 7.13 + idx * 19.7;

                // Akar: lintang ±(6°–40°), bujur acak, tetap selama satu siklus (ikut rotasi).
                float lat = (0.1 + 0.6 * OrbHash11(seed + 5.3)) * (OrbHash11(seed + 6.1) < 0.5 ? -1.0 : 1.0);
                float lon = OrbHash11(seed) * 6.2831853;
                float cl = sqrt(1.0 - lat * lat);
                float3 v = mul(s2v, float3(cl * cos(lon), lat, cl * sin(lon)));
                float theta = atan2(v.y, v.x);
                float rb = sqrt(saturate(1.0 - v.z * v.z));               // jarak akar dari pusat di layar

                float w = 0.07 + 0.09 * OrbHash11(seed + 1.3);           // setengah lebar (radian)
                float h = (0.12 + 0.16 * OrbHash11(seed + 2.9))          // tinggi (radius)
                          * (0.75 + 0.25 * smoothstep(0.0, 0.5, life));   // naik pelan saat muncul
                if (rb + h < 0.99) fade = 0;                              // terlalu jauh di depan/belakang cakram
                // Berdenyut pelan dan bergoyang: makin tinggi makin jauh tertiup.
                h *= 1.0 + 0.08 * sin(t * 0.8 + idx * 3.3);
                A = float4(theta, rb, w, h);
                B = float4(fade, seed, 0.016 + 0.014 * OrbHash11(seed + 4.1), w * 0.55 * sin(t * 0.5 + idx * 2.1));
            }

            float Prominence(float a, float r, float idx, float t, float4 A, float4 B)
            {
                float rb = A.y, w = A.z, h = A.w, thick = B.z;
                float y = (r - rb) / h;
                float da = a - A.x - B.w * saturate(y);
                da -= 6.2831853 * round(da / 6.2831853);
                float p = 0.0;
                UNITY_BRANCH if (B.x > 0.0 && abs(da) < w * 1.6 && y < 1.6)
                {
                    // Setengah elips (da/w)^2 + ((r-rb)/h)^2 = 1, jarak ~ |f| / |grad f|.
                    float u = da / w;
                    // Tepi lengkung bergolak, bukan garis lingkaran yang sempurna.
                    float wob = OrbNoise3(float3(u * 2.6, y * 2.6 - t * 0.45, B.y)) - 0.5;
                    float f = u * u + y * y - 1.0 + wob * 0.32;
                    float2 grad = float2(2.0 * u / w, 2.0 * y / h);
                    float dist = abs(f) / max(length(grad), 1e-3);
                    float loop = exp(-dist * dist / (thick * thick)) * step(rb - 0.01, r);
                    float inside = saturate(-f) * step(rb, r) * 0.12;      // plasma samar di dalam lengkung
                    // Gumpalan plasma mengalir dari satu kaki ke kaki lainnya.
                    float along = atan2(max(y, 0.0), u);
                    float flick = 0.35 + 1.1 * smoothstep(0.25, 0.8, OrbNoise3(float3(along * 4.5 - t * 1.1, length(float2(u, y)) * 4.0, t * 0.25 + idx * 11.0)));
                    float above = smoothstep(0.985, 1.01, r);              // bagian di atas cakram tertutup
                    p = (loop + inside) * flick * B.x * above;
                }
                return p;
            }

            // Grafis Rendah: pinggiran korona yang hampir tak terlihat tidak digambar (luasnya hampir separuh korona).
            float Extent() { return _OrbitariumLowTier > 0.5 ? min(_Extent, 2.0) : _Extent; }

            Varyings vert (Attributes v)
            {
                Varyings o;
                float extent = Extent();
                float3 centerVS = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                float size = _SunRadius * extent * 2.0;
                float3 posVS = centerVS + float3(v.positionOS.xy * size, 0);
                o.positionCS = TransformWViewToHClip(posVS);
                // Dari dekat, siluet bola tampak lebih besar daripada radiusnya di bidang pusat:
                // R / sqrt(1 - (R/d)^2). Bagi supaya r = 1 tepat di tepi cakram yang terlihat.
                float s = saturate(_SunRadius / max(length(centerVS), 1e-3));
                float k = rsqrt(max(1.0 - s * s, 0.05));
                o.q = v.positionOS.xy * 2.0 * extent / k;
                float3x3 s2v = transpose(ViewToSpin());
                o.spinX = s2v[0]; o.spinY = s2v[1];
                [unroll] for (int n = 0; n < PROM_COUNT; n++) ProminenceShape((float)n, _Time.y * _PromSpeed, s2v, o.promA[n], o.promB[n]);
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float r = length(i.q);
                float extent = Extent();
                if (r > extent) return 0;
                bool low = _OrbitariumLowTier > 0.5;
                float2 dir = i.q / max(r, 1e-4);
                float t = _Time.y;
                float x = max(r - 1.0, 0.0);

                float3 dS = i.spinX * dir.x + i.spinY * dir.y;   // arah tepi di ruang Matahari berputar

                // --- Streamer: noise 3D pada arah tepi (ikut rotasi, tanpa sambungan) ---
                float ts = t * _RaySpeed;
                float n = OrbNoise3(dS * 3.2 + float3(0, 0, ts * 0.6 + x * 0.12));
                UNITY_BRANCH if (!low) n = n * 0.6 + 0.4 * OrbNoise3(dS * 8.5 + float3(17.0, 3.0, ts * 1.1 - x * 0.2));
                float streak = smoothstep(0.25, 0.85, n);
                float rays = lerp(1.0, 0.35 + 1.3 * streak, _Rays);

                float inner = exp(-x * _Falloff);                         // korona dalam (K-corona)
                float stream = exp(-x * _Falloff * 0.38) * streak * _Rays * 0.55;  // streamer menjulur jauh
                float outer = exp(-x * 1.1) * 0.09 * _OuterGlow;          // korona luar (F-corona)
                float fadeEdge = 1.0 - smoothstep(extent * 0.72, extent, r);
                // Korona dalam diredupkan bila lidah api aktif, supaya bentuk apinya terlihat.
                inner *= lerp(1.0, 0.45, saturate(_Flames));
                float3 col = _CoronaColor.rgb * _Intensity * (inner * rays + stream + outer) * fadeEdge;

                // --- Kromosfer: cincin tipis merah di tepi ---
                float ring = smoothstep(0.975, 1.0, r) * (1.0 - smoothstep(1.0, 1.035, r));
                UNITY_BRANCH if (!low)
                {
                    float spic = OrbNoise3(dS * 45.0 + float3(0, 0, t * 0.25));
                    ring *= 0.7 + 0.6 * spic;

                    // Lidah api: tinggi berubah di sepanjang tepi, polanya bergerak naik menjauhi Matahari.
                    if (_Flames > 0.0 && x < 0.2)
                    {
                        float big = smoothstep(0.35, 0.75, OrbNoise3(dS * 5.0 + float3(t * 0.1, 0.0, 0.0)));
                        float bend = (OrbNoise3(dS * 9.0 + float3(0.0, t * 0.3, -x * 14.0)) - 0.5) * 0.25;
                        float lick = OrbNoise3((dS + bend * x * 4.0) * 24.0 + dS * (t * 0.7 - x * 16.0));
                        float tall = 0.02 + (0.03 + 0.15 * big) * smoothstep(0.25, 0.8, lick);
                        float flame = saturate((1.0 - x / tall) * 1.8) * smoothstep(0.985, 1.0, r) * saturate(_Flames);
                        float3 fire = lerp(_PromColor.rgb, float3(1.0, 0.62, 0.2), saturate(1.0 - x / (tall * 0.6))) * max(_Flames, 1.0);
                        col = lerp(col, fire, flame * 0.85);
                    }
                }
                col += _ChromoColor.rgb * _Chromo * ring;

                // --- Prominensa ---
                UNITY_BRANCH if (!low && _Prominence > 0.0 && r < 1.5)
                {
                    float tp = t * _PromSpeed;
                    float a = atan2(dir.y, dir.x);
                    float p = 0;
                    [unroll] for (int k = 0; k < PROM_COUNT; k++) p += Prominence(a, r, (float)k, tp, i.promA[k], i.promB[k]);
                    col = lerp(col, _PromColor.rgb * (0.5 + 0.35 * _Prominence) + float3(0.0, 0.2, 0.05) * p, saturate(p * _Prominence * 0.6));
                }
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}

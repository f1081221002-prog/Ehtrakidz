// Permukaan planet Orbitarium (URP, ringan untuk mobile).
// Cahaya dihitung dari posisi Matahari global (_OrbitariumSunPosition) tanpa redaman jarak,
// sehingga planet luar tetap terlihat. Sisi malam tetap sedikit terlihat (_Ambient).
// Tingkat grafis: keyword global ORBITARIUM_TIER_LOW / ORBITARIUM_TIER_HIGH (Medium = tanpa keyword).
// Tambahan:
// - _FLOW: pita awan mengalir (kecepatan berbeda per lintang) + pusaran bintik (Bintik Merah Besar dll.),
//   memakai dua sampel bergantian (flow map) agar pola tidak terus memelintir. Mati di tingkat Rendah.
// - Bayangan gerhana/transit satelit (OrbitariumEclipse.hlsl, data dari EclipseShadowSystem). Semua tingkat.
// - Aurora di kutub (hanya Tinggi, _Aurora > 0).
// - Regolit benda tanpa atmosfer (_LunarLambert > 0): hukum Lommel–Seeliger, I ∝ μ0/(μ0+μ), sehingga Bulan
//   purnama terang rata sampai ke tepi (seperti dilihat dari Bumi) dan relief memudar saat purnama.
//   Lonjakan oposisi (_Opposition): sedikit lebih terang saat Matahari tepat di belakang pengamat. Semua tingkat.
// - Cahaya pantulan planet induk (earthshine/planetshine) di sisi malam satelit: _ShineDir/_ShineColor dari
//   EclipseShadowSystem (MaterialPropertyBlock). Semua tingkat.
// - _DETAIL: kawah kecil berulang yang muncul saat kamera dekat (Sedang/Tinggi; perlu normal map).
// - _TERRAINSHADOW: bayangan relief di dekat terminator dari peta ketinggian asli (Tinggi saja; Bulan LOLA, Mars MOLA).
Shader "Ethrakidz/Orbitarium/PlanetSurface"
{
    Properties
    {
        _BaseMap ("Albedo (equirectangular)", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Saturation ("Saturasi", Range(0, 2)) = 1
        _Contrast ("Kontras", Range(0.5, 2)) = 1
        [Toggle(_NORMALMAP)] _UseNormal ("Pakai Normal Map", Float) = 0
        [NoScaleOffset][Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
        _NormalStrength ("Kekuatan Normal", Range(0, 8)) = 1
        [Toggle(_EARTH)] _UseEarth ("Fitur Bumi (laut, lampu malam, bayangan awan)", Float) = 0
        [NoScaleOffset] _MaskMap ("Mask (R laut, G lampu kota, B awan)", 2D) = "black" {}
        _OceanSpecular ("Kilau Laut", Range(0, 2)) = 0.6
        _OceanGloss ("Ketajaman Kilau", Range(4, 256)) = 48
        [HDR] _NightColor ("Warna Lampu Kota", Color) = (1.0, 0.72, 0.42, 1)
        _NightIntensity ("Intensitas Lampu Kota", Range(0, 4)) = 1.2
        _CloudShadow ("Bayangan Awan", Range(0, 1)) = 0.35
        _CloudShadowOffset ("Geser Bayangan Awan (UV)", Range(0, 0.01)) = 0.002
        [Toggle(_RINGSHADOW)] _UseRingShadow ("Bayangan Cincin di Planet", Float) = 0
        [NoScaleOffset] _RingTex ("Tekstur Cincin (alpha)", 2D) = "black" {}
        _RingInner ("Radius Dalam Cincin (× R)", Float) = 1.24
        _RingOuter ("Radius Luar Cincin (× R)", Float) = 2.27
        _RingShadow ("Kekuatan Bayangan Cincin", Range(0, 1)) = 0.85
        _Ambient ("Cahaya Sisi Malam", Range(0, 0.2)) = 0.025
        _Wrap ("Kelembutan Terminator", Range(0, 0.5)) = 0.12
        [HDR] _RimColor ("Warna Atmosfer Tepi", Color) = (0.35, 0.6, 1.0, 1)
        _RimPower ("Ketebalan Atmosfer Tepi", Range(0.5, 12)) = 4
        _RimStrength ("Kekuatan Atmosfer Tepi", Range(0, 3)) = 0
        [Toggle(_FLOW)] _UseFlow ("Awan Mengalir (planet gas, Venus)", Float) = 0
        _FlowParams ("Aliran: kecepatan (u/dtk), seragam, ekuator cos(lat), jet sin(lat n)", Vector) = (0, 0, 0, 0)
        _FlowBands ("Jumlah Jet (n)", Float) = 12
        _FlowPeriod ("Periode Silang (dtk)", Float) = 14
        _SpotParams ("Pusaran: u, v, radius (v), kecepatan (rad/dtk, + = berlawanan jarum jam)", Vector) = (0, 0, 0, 0)
        _Aurora ("Aurora (Tinggi saja)", Range(0, 3)) = 0
        [HDR] _AuroraColor ("Warna Aurora Bawah", Color) = (0.25, 1.0, 0.5, 1)
        [HDR] _AuroraColor2 ("Warna Aurora Atas", Color) = (0.75, 0.3, 1.0, 1)
        _AuroraOval ("Kolatitude Oval (derajat)", Range(5, 40)) = 20
        _AuroraWidth ("Lebar Oval (derajat)", Range(1, 15)) = 5
        _LunarLambert ("Regolit: Lommel–Seeliger (0 = Lambert)", Range(0, 1)) = 0
        _Opposition ("Lonjakan Oposisi", Range(0, 1)) = 0
        [Toggle(_DETAIL)] _UseDetail ("Detail Dekat (kawah kecil, perlu normal map)", Float) = 0
        [NoScaleOffset] _DetailMap ("Detail (RG normal, B albedo; berulang)", 2D) = "gray" {}
        _DetailScale ("Ulangan Detail per Keliling", Float) = 24
        _DetailStrength ("Kekuatan Detail", Range(0, 2)) = 0.8
        _DetailFade ("Pudar Detail: jarak mulai, jarak penuh (× radius)", Vector) = (8, 3.5, 0, 0)
        [Toggle(_TERRAINSHADOW)] _UseTerrainShadow ("Bayangan Relief (Tinggi; perlu normal map)", Float) = 0
        [NoScaleOffset] _HeightMap ("Peta Ketinggian (R, linear)", 2D) = "black" {}
        _HeightScale ("Rentang Ketinggian (× R, sudah diperbesar)", Range(0, 0.1)) = 0.03
        _ShadowReach ("Jangkauan Bayangan (× R)", Range(0.002, 0.1)) = 0.03
        _TerrainShadow ("Kekuatan Bayangan Relief", Range(0, 1)) = 0.85
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "PlanetForward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _EARTH
            #pragma shader_feature_local _RINGSHADOW
            #pragma shader_feature_local _FLOW
            #pragma shader_feature_local _DETAIL
            #pragma shader_feature_local _TERRAINSHADOW
            #pragma multi_compile _ ORBITARIUM_TIER_LOW ORBITARIUM_TIER_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "OrbitariumNoise.hlsl"
            #include "OrbitariumEclipse.hlsl"

            TEXTURE2D(_BaseMap);   SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_MaskMap);   SAMPLER(sampler_MaskMap);
            TEXTURE2D(_RingTex);   SAMPLER(sampler_RingTex);
            TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
            TEXTURE2D(_HeightMap); SAMPLER(sampler_HeightMap);

            float4 _OrbitariumSunPosition; // xyz = posisi Matahari (dunia)
            float4 _OrbitariumCloudParams; // x = putaran awan (UV u) milik Bumi
            // Cahaya planet induk (MaterialPropertyBlock dari EclipseShadowSystem; 0 = tidak ada):
            // _ShineDir.xyz = arah ke planet (dunia), .w = kekuatan × fraksi piringan planet yang terang.
            float4 _ShineDir;
            float4 _ShineColor;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Saturation, _Contrast;
                half _NormalStrength;
                half _OceanSpecular, _OceanGloss;
                half4 _NightColor;
                half _NightIntensity;
                half _CloudShadow, _CloudShadowOffset;
                float _RingInner, _RingOuter, _RingShadow;
                half _Ambient, _Wrap;
                half4 _RimColor;
                half _RimPower, _RimStrength;
                float4 _FlowParams, _SpotParams;
                float _FlowBands, _FlowPeriod;
                float _Aurora;
                float4 _AuroraColor, _AuroraColor2;
                float _AuroraOval, _AuroraWidth;
                float _LunarLambert, _Opposition;
                float _DetailScale, _DetailStrength;
                float4 _DetailFade;
                float _HeightScale, _ShadowReach, _TerrainShadow;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
            };
            // Varyings sengaja float (bukan half): interpolator fp16 menghasilkan bintik blok
            // di sebagian GPU (teruji di Intel Iris Xe D3D11). Biaya di mobile sangat kecil.
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                #if defined(_NORMALMAP) && !defined(ORBITARIUM_TIER_LOW)
                float4 tangentWS  : TEXCOORD3;
                #endif
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = n.normalWS;
                #if defined(_NORMALMAP) && !defined(ORBITARIUM_TIER_LOW)
                o.tangentWS = float4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                #endif
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            // Geser pita + putar di sekitar bintik, untuk waktu-aliran tt (detik).
            float2 FlowUV(float2 uv, float tt)
            {
                float lat = (uv.y - 0.5) * PI;
                // Hanya bagian yang berbeda per lintang (geser seragam ditangani terpisah, tanpa silang).
                float prof = _FlowParams.z * cos(lat) + _FlowParams.w * sin(lat * _FlowBands);
                uv.x += _FlowParams.x * prof * tt;
                if (_SpotParams.z > 0.0)
                {
                    // Pusaran: dihitung dalam satuan sudut yang sama (u mencakup 360°, v 180°).
                    float2 c = _SpotParams.xy;
                    float2 d = uv - c;
                    d.x -= round(d.x);
                    d.x *= 2.0;
                    float r = length(d) / _SpotParams.z;
                    if (r < 1.0)
                    {
                        float f = (1.0 - r) * (1.0 - r);
                        float ang = _SpotParams.w * tt * f;
                        float sn = sin(ang), cs = cos(ang);
                        d = float2(d.x * cs - d.y * sn, d.x * sn + d.y * cs);
                        d.x *= 0.5;
                        uv = c + d;
                    }
                }
                return uv;
            }

            half3 SampleAlbedo(float2 uv)
            {
                #if defined(_FLOW) && !defined(ORBITARIUM_TIER_LOW)
                    float P = max(_FlowPeriod, 0.5);
                    float ph0 = frac(_Time.y / P);
                    float ph1 = frac(_Time.y / P + 0.5);
                    float w0 = 1.0 - abs(1.0 - 2.0 * ph0);
                    uv.x += frac(_FlowParams.x * _FlowParams.y * _Time.y);   // rotasi seragam (super-rotasi Venus)
                    half3 a0 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, FlowUV(uv, ph0 * P)).rgb;
                    half3 a1 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, FlowUV(uv, ph1 * P)).rgb;
                    return lerp(a1, a0, w0);
                #else
                    return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                #endif
            }

            half4 frag (Varyings i) : SV_Target
            {
                half3 albedo = SampleAlbedo(i.uv) * _BaseColor.rgb;
                half lumA = dot(albedo, half3(0.299h, 0.587h, 0.114h));
                albedo = lerp(lumA.xxx, albedo, _Saturation);
                albedo = saturate((albedo - 0.45h) * _Contrast + 0.45h);
                half3 geoN = normalize(i.normalWS);
                half3 N = geoN;
                float3 centerWS = TransformObjectToWorld(float3(0, 0, 0));
                #if defined(_NORMALMAP) && !defined(ORBITARIUM_TIER_LOW)
                    half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv), _NormalStrength);
                    half3 T = normalize(i.tangentWS.xyz);
                    half3 B = cross(geoN, T) * i.tangentWS.w;
                    N = normalize(nTS.x * T + nTS.y * B + nTS.z * geoN);
                    #if defined(_DETAIL)
                        // Detail dekat: memudar menurut jarak kamera (× radius benda, seragam per objek → cabang koheren)
                        // dan lintang (ubin equirectangular memipih ke arah kutub).
                        float4x4 o2w = GetObjectToWorldMatrix();
                        float rWS = 0.5 * length(float3(o2w._m00, o2w._m10, o2w._m20));
                        float distR = distance(_WorldSpaceCameraPos, centerWS) / max(rWS, 1e-6);
                        float distFade = saturate((_DetailFade.x - distR) / max(_DetailFade.x - _DetailFade.y, 1e-3));
                        UNITY_BRANCH if (distFade > 0.002)
                        {
                            half3 dt = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, i.uv * float2(_DetailScale, _DetailScale * 0.5)).rgb;
                            half k = (half)(distFade * saturate((sin(i.uv.y * PI) - 0.42) / 0.3) * _DetailStrength);
                            N = normalize(N + ((dt.r * 2.0h - 1.0h) * T + (dt.g * 2.0h - 1.0h) * B) * k);
                            albedo *= 1.0h + (dt.b - 0.5h) * 0.6h * k;
                        }
                    #endif
                #endif

                half3 L = normalize(_OrbitariumSunPosition.xyz - i.positionWS);
                half3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
                half ndlGeo = dot(geoN, L);
                // Terminator lembut dari normal geometri; normal map hanya memodulasi selisih relief.
                half day = saturate((ndlGeo + _Wrap) / (1.0h + _Wrap));
                half diff = day * saturate(1.0h + (dot(N, L) - ndlGeo) * 1.5h);
                if (_LunarLambert > 0.0)
                {
                    // Lommel–Seeliger: I ∝ μ0/(μ0+μ). Purnama (μ0 = μ) → terang rata sampai tepi;
                    // relief (selisih normal map) ikut memudar saat purnama, seperti Bulan asli.
                    half muG = saturate(dot(geoN, V));
                    half lsGeo = min(2.0h * day / max(day + muG, 0.05h), 1.5h);
                    half mu0N = saturate(dot(N, L)), muN = saturate(dot(N, V)), mu0G = saturate(ndlGeo);
                    half relief = 2.0h * mu0N / max(mu0N + muN, 0.05h) - 2.0h * mu0G / max(mu0G + muG, 0.05h);
                    half diffLS = lsGeo * saturate(1.0h + relief * 1.2h);
                    diff = lerp(diff, diffLS, (half)_LunarLambert);
                }
                // Lonjakan oposisi: bayangan antarbutir regolit tersembunyi saat Matahari tepat di belakang pengamat (< ±5°).
                float cosPhase = dot((float3)L, (float3)V);
                diff *= (half)(1.0 + _Opposition * exp((cosPhase - 1.0) * 250.0));

                #if defined(_RINGSHADOW)
                    // Bayangan cincin: sinar titik permukaan → Matahari dipotong bidang ekuator (y = 0, ruang objek;
                    // bola objek berjari-jari 0,5 = 1 R). Kepekatan cincin di titik potong = bayangan.
                    float3 pOS = TransformWorldToObject(i.positionWS);
                    float3 lOS = TransformWorldToObjectDir(L, true);
                    if (abs(lOS.y) > 1e-4)
                    {
                        float tHit = -pOS.y / lOS.y;
                        if (tHit > 0.0)
                        {
                            float2 q = pOS.xz + lOS.xz * tHit;
                            float rr = length(q) / 0.5;
                            float u = (rr - _RingInner) / max(_RingOuter - _RingInner, 1e-3);
                            if (u > 0.0 && u < 1.0)
                            {
                                float ringA = SAMPLE_TEXTURE2D_LOD(_RingTex, sampler_RingTex, float2(u, 0.5), 0).a;
                                diff *= 1.0 - ringA * _RingShadow;
                            }
                        }
                    }
                #endif

                #if defined(_TERRAINSHADOW) && defined(_NORMALMAP) && defined(ORBITARIUM_TIER_HIGH)
                    // Bayangan relief dekat terminator: sinar ke Matahari diuji di 6 titik peta ketinggian (satuan R).
                    // Turunan UV dihitung di luar cabang agar pemilihan mip tetap benar.
                    // Batas bawah = -_Wrap (di sana day = 0, jadi tidak ada undakan); elevasi Matahari dijepit ≥ 0
                    // agar zona senja lembut (_Wrap) tidak ikut digelapkan: hanya relief yang lebih tinggi yang membayangi.
                    float2 duvdx = ddx(i.uv), duvdy = ddy(i.uv);
                    UNITY_BRANCH if (ndlGeo > -_Wrap && ndlGeo < 0.4h)
                    {
                        float3 lT = float3(dot((float3)L, (float3)T), dot((float3)L, (float3)B), dot((float3)L, (float3)geoN));
                        float horiz = max(length(lT.xy), 1e-4);
                        float tanE = max(lT.z, 0.0) / horiz;
                        float cosLat = max(sin(i.uv.y * PI), 0.05);
                        float2 stepUV = float2(lT.x / (TWO_PI * cosLat), lT.y / PI) / horiz * (_ShadowReach / 6.0);
                        float h0 = SAMPLE_TEXTURE2D_GRAD(_HeightMap, sampler_HeightMap, i.uv, duvdx, duvdy).r;
                        float occ = 0.0;
                        [unroll] for (int k = 1; k <= 6; k++)
                        {
                            float hk = SAMPLE_TEXTURE2D_GRAD(_HeightMap, sampler_HeightMap, i.uv + stepUV * k, duvdx, duvdy).r;
                            float above = (hk - h0) * _HeightScale - tanE * (_ShadowReach * k / 6.0);
                            occ = max(occ, saturate(above / max(_HeightScale * 0.03, 1e-6)));
                        }
                        occ *= saturate((0.4 - ndlGeo) * 10.0);   // memudar ke 0 di batas atas cabang
                        diff *= (half)(1.0 - occ * _TerrainShadow);
                    }
                #endif

                // Bayangan gerhana / transit satelit.
                float3 ecl = OrbEclipseLight(i.positionWS, centerWS);
                half3 col = albedo * (diff * ecl + _Ambient);
                // Cahaya pantulan planet induk (earthshine): menerangi sisi malam satelit yang menghadap planet.
                col += albedo * (half3)_ShineColor.rgb * (saturate(dot(N, (half3)_ShineDir.xyz)) * (half)_ShineDir.w * (1.0h - day));

                #if defined(_EARTH)
                    half3 m = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv).rgb;
                    // Bayangan awan (awan berputar sedikit lebih cepat dari permukaan).
                    float2 cuv = i.uv + float2(_OrbitariumCloudParams.x + _CloudShadowOffset, 0);
                    half cloud = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, cuv).b;
                    col *= 1.0h - cloud * _CloudShadow * day;
                    // Kilau Matahari di laut (padam di bayangan gerhana).
                    half3 H = normalize(L + V);
                    half spec = pow(saturate(dot(geoN, H)), _OceanGloss) * m.r * _OceanSpecular * day;
                    col += spec * ecl;
                    #if defined(ORBITARIUM_TIER_HIGH)
                        // Lampu kota: muncul mulai senja (terminator) dan penuh di sisi malam.
                        half night = saturate(-ndlGeo * 3.0h + 0.25h);
                        half lights = saturate(m.g * 1.6h);
                        col += lights * night * _NightColor.rgb * _NightIntensity * (1.0h - cloud * 0.5h);
                    #endif
                #endif

                half rim = pow(1.0h - saturate(dot(geoN, V)), _RimPower) * _RimStrength;
                col += rim * _RimColor.rgb * saturate(ndlGeo + 0.35h);

                #if defined(ORBITARIUM_TIER_HIGH)
                    if (_Aurora > 0.0)
                    {
                        // Oval aurora di sekitar kedua kutub (sumbu putar = y objek), tirai bergerak pelan.
                        float3 d = normalize(TransformWorldToObject(i.positionWS));
                        float colat = degrees(acos(saturate(abs(d.y))));
                        float x = (colat - _AuroraOval) / _AuroraWidth;
                        float band = exp(-x * x);
                        if (band > 0.01)
                        {
                            float t = _Time.y;
                            float curtain = smoothstep(0.3, 0.85, OrbNoise3(d * 9.0 + float3(0.0, t * 0.3, t * 0.11)));
                            curtain *= 0.55 + 0.45 * OrbNoise3(d * 27.0 + float3(t * 0.5, 0.0, -t * 0.2));
                            float nightF = lerp(0.3, 1.0, saturate(-ndlGeo * 2.5 + 0.5));
                            float limb = 1.0 + 2.5 * pow(1.0 - saturate(dot(geoN, V)), 3.0);
                            float3 ac = lerp(_AuroraColor.rgb, _AuroraColor2.rgb, saturate(-x * 0.5 + 0.5));
                            col += ac * band * curtain * nightF * limb * _Aurora;
                        }
                    }
                #endif

                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}

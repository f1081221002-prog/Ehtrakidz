// Permukaan Matahari: unlit emisif.
// - Granulasi "mendidih" (noise 3D di ruang objek, berubah pelan dengan waktu) dicampur pola peta foto.
// - Plasma mengalir (_Flow): gas panas naik di tengah sel, menyebar, lalu turun di tepinya. Di Matahari asli satu granula
//   selebar ±1.000 km dan berganti tiap ±10 menit (teleskop DKIST/SDO); di sini dipercepat dan diperbesar agar terlihat.
//   _Flow = 0 mengembalikan permukaan yang tenang.
// - Bintik Matahari (umbra + penumbra) di sabuk lintang aktif, berubah sangat pelan.
// - Fakula (bercak terang) di dekat tepi.
// - Limb darkening berwarna: pusat putih-kuning, tepi jingga-merah (seperti foto teleskop berfilter).
// Kecerahan sengaja dijaga: hanya kanal merah sedikit > 1 (ikut bloom tipis), hijau/biru < 1
// supaya pola permukaan tidak terpotong jadi putih polos (masalah versi lama, _Intensity 2,2).
// Tingkat grafis Rendah (_OrbitariumLowTier = 1): satu oktaf granulasi, tanpa fakula.
Shader "Ethrakidz/Orbitarium/SunSurface"
{
    Properties
    {
        [NoScaleOffset] _NoiseTex ("Noise 3D", 3D) = "" {}
        _BaseMap ("Fotosfer (equirectangular)", 2D) = "white" {}
        [HDR] _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Intensity ("Intensitas", Range(0, 8)) = 1.3
        _LimbDarkening ("Limb Darkening (u)", Range(0, 1)) = 0.5
        _Contrast ("Kontras Granulasi", Range(0, 1)) = 0.5
        [HDR] _ColorDark ("Warna Granula Gelap", Color) = (1.0, 0.55, 0.16, 1)
        [HDR] _ColorBright ("Warna Granula Terang", Color) = (1.0, 0.9, 0.68, 1)
        [HDR] _LimbColor ("Warna Tepi", Color) = (1.0, 0.45, 0.12, 1)
        _GranScale ("Skala Granulasi", Range(4, 80)) = 34
        _GranMix ("Campuran Granulasi Prosedural", Range(0, 1)) = 0.6
        _BoilSpeed ("Kecepatan Mendidih", Range(0, 1)) = 0.12
        _Flow ("Aliran Plasma", Range(0, 1)) = 0.8
        _FlowSpeed ("Kecepatan Aliran", Range(0, 1)) = 0.15
        _Spots ("Jumlah Bintik Matahari", Range(0, 1)) = 0.55
        _Faculae ("Kekuatan Fakula", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "SunForward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #define ORB_NOISE_TEXTURE
            #include "OrbitariumNoise.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _Tint;
                float _Intensity, _LimbDarkening, _Contrast;
                float4 _ColorDark, _ColorBright, _LimbColor;
                float _GranScale, _GranMix, _BoilSpeed, _Flow, _FlowSpeed, _Spots, _Faculae;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            // Varyings sengaja float (bukan half): interpolator fp16 menghasilkan bintik blok di sebagian GPU (teruji di Intel Iris Xe D3D11).
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 dirOS : TEXCOORD3;   // arah dari pusat (ruang objek): ikut rotasi Matahari
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.dirOS = v.positionOS.xyz;
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float3 d = normalize(i.dirOS);
                bool low = _OrbitariumLowTier > 0.5;
                float t = _Time.y * _BoilSpeed;

                // --- Pola foto (luminans saja; peta sumber terlalu jenuh) ---
                float3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                float lum = dot(tex, float3(0.3, 0.59, 0.11));
                float texT = saturate((lum - 0.25) / 0.6);

                // --- Granulasi mendidih: sel terang dengan celah gelap ---
                // Aliran: arus besar yang berputar pelan membelokkan semua pola di atasnya.
                float ft = _Time.y * _FlowSpeed;
                float3 swirl = 0;
                float lanes = 0, cells = 0.5;
                UNITY_BRANCH if (_Flow > 0.0)
                {
                    swirl.x = OrbNoise3(d * 4.0 + float3(0.0, ft * 0.5, 3.7)) - 0.5;
                    swirl.yz = float2(-0.7, 1.0) * swirl.x;   // Rendah: satu sampel arus untuk ketiga sumbu
                    UNITY_BRANCH if (!low)
                    {
                        swirl.y = OrbNoise3(d * 4.0 + float3(ft * 0.45, 9.2, 0.0)) - 0.5;
                        swirl.z = OrbNoise3(d * 4.0 + float3(5.1, 0.0, -ft * 0.4)) - 0.5;
                    }
                    float3 fp = d * 12.0 + swirl * 4.5;
                    float n1 = OrbNoise3(fp + float3(ft, 0.0, -ft * 0.6));
                    float n2 = n1;
                    UNITY_BRANCH if (!low) n2 = OrbNoise3(fp * 2.1 + swirl * 2.0 + float3(-ft * 1.3, ft, 7.0));
                    cells = n1 * 0.55 + n2 * 0.45;
                    lanes = 1.0 - abs(2.0 * cells - 1.0);      // urat terang di antara sel
                    lanes = smoothstep(0.8, 1.0, lanes);
                }
                float3 gp = d * _GranScale + swirl * (_GranScale * 0.16 * _Flow);
                float g = OrbNoise3(gp + float3(t, -0.7 * t, 0.4 * t));
                UNITY_BRANCH if (!low) g = g * 0.65 + 0.35 * OrbNoise3(gp * 2.3 + float3(-0.6 * t, 0.9 * t, 13.1));
                g = smoothstep(0.22, 0.78, g);
                float pat = lerp(texT, g, _GranMix);
                pat = lerp(0.6, pat, _Contrast);
                float3 c = lerp(_ColorDark.rgb, _ColorBright.rgb, pat);
                // Suhu plasma: merah-jingga (mendingin, turun) → jingga → kuning → putih panas (baru naik).
                float heat = saturate(smoothstep(0.2, 0.8, cells) * 0.5 + (g - 0.5) * 0.42 + lanes * 0.2 + (texT - 0.5) * 0.15 + 0.17);
                float3 hot = lerp(float3(0.72, 0.2, 0.025), float3(0.97, 0.44, 0.07), smoothstep(0.0, 0.35, heat));
                hot = lerp(hot, float3(1.0, 0.68, 0.2), smoothstep(0.3, 0.65, heat));
                hot = lerp(hot, float3(1.05, 0.93, 0.62), smoothstep(0.62, 1.0, heat));
                c = lerp(c, hot, _Flow);

                // --- Limb darkening berwarna ---
                float mu = saturate(dot(normalize(i.normalWS), normalize(GetWorldSpaceViewDir(i.positionWS))));
                float edge = 1.0 - mu;
                float limb = 1.0 - _LimbDarkening * (1.0 - sqrt(mu));
                c = lerp(c, _LimbColor.rgb, saturate(edge * edge * 1.15));

                // --- Bintik Matahari: sabuk lintang 8°–35° (|y| ~0,14–0,57), berubah sangat pelan ---
                float lat = abs(d.y);
                float belt = smoothstep(0.08, 0.2, lat) * (1.0 - smoothstep(0.45, 0.62, lat));
                // Daerah aktif (skala besar) mengelompokkan bintik kecil, seperti grup bintik asli.
                UNITY_BRANCH if (belt > 0.0)
                {
                    float region = smoothstep(0.5, 0.75, OrbNoise3(d * 2.6 + float3(31.7, 0, _Time.y * 0.003)));
                    float sp = 0.0;
                    UNITY_BRANCH if (region > 0.0) sp = OrbNoise3(d * 17.0 + float3(-7.3, 4.1, _Time.y * 0.006));
                    float act = sp * belt * region * (0.85 + 0.3 * _Spots);   // _Spots: lebih banyak/besar
                    float pen = smoothstep(0.63, 0.68, act);
                    float umb = smoothstep(0.71, 0.75, act);
                    c *= lerp(1.0, 0.58, pen);
                    c = lerp(c, float3(0.42, 0.12, 0.03), umb * 0.85);
                }

                // --- Fakula: bercak terang yang hanya tampak di dekat tepi ---
                UNITY_BRANCH if (!low)
                {
                    float fa = smoothstep(0.62, 0.8, OrbNoise3(d * 9.0 + float3(5.2, 9.9, _Time.y * 0.01)));
                    c += _ColorBright.rgb * fa * _Faculae * 0.45 * smoothstep(0.35, 0.85, edge) * (0.4 + belt);
                }

                return float4(c * _Tint.rgb * _Intensity * limb, 1);
            }
            ENDHLSL
        }
    }
}

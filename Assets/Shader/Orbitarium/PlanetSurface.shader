// Permukaan planet Orbitarium (URP, ringan untuk mobile).
// Cahaya dihitung dari posisi Matahari global (_OrbitariumSunPosition) tanpa redaman jarak,
// sehingga planet luar tetap terlihat. Sisi malam tetap sedikit terlihat (_Ambient).
// Tingkat grafis: keyword global ORBITARIUM_TIER_LOW / ORBITARIUM_TIER_HIGH (Medium = tanpa keyword).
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
            #pragma multi_compile _ ORBITARIUM_TIER_LOW ORBITARIUM_TIER_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);   SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_MaskMap);   SAMPLER(sampler_MaskMap);
            TEXTURE2D(_RingTex);   SAMPLER(sampler_RingTex);

            float4 _OrbitariumSunPosition; // xyz = posisi Matahari (dunia)
            float4 _OrbitariumCloudParams; // x = putaran awan (UV u) milik Bumi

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

            half4 frag (Varyings i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half lumA = dot(albedo, half3(0.299h, 0.587h, 0.114h));
                albedo = lerp(lumA.xxx, albedo, _Saturation);
                albedo = saturate((albedo - 0.45h) * _Contrast + 0.45h);
                half3 geoN = normalize(i.normalWS);
                half3 N = geoN;
                #if defined(_NORMALMAP) && !defined(ORBITARIUM_TIER_LOW)
                    half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv), _NormalStrength);
                    half3 T = normalize(i.tangentWS.xyz);
                    half3 B = cross(geoN, T) * i.tangentWS.w;
                    N = normalize(nTS.x * T + nTS.y * B + nTS.z * geoN);
                #endif

                half3 L = normalize(_OrbitariumSunPosition.xyz - i.positionWS);
                half3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
                half ndlGeo = dot(geoN, L);
                // Terminator lembut dari normal geometri; normal map hanya memodulasi selisih relief.
                half day = saturate((ndlGeo + _Wrap) / (1.0h + _Wrap));
                half diff = day * saturate(1.0h + (dot(N, L) - ndlGeo) * 1.5h);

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

                half3 col = albedo * (diff + _Ambient);

                #if defined(_EARTH)
                    half3 m = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv).rgb;
                    // Bayangan awan (awan berputar sedikit lebih cepat dari permukaan).
                    float2 cuv = i.uv + float2(_OrbitariumCloudParams.x + _CloudShadowOffset, 0);
                    half cloud = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, cuv).b;
                    col *= 1.0h - cloud * _CloudShadow * day;
                    // Kilau Matahari di laut.
                    half3 H = normalize(L + V);
                    half spec = pow(saturate(dot(geoN, H)), _OceanGloss) * m.r * _OceanSpecular * day;
                    col += spec.xxx;
                    #if defined(ORBITARIUM_TIER_HIGH)
                        // Lampu kota: muncul mulai senja (terminator) dan penuh di sisi malam.
                        half night = saturate(-ndlGeo * 3.0h + 0.25h);
                        half lights = saturate(m.g * 1.6h);
                        col += lights * night * _NightColor.rgb * _NightIntensity * (1.0h - cloud * 0.5h);
                    #endif
                #endif

                half rim = pow(1.0h - saturate(dot(geoN, V)), _RimPower) * _RimStrength;
                col += rim * _RimColor.rgb * saturate(ndlGeo + 0.35h);

                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}

// Cangkang atmosfer (sphere sedikit lebih besar dari planet): pendar lembut yang memuncak tepat di tepi planet,
// memudar halus ke luar (tepi cangkang) dan ke dalam (di atas permukaan) → tanpa garis tepi tegas.
// Lebih terang di sisi siang. Additive, tidak menulis depth.
// _Sunset: pita jingga-merah di garis senja/fajar (Bumi). _Forward: hamburan maju = kabut menyala saat
// planet membelakangi Matahari (cincin biru Pluto dari New Horizons, kabut Titan/Venus/Mars).
Shader "Ethrakidz/Orbitarium/PlanetAtmosphere"
{
    Properties
    {
        [HDR] _AtmoColor ("Warna Atmosfer", Color) = (0.35, 0.62, 1.0, 1)
        _Strength ("Kekuatan", Range(0, 4)) = 1.2
        _ShellScale ("Skala Cangkang (= atmosphereScale)", Range(1.005, 1.3)) = 1.05
        _InnerFalloff ("Pudar ke Dalam", Range(0.5, 12)) = 3.5
        _OuterSoftness ("Kelembutan ke Luar", Range(0.5, 4)) = 1.6
        _NightSide ("Pendar Sisi Malam", Range(0, 1)) = 0.04
        [HDR] _SunsetColor ("Warna Senja", Color) = (1.0, 0.42, 0.14, 1)
        _Sunset ("Kekuatan Senja", Range(0, 2)) = 0
        _Forward ("Hamburan Maju (cahaya dari belakang)", Range(0, 4)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-5" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Atmosphere"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _OrbitariumSunPosition;
            CBUFFER_START(UnityPerMaterial)
                float4 _AtmoColor;
                float _Strength, _ShellScale, _InnerFalloff, _OuterSoftness, _NightSide;
                float4 _SunsetColor;
                float _Sunset, _Forward;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 L = normalize(_OrbitariumSunPosition.xyz - i.positionWS);
                float ndv = saturate(dot(N, V));
                // ndv di cangkang tepat pada garis tepi planet:
                float limb = sqrt(saturate(1.0 - 1.0 / (_ShellScale * _ShellScale)));
                float t = ndv / max(limb, 1e-3);
                float glow = (t < 1.0) ? pow(t, _OuterSoftness) : exp(-(t - 1.0) * _InnerFalloff);
                float ndl = dot(N, L);
                float day = saturate(ndl * 0.8 + 0.35);
                // Senja/fajar: pita di sekitar terminator, warnanya bergeser ke jingga-merah.
                float dusk = exp(-(ndl + 0.05) * (ndl + 0.05) / 0.045) * _Sunset;
                float3 tint = lerp(_AtmoColor.rgb, _SunsetColor.rgb, saturate(dusk));
                // Hamburan maju: kamera melihat ke arah Matahari melewati atmosfer.
                float fwd = pow(saturate(dot(-V, L)), 6.0) * _Forward;
                float3 col = tint * glow * _Strength * (max(day, _NightSide) + dusk * 0.6 + fwd);
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}

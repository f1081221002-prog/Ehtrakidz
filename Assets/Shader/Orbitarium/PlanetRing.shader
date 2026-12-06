// Cincin planet (annulus, dua sisi). Strip tekstur radial: u = dalam→luar, rgb warna, a kepekatan.
// Pencahayaan dari posisi Matahari: sisi terkena cahaya lebih terang, sisi belakang tembus cahaya redup.
// Bayangan planet pada cincin dihitung analitis (ray-sphere) di ruang objek (radius planet = 1).
Shader "Ethrakidz/Orbitarium/PlanetRing"
{
    Properties
    {
        [NoScaleOffset] _RingTex ("Strip Cincin (u = radial)", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Opacity ("Kepekatan", Range(0, 1.5)) = 1
        _Brightness ("Kecerahan", Range(0, 3)) = 1.1
        _Backlit ("Sisi Belakang (tembus cahaya)", Range(0, 1)) = 0.35
        _Ambient ("Cahaya Sekitar", Range(0, 0.3)) = 0.05
        _ShadowStrength ("Bayangan Planet", Range(0, 1)) = 0.9
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Ring"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_RingTex); SAMPLER(sampler_RingTex);
            float4 _OrbitariumSunPosition;

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Opacity, _Brightness, _Backlit, _Ambient, _ShadowStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 positionOS : TEXCOORD2; float layerWeight : TEXCOORD3; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.positionOS = v.positionOS.xyz;
                o.uv = v.uv;
                o.layerWeight = v.color.a; // bobot lapisan (cincin tebal); 1 untuk cincin datar
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                // u = radial, v = sudut keliling (busur cincin, mis. Adams Neptunus).
                float4 tex = SAMPLE_TEXTURE2D(_RingTex, sampler_RingTex, i.uv);
                tex.a *= i.layerWeight;
                float3 N = normalize(TransformObjectToWorldNormal(float3(0, 1, 0)));
                float3 L = normalize(_OrbitariumSunPosition.xyz - i.positionWS);
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
                float ndl = dot(N, L);
                float ndv = dot(N, V);
                float lit = (ndl * ndv > 0) ? (0.45 + 0.55 * sqrt(abs(ndl))) : _Backlit * (0.5 + 0.5 * sqrt(abs(ndl)));

                // Bayangan planet: sinar dari titik cincin ke Matahari memotong bola radius 1 (ruang objek)?
                float3 lo = normalize(TransformWorldToObjectDir(L, false));
                float3 p = i.positionOS;
                float b = dot(p, lo);
                float c = dot(p, p) - 1.0;
                float disc = b * b - c;
                float shadow = (b < 0.0) ? smoothstep(0.0, 0.08, disc) : 0.0;
                lit *= 1.0 - shadow * _ShadowStrength;

                float3 col = tex.rgb * _Tint.rgb * (lit * _Brightness + _Ambient);
                return float4(col, saturate(tex.a * _Opacity * _Tint.a));
            }
            ENDHLSL
        }
    }
}

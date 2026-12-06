// Koma komet: quad billboard di inti, inti putih terang + halo kehijauan (emisi C₂ / CN) yang memudar.
// Ukuran minimum dalam piksel agar komet aktif tetap terlihat dari jauh. Additive HDR.
// Data lewat MaterialPropertyBlock (CometTail.cs): _Coma = (radius dunia, radius min px, intensitas, -).
Shader "Ethrakidz/Orbitarium/CometComa"
{
    Properties
    {
        [HideInInspector] _Coma ("Radius, min px, intensitas", Vector) = (0.4, 7, 1, 0)
        [HideInInspector] _ComaColor ("Warna", Color) = (0.75, 1.15, 1, 1)
        _CoreSharpness ("Ketajaman Inti", Range(5, 120)) = 45
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-19" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "CometComa"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Coma, _ComaColor;
                float _CoreSharpness;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 q : TEXCOORD0; float dim : TEXCOORD1; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 c = TransformObjectToWorld(float3(0, 0, 0));
                float3 cVS = TransformWorldToView(c);
                float pixel = max(-cVS.z, 1e-3) * 2.0 / (UNITY_MATRIX_P[1][1] * 1080.0);
                float r = max(_Coma.x, _Coma.y * pixel);
                o.dim = max(sqrt(saturate(_Coma.x / r)), 0.6);
                float3 pVS = cVS + float3(v.positionOS.xy * 2.0 * r, 0);   // quad bawaan ±0,5 → ±r
                o.positionCS = TransformWViewToHClip(pVS);
                o.q = v.positionOS.xy * 2.0;
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float r = length(i.q);
                if (r > 1.0) return 0;
                float core = exp(-r * r * _CoreSharpness);
                float halo = (1.0 / (1.0 + r * 10.0) - 1.0 / 11.0) * 1.1;
                float edge = 1.0 - smoothstep(0.55, 1.0, r);
                float3 col = _ComaColor.rgb * halo * edge + float3(1.2, 1.2, 1.15) * core;
                return float4(col * _Coma.z * i.dim, 1);
            }
            ENDHLSL
        }
    }
}

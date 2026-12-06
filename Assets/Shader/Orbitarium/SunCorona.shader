// Korona Matahari: quad billboard di pusat Matahari, pendar radial + semburan (streamer) yang bergerak pelan.
// Additive HDR (ikut bloom di Medium/High). Bagian di belakang cakram Matahari tertutup depth.
Shader "Ethrakidz/Orbitarium/SunCorona"
{
    Properties
    {
        [HDR] _CoronaColor ("Warna Korona", Color) = (1.0, 0.72, 0.38, 1)
        _Intensity ("Intensitas", Range(0, 6)) = 1.6
        _SunRadius ("Radius Matahari (dunia)", Float) = 7
        _Extent ("Luas Korona (× radius)", Range(1.2, 6)) = 3.2
        _Falloff ("Laju Pudar", Range(0.5, 12)) = 4.5
        _Rays ("Kekuatan Semburan", Range(0, 1)) = 0.45
        _RaySpeed ("Kecepatan Semburan", Range(0, 1)) = 0.05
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

            CBUFFER_START(UnityPerMaterial)
                float4 _CoronaColor;
                float _Intensity, _SunRadius, _Extent, _Falloff, _Rays, _RaySpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 q : TEXCOORD0; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 centerVS = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                float size = _SunRadius * _Extent * 2.0;
                float3 posVS = centerVS + float3(v.positionOS.xy * size, 0);
                o.positionCS = TransformWViewToHClip(posVS);
                o.q = v.positionOS.xy * 2.0 * _Extent;  // satuan: radius Matahari
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float r = length(i.q);                       // 1 = tepi cakram
                if (r > _Extent) return 0;
                float a = atan2(i.q.y, i.q.x);
                float t = _Time.y * _RaySpeed;
                float rays = 0.55 + 0.45 * sin(a * 9.0 + sin(a * 4.0 + t * 3.0) * 1.6 + t)
                                  * (0.6 + 0.4 * sin(a * 17.0 - t * 2.0));
                float x = max(r - 0.97, 0.0);
                float glow = exp(-x * _Falloff) ;
                float halo = exp(-x * _Falloff * 0.35) * 0.25;
                float edge = 1.0 - smoothstep(_Extent * 0.75, _Extent, r);
                float v = (glow * lerp(1.0, rays, _Rays) + halo) * edge;
                return float4(_CoronaColor.rgb * _Intensity * v, 1);
            }
            ENDHLSL
        }
    }
}

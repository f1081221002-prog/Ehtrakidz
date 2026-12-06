// Lingkaran penanda planet: ukuran konstan di layar, memudar saat planet sudah terlihat besar.
// Mesh = Quad (±0,5) di pusat planet; diekstrusi di ruang layar.
Shader "Ethrakidz/Orbitarium/PlanetMarker"
{
    Properties
    {
        [PerRendererData] _MarkerColor ("Warna", Color) = (0.4, 0.75, 1, 1)
        [PerRendererData] _PlanetRadius ("Radius Planet", Float) = 0.5
        [PerRendererData] _MarkerStyle ("Ukuran px, Mulai pudar px, Hilang px", Vector) = (28, 5, 16, 0)
        _RingRadius ("Radius Lingkaran (0..1)", Range(0.3, 0.95)) = 0.78
        _RingWidth ("Tebal Lingkaran (0..1)", Range(0.02, 0.4)) = 0.12
        _Brightness ("Kecerahan", Range(0.2, 3)) = 1.3
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Marker"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MarkerColor;
                float _PlanetRadius;
                float4 _MarkerStyle;
                float _RingRadius, _RingWidth, _Brightness;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float fade : TEXCOORD1; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 center = TransformObjectToWorld(float3(0, 0, 0));
                float3 toCam = _WorldSpaceCameraPos - center;
                float dist = max(length(toCam), 1e-3);
                // Geser ke arah kamera sejauh radius planet agar tidak tertutup planetnya sendiri.
                center += toCam / dist * min(_PlanetRadius * 1.05, dist * 0.5);
                float4 c = TransformWorldToHClip(center);
                float scale = _ScreenParams.y / 1080.0;
                float rpx = _PlanetRadius / dist * abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y * 0.5;
                float sizePx = max(_MarkerStyle.x * scale, rpx * 2.6);
                c.xy += v.positionOS.xy * sizePx / (_ScreenParams.xy * 0.5) * c.w;
                o.positionCS = c;
                o.uv = v.uv;
                o.fade = 1.0 - smoothstep(_MarkerStyle.y * scale, _MarkerStyle.z * scale, rpx);
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float d = length(i.uv - 0.5) * 2.0;
                float ring = 1.0 - smoothstep(0.0, _RingWidth * 0.5, abs(d - _RingRadius));
                float halo = saturate(1.0 - d) * 0.18;
                float a = (ring + halo) * i.fade * _MarkerColor.a;
                return float4(_MarkerColor.rgb * _Brightness, saturate(a));
            }
            ENDHLSL
        }
    }
}

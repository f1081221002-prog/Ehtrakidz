// Lapisan awan (sphere kedua, sedikit lebih besar dari permukaan).
// Alpha dari kanal B tekstur mask Bumi; diterangi dari posisi Matahari.
// Ikut gelap di bayangan Bulan saat gerhana Matahari (OrbitariumEclipse.hlsl).
Shader "Ethrakidz/Orbitarium/PlanetClouds"
{
    Properties
    {
        [NoScaleOffset] _MaskMap ("Mask (B = awan)", 2D) = "black" {}
        _CloudColor ("Warna Awan", Color) = (1,1,1,1)
        _Opacity ("Kepekatan", Range(0, 1.5)) = 0.95
        _Ambient ("Cahaya Sisi Malam", Range(0, 0.2)) = 0.015
        _Wrap ("Kelembutan Terminator", Range(0, 0.5)) = 0.15
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "CloudsForward"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "OrbitariumEclipse.hlsl"

            TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
            float4 _OrbitariumSunPosition;

            CBUFFER_START(UnityPerMaterial)
                half4 _CloudColor;
                half _Opacity, _Ambient, _Wrap;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            // Varyings float (bukan half): lihat catatan di PlanetSurface.shader.
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv).b * _Opacity;
                half3 N = normalize(i.normalWS);
                half3 L = normalize(_OrbitariumSunPosition.xyz - i.positionWS);
                half day = saturate((dot(N, L) + _Wrap) / (1.0h + _Wrap));
                float3 ecl = OrbEclipseLight(i.positionWS, TransformObjectToWorld(float3(0, 0, 0)));
                half3 col = _CloudColor.rgb * (day * ecl + _Ambient);
                return half4(col, saturate(a));
            }
            ENDHLSL
        }
    }
}

// Skybox Bima Sakti dari peta galaktik equirectangular (Solar System Scope, diolah).
// Arah dunia Unity (+Y = kutub utara ekliptika) diputar ke koordinat galaktik dengan matriks asli
// (IAU J2000, ε = 23,4392911°), sehingga pita Bima Sakti miring ±60° terhadap bidang orbit planet seperti aslinya.
// Sampel LOD 0 (tanpa mipmap) agar tidak ada garis jahitan.
Shader "Ethrakidz/Orbitarium/Sky"
{
    Properties
    {
        [NoScaleOffset] _SkyTex ("Peta Galaktik", 2D) = "black" {}
        _Exposure ("Kecerahan", Range(0, 4)) = 1.0
        _Saturation ("Saturasi", Range(0, 2)) = 1.15
        _Tint ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_SkyTex); SAMPLER(sampler_SkyTex);
            CBUFFER_START(UnityPerMaterial)
                float _Exposure, _Saturation;
                float4 _Tint;
            CBUFFER_END

            // Unity (x,y,z) → galaktik (x menuju pusat galaksi, z kutub utara galaksi).
            static const float3x3 UnityToGalactic = float3x3(
                -0.0548756, -0.0964766, -0.9938214,
                 0.4941094,  0.8622859, -0.1109907,
                -0.8676661,  0.4971472, -0.0003516);

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float3 g = mul(UnityToGalactic, normalize(i.dir));
                float l = atan2(g.y, g.x);                   // bujur galaktik
                float b = asin(clamp(g.z, -1.0, 1.0));       // lintang galaktik
                float2 uv = float2(frac(0.5 - l / (2.0 * PI)), 0.5 - b / PI);
                float3 c = SAMPLE_TEXTURE2D_LOD(_SkyTex, sampler_SkyTex, uv, 0).rgb;
                float lum = dot(c, float3(0.299, 0.587, 0.114));
                c = lerp(lum.xxx, c, _Saturation) * _Exposure * _Tint.rgb;
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}

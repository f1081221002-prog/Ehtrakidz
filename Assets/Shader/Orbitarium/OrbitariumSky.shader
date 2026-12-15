// Skybox Bima Sakti dari peta galaktik equirectangular (Solar System Scope, diolah).
// Arah dunia Unity (+Y = kutub utara ekliptika) diputar ke koordinat galaktik dengan matriks asli
// (IAU J2000, ε = 23,4392911°), sehingga pita Bima Sakti miring ±60° terhadap bidang orbit planet seperti aslinya.
// Petanya diimpor sebagai cubemap (OrbitariumTexturePostprocessor): satu pembacaan per piksel, tanpa atan2/asin. Langit menutupi
// seluruh layar, jadi rumus per piksel di sini mahal sekali untuk HP.
Shader "Ethrakidz/Orbitarium/Sky"
{
    Properties
    {
        [NoScaleOffset] _SkyTex ("Peta Galaktik", Cube) = "black" {}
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

            TEXTURECUBE(_SkyTex); SAMPLER(sampler_SkyTex);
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
                float3 g = mul(UnityToGalactic, v.positionOS.xyz);
                o.dir = float3(-g.y, -g.z, g.x);   // sumbu peta lintang-bujur Unity
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float3 c = SAMPLE_TEXTURECUBE_LOD(_SkyTex, sampler_SkyTex, i.dir, 0).rgb;
                float lum = dot(c, float3(0.299, 0.587, 0.114));
                c = lerp(lum.xxx, c, _Saturation) * _Exposure * _Tint.rgb;
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}

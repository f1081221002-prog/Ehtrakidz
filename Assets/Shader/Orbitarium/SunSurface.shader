// Permukaan Matahari: unlit emisif + limb darkening (tepi lebih gelap, seperti foto asli).
// Intensitas > 1 dipakai bloom di tingkat Medium/High (HDR).
Shader "Ethrakidz/Orbitarium/SunSurface"
{
    Properties
    {
        _BaseMap ("Fotosfer (equirectangular)", 2D) = "white" {}
        [HDR] _Tint ("Tint", Color) = (1, 0.92, 0.8, 1)
        _Intensity ("Intensitas", Range(0, 8)) = 2.2
        _LimbDarkening ("Limb Darkening (u)", Range(0, 1)) = 0.6
        _Contrast ("Kontras Granulasi", Range(0, 1)) = 0.55
        [HDR] _ColorDark ("Warna Granula Gelap", Color) = (1.0, 0.6, 0.2, 1)
        [HDR] _ColorBright ("Warna Granula Terang", Color) = (1.0, 0.95, 0.78, 1)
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

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _Tint;
                half _Intensity, _LimbDarkening, _Contrast;
                half4 _ColorDark, _ColorBright;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            // Varyings sengaja float (bukan half): interpolator fp16 menghasilkan bintik blok di sebagian GPU (teruji di Intel Iris Xe D3D11).
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half lum = dot(tex, half3(0.3h, 0.59h, 0.11h));
                // Peta sumber sangat jenuh; pakai luminansnya saja sebagai pola granulasi
                // dan petakan ke gradien warna fotosfer yang sempit (tanpa bercak gelap).
                half t = saturate((lum - 0.25h) / 0.6h);
                t = lerp(0.65h, t, _Contrast);
                half3 c = lerp(_ColorDark.rgb, _ColorBright.rgb, t);
                half mu = saturate(dot(normalize(i.normalWS), normalize(GetWorldSpaceViewDir(i.positionWS))));
                half limb = 1.0h - _LimbDarkening * (1.0h - mu);
                return half4(c * _Tint.rgb * _Intensity * limb, 1);
            }
            ENDHLSL
        }
    }
}

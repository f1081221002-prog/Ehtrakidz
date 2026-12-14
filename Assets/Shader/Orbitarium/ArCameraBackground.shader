// Gambar kamera HP sebagai latar mode AR: selalu memenuhi layar, di belakang semua objek.
Shader "Ethrakidz/Orbitarium/ArCameraBackground"
{
    Properties
    {
        _MainTex ("Gambar kamera", 2D) = "black" {}
        _Crop ("Bagian gambar yang tampil (lebar, tinggi)", Vector) = (1, 1, 0, 0)
        _Turn ("cos, sin putaran, cermin (1/-1)", Vector) = (1, 0, 1, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Background" "IgnoreProjector" = "True" }
        Pass
        {
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Crop;
                float4 _Turn;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                // Titik mesh (-0,5..0,5) langsung menjadi sudut layar.
                o.positionCS = float4(v.positionOS.xy * 2.0, 0.5, 1.0);
                o.positionCS.y *= _ProjectionParams.x;
                float2 p = v.positionOS.xy * _Crop.xy;
                float2 q = float2(p.x * _Turn.x - p.y * _Turn.y, p.x * _Turn.y + p.y * _Turn.x);   // sama dengan ArCameraFeed.ToTexture
                q.y *= _Turn.z;
                o.uv = q + 0.5;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                return half4(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb, 1.0);
            }
            ENDHLSL
        }
    }
}

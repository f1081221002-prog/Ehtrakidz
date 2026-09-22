// UI/Comet Glow
//
// Shader kepala + ekor comet untuk efek transfer energy (puzzle -> Wave).
// Sebuah quad UI di-stretch memanjang searah gerak; UV.x = 0 adalah ujung
// ekor (memudar) dan UV.x = 1 adalah kepala comet (titik paling terang).
//
// Additive blend (Blend One One) dipakai supaya comet benar-benar "menyala"
// di atas background gelap alih-alih terlihat seperti PNG semi-transparan
// yang flat menutupi background.
//
// Taruh file ini di folder Assets mana saja (mis. Assets/Shaders/) supaya
// Shader.Find("UI/Comet Glow") berhasil menemukannya.

Shader "UI/Comet Glow"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1, 0.96, 0.62, 1)

        _Head ("Head Brightness", Range(0.1, 4)) = 2.2
        _Core ("Core Brightness", Range(0, 4)) = 2.0
        _CoreSize ("Core Size", Range(0.01, 1)) = 0.12

        _TailLength ("Tail Length (0-1 of quad)", Range(0.05, 1)) = 0.72
        _TailPower ("Tail Falloff Power", Range(0.1, 8)) = 2.15
        _Softness ("Width Glow Spread (gaussian)", Range(0.02, 1)) = 0.18

        // Quad sengaja dibuat SEDIKIT LEBIH PANJANG dari comet "logis"nya,
        // supaya ada ruang kosong buat cahaya kepala memudar sebelum
        // ketemu tepi mesh. _HeadUv = posisi kepala comet yang sebenarnya
        // di sepanjang UV.x (bukan selalu 1.0 lagi). Sisa ruang dari
        // _HeadUv sampai 1.0 itu "margin" tempat glow menghilang halus,
        // jadi tidak pernah terlihat "kepotong" rata di ujung mesh.
        _HeadUv ("Head Position (UV.x)", Range(0.5, 1)) = 1.0

        // width / total-length quad, dipakai supaya lingkaran core di
        // kepala benar-benar bulat (bukan gepeng) walau quad-nya kurus
        // memanjang.
        _AspectRatio ("Width / Length Aspect", Range(0.001, 2)) = 0.2

        // Arah lokal comet. Di kode C#, quad selalu digambar menghadap
        // +X lokal lalu di-rotate via RectTransform mengikuti arah travel
        // yang sebenarnya, jadi properti ini biasanya dibiarkan (1,0,0,0).
        _Direction ("Local Direction", Vector) = (1, 0, 0, 0)

        // Properti standar UI supaya tetap kompatibel dengan Mask / RectMask2D.
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One One
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            fixed4 _Color;
            float _Head;
            float _Core;
            float _CoreSize;
            float _TailLength;
            float _TailPower;
            float _Softness;
            float _HeadUv;
            float _AspectRatio;
            float4 _Direction;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // along: 0 = ekor paling belakang, hx (_HeadUv) = titik
                // kepala comet yang sebenarnya. Sisa sampai 1.0 adalah
                // margin kosong buat glow memudar (lihat _HeadUv di atas).
                float along = i.texcoord.x;
                float hx = max(_HeadUv, 0.501);

                // across: -1..1, 0 = tepat di garis tengah.
                float across = (i.texcoord.y - 0.5) * 2.0;

                // Posisi relatif terhadap kepala, dinormalisasi ke 0..1
                // (0 = ekor, 1 = kepala) supaya semua kurva tail/width
                // lama tetap jalan seperti biasa di area badan comet.
                float alongNorm = saturate(along / hx);

                // Ekor memudar ke belakang dengan kurva power,
                // panjangnya dikontrol _TailLength.
                float tailFalloff = saturate(
                    (alongNorm - (1.0 - _TailLength)) / max(_TailLength, 0.0001)
                );
                tailFalloff = pow(tailFalloff, _TailPower);

                // Lebar maksimum comet MENYEMPIT beneran menuju ekor
                // (bukan cuma tipis di pinggir), supaya bentuknya jadi
                // meruncing kayak trace komet, bukan pita lurus rata.
                float widthLimit = lerp(0.12, 1.0, pow(alongNorm, 0.55));

                // Falloff lebar berbentuk gaussian (lembut di tengah,
                // menghilang halus ke tepi) alih-alih blok rata + tepi tipis.
                float edge = across / max(widthLimit, 0.001);
                float softness = max(_Softness, 0.02);
                float widthMask = exp(-edge * edge / softness);

                float body = tailFalloff * widthMask * _Head;

                // PENTING: di zona margin (along > hx, menuju tepi mesh
                // yang sebenarnya), badan comet WAJIB memudar habis ke 0
                // tepat di along = 1. Ini yang menghilangkan garis potong
                // tegas yang dulu muncul persis di ujung kepala.
                float marginFade =
                    along <= hx
                        ? 1.0
                        : 1.0 - smoothstep(hx, 1.0, along);

                body *= marginFade;

                // Titik inti terang BULAT (bukan gepeng) tepat di posisi
                // kepala comet yang sebenarnya (_HeadUv), dikoreksi aspect
                // ratio supaya jadi lingkaran sungguhan di layar, lalu
                // memudar mulus ke segala arah (termasuk ke arah margin),
                // jadi tidak pernah kepotong oleh tepi mesh.
                float aspect = max(_AspectRatio, 0.001);
                float2 fromHead = float2(
                    along - hx,
                    across * 0.5 * aspect
                );
                float headDist = length(fromHead);
                float core = pow(
                    saturate(1.0 - headDist / max(_CoreSize, 0.001)), 2.0
                ) * _Core;

                float intensity = body + core;

                fixed4 col = i.color;
                col.rgb *= intensity;
                col.a = saturate(intensity) * col.a;

                return col;
            }
            ENDCG
        }
    }
}

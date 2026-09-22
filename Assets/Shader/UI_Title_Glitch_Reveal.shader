// UI/Title Glitch Reveal
//
// Efek "tulisan pecah lalu tersusun" untuk judul hasil (Selamat! / Kamu
// Gagal), mengikuti referensi video 4.mp4 (Challenge Completed):
//   - gambar dipecah menjadi grid blok tipis-memanjang (horizontal);
//   - baris & blok bergeser ke kiri/kanan (irisan glitch);
//   - sebagian blok "meleleh" memanjang ke samping (smear);
//   - pemisahan warna RGB (chromatic aberration);
//   - sebagian blok diwarnai merah muda / putih menyala dan ada blok
//     piksel berwarna di sekitar tulisan walau di sana gambarnya kosong;
//   - blok-blok tampil bertahap (_Reveal 0..1) sampai gambar utuh.
// Pada _Reveal = 1 dan _Glitch = 0 hasilnya PERSIS sama dengan sprite asli.
//
// Dipakai lewat RawImage yang lebih besar dari sprite-nya (uvRect diperluas)
// supaya blok glitch bisa melewati tepi gambar, seperti di video.
//
// Taruh file ini di folder Assets mana saja supaya
// Shader.Find("UI/Title Glitch Reveal") menemukannya.

Shader "UI/Title Glitch Reveal"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)

        // Area sprite di dalam texture (x, y, lebar, tinggi) dalam UV.
        _Base ("Sprite Rect UV", Vector) = (0, 0, 1, 1)
        // Area yang digambar RawImage (uvRect yang diperluas).
        _Pad ("Overlay UV Rect", Vector) = (-0.5, -0.4, 2, 1.8)
        // Jumlah kolom & baris blok pada overlay.
        _Blocks ("Blocks (cols, rows)", Vector) = (22, 14, 0, 0)

        _Reveal ("Reveal", Range(0, 1)) = 1
        _Glitch ("Glitch Strength", Range(0, 1)) = 0
        _Step ("Random Step", Float) = 0

        _GlitchTint ("Glitch Tint", Color) = (1, 0.42, 0.5, 1)
        _GlitchHot ("Glitch Hot", Color) = (1, 0.92, 0.94, 1)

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
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _Base;
            float4 _Pad;
            float4 _Blocks;
            float _Reveal;
            float _Glitch;
            float _Step;
            fixed4 _GlitchTint;
            fixed4 _GlitchHot;

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color  : COLOR;
                float2 uv     : TEXCOORD0;
            };

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // Sample sprite; di luar area sprite hasilnya transparan.
            fixed4 sampleSprite(float2 uv)
            {
                float2 d = uv - _Base.xy;
                float inside = step(0.0, d.x) * step(0.0, d.y) *
                               step(d.x, _Base.z) * step(d.y, _Base.w);
                return tex2D(_MainTex, uv) * inside;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = (i.uv - _Pad.xy) / _Pad.zw;   // 0..1 di seluruh overlay
                float2 cell = floor(p * _Blocks.xy);
                float st = _Step;
                float g = _Glitch;

                float rowRnd   = hash21(float2(cell.y + 1.0, st * 1.37));
                float rowRnd2  = hash21(float2(cell.y + 7.0, st * 2.11));
                float blkRnd   = hash21(cell + float2(st * 0.73, st * 1.91));
                float blkRnd2  = hash21(cell * 1.31 + float2(st * 2.9, 5.0));
                float fixedRnd = hash21(cell * 2.17 + 3.0);   // urutan muncul, tetap per blok
                float fixedRnd2 = hash21(cell * 3.71 + 9.0);  // urutan muncul blok isian

                // 1. Pergeseran horizontal (dalam pecahan lebar overlay).
                float shift = 0.0;
                shift += (rowRnd2 - 0.5) * 2.0 * step(0.5, rowRnd) * 0.22 * g;
                shift += (blkRnd - 0.5) * 2.0 * step(0.68, blkRnd2) * 0.16 * g;

                // 2. Smear: piksel blok "meleleh" memanjang ke samping.
                float smear = step(0.74, hash21(cell + float2(st * 3.3, 11.0))) * g;
                float2 q = p;
                q.x = lerp(q.x, (cell.x + 0.5) / _Blocks.x, smear * 0.9);

                // 2b. Irisan meleleh panjang: seluruh baris diregangkan
                // dari beberapa kolom sekaligus (garis horizontal panjang).
                float rowSmearOn = step(0.62, hash21(float2(cell.y + 13.0, st * 0.91)));
                float span = 2.0 + floor(hash21(float2(cell.y + 17.0, st * 1.7)) * 5.0);
                float spanCenter = (floor(p.x * _Blocks.x / span) + 0.5) * span / _Blocks.x;
                q.x = lerp(q.x, spanCenter, rowSmearOn * g * 0.85);
                q.x += shift;

                float2 uv2 = _Pad.xy + q * _Pad.zw;

                // 3. Pemisahan warna RGB.
                float sp = g * 0.02 * (blkRnd - 0.3);
                float2 o = float2(sp, 0.0);
                fixed4 cr = sampleSprite(uv2 + o);
                fixed4 cg = sampleSprite(uv2);
                fixed4 cb = sampleSprite(uv2 - o);

                fixed a = max(cg.a, max(cr.a, cb.a));
                fixed3 rgb = fixed3(cr.r, cg.g, cb.b);

                // 4. Blok berwarna merah muda / putih menyala.
                float hot = step(0.5, blkRnd2);
                fixed3 gcol = lerp(_GlitchTint.rgb, _GlitchHot.rgb, hot);
                float glitchCell = step(0.45, hash21(cell + float2(st * 1.1, 21.0))) * g;
                rgb = lerp(rgb, gcol, glitchCell * 0.85);
                rgb *= 1.0 + g * hot * 0.6;

                // 5. Blok piksel berwarna di sekitar tulisan (gambar kosong pun terisi).
                float band = smoothstep(0.18, 0.32, p.y) * (1.0 - smoothstep(0.68, 0.82, p.y));
                float fillCell = step(0.76, hash21(cell * 1.9 + float2(st * 2.3, 31.0)));
                // Blok isian muncul mengikuti kekuatan glitch (tidak menunggu _Reveal),
                // supaya kekacauan langsung padat seperti di video.
                float fillVis = step(fixedRnd2, saturate(g * 1.15));
                float fillA = fillCell * fillVis * band * g * 0.5;

                // 6. Gambar muncul bertahap per blok.
                float vis = step(fixedRnd, _Reveal + (blkRnd - 0.5) * 0.35 * g);
                float aVis = a * vis;

                fixed3 outRgb = aVis >= fillA ? rgb : gcol;
                float outA = max(aVis, fillA);

                fixed4 col = fixed4(outRgb, outA);
                return col * i.color;
            }
            ENDCG
        }
    }
}

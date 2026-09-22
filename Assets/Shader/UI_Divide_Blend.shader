// UI/Divide Blend
//
// Mereproduksi mode blend "Divide" (Bagi) Photoshop untuk UI Image.
//
// Saat sebuah layer PSD memakai blend mode Divide, Photoshop menghitung
// setiap piksel di layar sebagai: hasil = warna_di_bawahnya / warna_layer
// ini (dijepit ke putih kalau lebih dari 1), lalu dicampur balik ke warna
// asli di bawahnya sesuai alpha/opacity layer itu. Meng-export layer itu
// sebagai PNG biasa hanya menyimpan warna piksel layer itu sendiri --
// rumus "dibagi dengan background"-nya HILANG, sehingga saat di-import ke
// UI Image (alpha blend biasa) hasilnya terlihat flat/pekat ("basic"),
// bukan menyatu & menyala seperti di Photoshop.
//
// Shader ini butuh DUA tekstur: _MainTex (layer ini sendiri, sama seperti
// UI Image biasa) dan _BackdropTex (layer yang ada TEPAT DI BELAKANGnya,
// mis. BG). _BackdropRect memetakan UV quad ini ke area _BackdropTex yang
// betul-betul berada di belakangnya secara visual -- dihitung dari posisi
// dunia oleh CloudDivideBlend.cs, BUKAN nilai tetap.
//
// CATATAN: hanya backdrop TUNGGAL yang dipakai, bukan tumpukan penuh semua
// layer Photoshop. Untuk area yang tidak tertumpuk sesama layer Divide
// lain, hasilnya identik dengan Photoshop; di area kecil tempat dua layer
// Divide saling menumpuk, Unity tidak merantai pembagian bertingkat seperti
// Photoshop, jadi hasilnya bisa sedikit berbeda di situ saja.
//
// Taruh file ini di folder Assets mana saja (mis. Assets/Shader/) supaya
// Shader.Find("UI/Divide Blend") berhasil menemukannya.

Shader "UI/Divide Blend"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1, 1, 1, 1)

        _BackdropTex ("Backdrop Texture (layer di belakangnya)", 2D) = "black" {}
        _BackdropRect ("Backdrop UV Rect (xMin,yMin,xMax,yMax)", Vector) = (0, 0, 1, 1)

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
        // Alpha blend BIASA -- rumus divide sudah dihitung penuh di fragment
        // shader di bawah, GPU tinggal mencampurnya ke layar dengan alpha
        // awan (persis seperti "opacity layer" di Photoshop).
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

            sampler2D _BackdropTex;
            float4 _BackdropRect;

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
                fixed4 mainTex = tex2D(_MainTex, i.texcoord);

                // UV pada backdrop TIDAK sama dengan UV awan ini -- harus
                // dipetakan ke area backdrop yang persis ada di belakang
                // quad ini (lihat CloudDivideBlend.cs).
                float2 backdropUv = lerp(_BackdropRect.xy, _BackdropRect.zw, i.texcoord);
                fixed3 backdrop = tex2D(_BackdropTex, backdropUv).rgb;

                // Rumus blend mode Divide Photoshop: hasil = base / blend.
                // Blend putih (1) -> hasil = base (tidak berubah).
                // Blend gelap (mendekati 0) -> hasil meledak terang lalu
                // dijepit ke putih -- efek "menyala" khas Divide.
                fixed3 blendRgb = mainTex.rgb * i.color.rgb;
                const fixed EPS = 1.0 / 255.0;
                fixed3 divided = saturate(backdrop / max(blendRgb, EPS));

                fixed4 col;
                col.rgb = divided;

                // Alpha awan (+ tint) mengatur seberapa kuat hasil divide
                // ini menimpa backdrop asli, sama seperti opacity layer di
                // Photoshop -- GPU (Blend SrcAlpha OneMinusSrcAlpha) yang
                // mencampurnya dengan apa pun yang benar-benar ada di
                // belakangnya di layar.
                col.a = mainTex.a * i.color.a;

                return col;
            }
            ENDCG
        }
    }
}

// UI/Additive Glow
//
// Shader additive sederhana untuk semua sparkle: match-glitter burst,
// star dust trail di belakang comet, dan flash saat comet masuk Collection.
//
// UI Image default (UI/Default) memakai alpha blend biasa. Untuk sparkle
// yang saling bertumpuk, alpha blend cuma "menutupi" satu sama lain dan
// terlihat flat/kotor di atas background gelap. Additive blend membuat
// cahaya yang overlap justru menumpuk jadi lebih terang -> hasilnya baru
// terasa "glow" seperti debu bintang / trace komet di video referensi.
//
// Taruh file ini di folder Assets mana saja (mis. Assets/Shaders/) supaya
// Shader.Find("UI/Additive Glow") berhasil menemukannya.

Shader "UI/Additive Glow"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1, 1, 1, 1)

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
        // SrcAlpha One: alpha texture tetap mengontrol seberapa kuat
        // partikel itu "menyumbang" cahaya, tapi tidak pernah menghitamkan
        // apa yang ada di belakangnya (khas additive glow).
        Blend SrcAlpha One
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
                fixed4 tex = tex2D(_MainTex, i.texcoord);
                fixed4 col = i.color * tex;

                // Premultiply rgb dengan alpha supaya tepi sprite yang
                // transparan tidak meninggalkan halo gelap saat additive.
                col.rgb *= col.a;

                return col;
            }
            ENDCG
        }
    }
}

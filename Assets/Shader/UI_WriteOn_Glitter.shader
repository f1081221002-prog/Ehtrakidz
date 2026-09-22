Shader "UI/Write On Glitter"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}

        _Color ("Tint", Color) = (1,1,1,1)

        _Reveal ("Reveal", Range(0,1)) = 1

        _ShinePosition ("Shine Position", Range(-0.2,1.2)) = -0.2
        _ShineWidth ("Shine Width", Range(0.01,0.5)) = 0.10

        _ShineStrength ("Shine Strength", Range(0,3)) = 1.5

        _SoftWidth ("Soft Width", Range(0.01,0.8)) = 0.25

        _ShineColor ("Shine Color", Color) = (1,1,1,1)

        _SparkleStrength ("Sparkle Strength", Range(0,3)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]

        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;

            fixed4 _Color;

            float _Reveal;

            float _ShinePosition;
            float _ShineWidth;
            float _ShineStrength;
            float _SoftWidth;

            fixed4 _ShineColor;

            float _SparkleStrength;


            v2f vert(appdata_t v)
            {
                v2f o;

                o.vertex =
                    UnityObjectToClipPos(v.vertex);

                o.uv =
                    TRANSFORM_TEX(
                        v.texcoord,
                        _MainTex
                    );

                o.color =
                    v.color *
                    _Color;

                return o;
            }


            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex =
                    tex2D(
                        _MainTex,
                        i.uv
                    );


                // =================================================
                // REVEAL KIRI -> KANAN
                // =================================================

                float revealMask =
                    step(
                        i.uv.x,
                        _Reveal
                    );


                tex.a *=
                    revealMask;


                // =================================================
                // SHINE POSITION
                // =================================================

                float distanceFromShine =
                    abs(
                        i.uv.x -
                        _ShinePosition
                    );


                // =================================================
                // SOFT GLOW
                // =================================================

                float soft =
                    1.0 -
                    smoothstep(
                        0.0,
                        _SoftWidth,
                        distanceFromShine
                    );


                // =================================================
                // SHARP GLITTER CORE
                // =================================================

                float core =
                    1.0 -
                    smoothstep(
                        0.0,
                        _ShineWidth,
                        distanceFromShine
                    );


                // =================================================
                // COMBINE
                // =================================================

                float shine =
                    (
                        soft * 0.35 +
                        core
                    ) *
                    _ShineStrength;


                // =================================================
                // SPARKLE
                //
                // Dibuat lebih terang pada inti shine.
                // =================================================

                float sparkle =
                    pow(
                        saturate(core),
                        2.0
                    ) *
                    _SparkleStrength;


                float totalGlow =
                    shine +
                    sparkle;


                // =================================================
                // IMPORTANT
                //
                // Glow hanya boleh muncul pada pixel sprite
                // yang memang ada.
                //
                // Jadi tidak ada bentuk copy.
                // =================================================

                fixed3 shineColor =
                    _ShineColor.rgb;


                tex.rgb =
                    tex.rgb +
                    shineColor *
                    totalGlow *
                    tex.a;


                // Batasi supaya tidak overbright berlebihan
                tex.rgb =
                    saturate(tex.rgb);


                tex *=
                    i.color;


                return tex;
            }

            ENDCG
        }
    }
}
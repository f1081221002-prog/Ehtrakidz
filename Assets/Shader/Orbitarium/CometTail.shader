// Ekor komet (ion atau debu) sebagai pita billboard. Mesh hanya berisi uv (t sepanjang ekor, sisi ±1);
// posisi dihitung di vertex shader: P(t) = inti + L·(arah·t + lengkung·k·t²). Lebar minimum dalam piksel
// agar ekor tetap tampak dari jauh. Additive HDR (ikut bloom di Medium/High).
// Data per komet lewat MaterialPropertyBlock (CometTail.cs). _ColorHead.a: 0 = ekor ion, 1 = ekor debu.
// Low (ORBITARIUM_TIER_LOW): tanpa guratan prosedural.
Shader "Ethrakidz/Orbitarium/CometTail"
{
    Properties
    {
        _Streaks ("Kekuatan Guratan (ekor ion)", Range(0, 1)) = 0.65
        _StreakSpeed ("Kecepatan Guratan", Range(0, 2)) = 0.35
        [HideInInspector] _TailAxis ("Arah (xyz) + panjang (w)", Vector) = (1, 0, 0, 1)
        [HideInInspector] _TailBend ("Arah lengkung (xyz) + kekuatan (w)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _TailShape ("Lebar pangkal, lebar ujung, lebar min px, intensitas", Vector) = (0.1, 0.5, 3, 1)
        [HideInInspector] _ColorHead ("Warna pangkal (a = jenis)", Color) = (1, 1, 1, 0)
        [HideInInspector] _ColorTip ("Warna ujung", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "CometTail"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ ORBITARIUM_TIER_LOW ORBITARIUM_TIER_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Streaks, _StreakSpeed;
                float4 _TailAxis, _TailBend, _TailShape, _ColorHead, _ColorTip;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;      // t, sisi
                float dim : TEXCOORD1;      // peredupan bila pita dilebarkan ke lebar minimum
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                float t = v.uv.x;
                float side = v.uv.y;
                float3 c = TransformObjectToWorld(float3(0, 0, 0));
                float3 axis = _TailAxis.xyz;
                float len = _TailAxis.w;
                float3 bend = _TailBend.xyz * _TailBend.w;
                float3 p = c + len * (axis * t + bend * t * t);
                float3 tangent = normalize(axis + bend * (2.0 * t) + 1e-5);
                float3 toCam = normalize(_WorldSpaceCameraPos - p);
                float3 sideDir = cross(tangent, toCam);
                float sl = length(sideDir);
                sideDir = sl > 1e-4 ? sideDir / sl : normalize(cross(tangent, float3(0, 1, 0.001)));

                float w = lerp(_TailShape.x, _TailShape.y, sqrt(t));          // melebar ke ujung
                float dist = length(_WorldSpaceCameraPos - p);
                float pixel = dist * 2.0 / (UNITY_MATRIX_P[1][1] * 1080.0);   // ukuran 1 piksel (layar 1080p) di jarak ini
                float wEff = max(w, _TailShape.z * pixel);
                o.dim = sqrt(saturate(w / max(wEff, 1e-6)));                   // energi dibagi ke lebar yang lebih besar
                o.dim = max(o.dim, 0.45);

                p += sideDir * side * wEff * 0.5;
                o.positionCS = TransformWorldToHClip(p);
                o.uv = float2(t, side);
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float t = i.uv.x;
                float s = i.uv.y;
                bool dust = _ColorHead.a > 0.5;

                float across = dust ? exp(-s * s * 3.2) : exp(-s * s * 5.0);
                float along = smoothstep(0.0, 0.035, t) * pow(saturate(1.0 - t), dust ? 1.35 : 1.15);
                float pattern = 1.0;
                #if !defined(ORBITARIUM_TIER_LOW)
                    float time = _Time.y * _StreakSpeed;
                    if (!dust)
                    {
                        // Guratan plasma ekor ion (filamen sepanjang arah ekor, bergeser pelan).
                        float a = sin(s * 11.0 + sin(t * 7.0 - time * 2.0) * 1.4);
                        float b = sin(s * 23.0 - t * 4.0 + time * 1.3);
                        float st = saturate(0.55 + 0.35 * a + 0.25 * b);
                        pattern = lerp(1.0, 0.35 + 1.1 * st, _Streaks * smoothstep(0.05, 0.3, t));
                    }
                    #if defined(ORBITARIUM_TIER_HIGH)
                    else
                    {
                        // Striae samar pada ekor debu.
                        pattern = 0.88 + 0.12 * sin(t * 38.0 + s * 2.5);
                    }
                    #endif
                #endif

                float3 col = lerp(_ColorHead.rgb, _ColorTip.rgb, saturate(t * 1.2));
                float v = across * along * pattern * _TailShape.w * i.dim;
                return float4(col * v, 1);
            }
            ENDHLSL
        }
    }
}

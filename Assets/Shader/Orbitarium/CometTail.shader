// Ekor komet (ion atau debu) sebagai pita billboard. Mesh hanya berisi uv (t sepanjang ekor, sisi ±1);
// posisi dihitung di vertex shader: P(t) = inti + L·(arah·t + lengkung·k·t²). Lebar minimum dalam piksel
// agar ekor tetap tampak dari jauh. Additive HDR (ikut bloom di Medium/High).
// Data per komet lewat MaterialPropertyBlock (CometTail.cs). _ColorHead.a: 0 = ekor ion, 1 = ekor debu.
// Ekor ion: filamen & gumpalan plasma mengalir keluar. Ekor debu: kipas lebar, striae, butiran debu (Tinggi).
// Kecerahan dikompres agar warna tidak jadi putih polos. Low (ORBITARIUM_TIER_LOW): tanpa pola prosedural.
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
            #include "OrbitariumNoise.hlsl"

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
                float2 sq : TEXCOORD2;      // (sisi·lebar, lebar): s = sq.x/sq.y — interpolasi trapesium tanpa belang diagonal
            };

            // Titik sumbu ekor P(t) (dunia).
            float3 TailPoint(float3 c, float t)
            {
                return c + _TailAxis.w * (_TailAxis.xyz * t + _TailBend.xyz * _TailBend.w * t * t);
            }

            // Posisi layar (y = 1 setinggi layar, x dikoreksi rasio); ok = false bila di belakang kamera.
            float2 ScreenOf(float3 w, inout bool ok)
            {
                float4 h = TransformWorldToHClip(w);
                ok = ok && h.w > 1e-4;
                return h.xy / max(h.w, 1e-4) * float2(_ScreenParams.x / _ScreenParams.y, 1.0);
            }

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
                // Arah sisi dikunci searah acuan dari inti → pita tidak terpuntir (sisi tidak berbalik antar-titik).
                float3 refSide = cross(normalize(axis + bend + 1e-5), normalize(_WorldSpaceCameraPos - c));
                sideDir *= dot(sideDir, refSide) < 0.0 ? -1.0 : 1.0;

                // Melebar ke ujung; pangkal meruncing dari koma (tidak langsung lebar → tidak tampak terpotong).
                float w = lerp(_TailShape.x, _TailShape.y, sqrt(t)) * sqrt(saturate(t / 0.12));
                float dist = length(_WorldSpaceCameraPos - p);
                float pixel = dist * 2.0 / (UNITY_MATRIX_P[1][1] * 1080.0);   // ukuran 1 piksel (layar 1080p) di jarak ini
                float wEff = max(w, _TailShape.z * pixel);
                o.dim = sqrt(saturate(w / max(wEff, 1e-6)));                   // energi dibagi ke lebar yang lebih besar
                o.dim = max(o.dim, 0.45);
                // Pita billboard rusak bila kamera melihat SEJAJAR ekor (sl → 0: sisi pita berbalik-balik → kipas
                // garis) atau berada DI DALAM ekor (lebar ≳ jarak kamera). Bagian itu dipudarkan, bukan digambar patah.
                o.dim *= smoothstep(0.08, 0.4, sl) * smoothstep(0.6, 2.5, dist / max(wEff, 1e-6));
                // Bagian pita di samping/belakang kamera terproyeksi menyebar (kipas garis) → dipudarkan.
                float depth = dot(p - _WorldSpaceCameraPos, -UNITY_MATRIX_V[2].xyz);
                o.dim *= smoothstep(0.15, 0.5, depth / max(dist, 1e-6));
                // Lipatan: bila proyeksi sumbu ekor di layar melengkung lebih tajam daripada setengah lebar pita
                // (lengkung ekor debu menghadap kamera), sisi dalam pita diam sementara sisi luar menyapu →
                // segitiga bertumpuk seperti kipas garis. Bagian itu dipudarkan.
                {
                    bool ok = true;
                    const float dt = 0.02;
                    float2 s0 = ScreenOf(TailPoint(c, t - dt), ok);
                    float2 s1 = ScreenOf(p, ok);
                    float2 s2 = ScreenOf(TailPoint(c, t + dt), ok);
                    float2 sw = ScreenOf(p + sideDir * wEff * 0.5, ok);
                    float2 vel = (s2 - s0) / (2.0 * dt);
                    float2 acc = (s2 - 2.0 * s1 + s0) / (dt * dt);
                    float sp = length(vel);
                    float radius = sp * sp * sp / max(abs(vel.x * acc.y - vel.y * acc.x), 1e-6);
                    float halfW = length(sw - s1);
                    o.dim *= ok ? smoothstep(1.0, 2.4, radius / max(halfW, 1e-6)) : 0.0;
                }
                p += sideDir * side * wEff * 0.5;
                o.positionCS = TransformWorldToHClip(p);
                o.uv = float2(t, side);
                o.sq = float2(side * wEff, wEff);
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float t = i.uv.x;
                float s = clamp(i.sq.x / max(i.sq.y, 1e-6), -1.0, 1.0);
                bool dust = _ColorHead.a > 0.5;
                float time = _Time.y * _StreakSpeed;
                float along = smoothstep(0.0, 0.08, t) * pow(saturate(1.0 - t), dust ? 1.6 : 1.2);
                // Jendela tepi: kecerahan tepat 0 di pinggir pita (s = ±1) → tidak ada garis tepi lurus.
                float edge = 1.0 - s * s;
                edge *= edge;
                float v;

                if (!dust)
                {
                    // EKOR ION: plasma kebiruan, lurus, sempit; filamen tipis yang mengalir MENJAUHI inti
                    // (didorong angin surya), dengan gumpalan plasma yang bergerak keluar.
                    float across = exp(-s * s * 7.0);
                    float pattern = 1.0;
                    #if !defined(ORBITARIUM_TIER_LOW)
                        float fil = OrbNoise3(float3(s * 5.5, t * 2.2 - time * 1.6, 3.1));
                        fil = fil * 0.6 + 0.4 * OrbNoise3(float3(s * 13.0, t * 5.0 - time * 2.4, 8.7));
                        float strands = smoothstep(0.35, 0.85, fil);
                        float knots = smoothstep(0.62, 0.9, OrbNoise3(float3(s * 2.0, t * 9.0 - time * 4.0, 1.7)));
                        pattern = lerp(1.0, 0.25 + 1.5 * strands + 0.9 * knots, _Streaks * smoothstep(0.02, 0.2, t));
                        across = lerp(across, exp(-s * s * 3.0), 0.35 * strands);   // filamen melebar sedikit
                    #endif
                    v = across * edge * along * pattern;
                }
                else
                {
                    // EKOR DEBU: debu dipantulkan cahaya Matahari, kipas lebar putih-keemasan, tepi lembut,
                    // guratan (striae) miring dan butiran debu yang hanyut keluar.
                    float spread = lerp(4.5, 1.8, saturate(t * 1.4));          // makin lebar ke ujung
                    float across = exp(-s * s * spread);
                    float pattern = 1.0;
                    #if !defined(ORBITARIUM_TIER_LOW)
                        // Anti-aliasing: pola dipudarkan bila selnya lebih kecil dari ±2 piksel di layar (ekor yang
                        // tampak memendek/menghadap kamera) — tanpa ini butiran & guratan jadi moiré "kipas garis".
                        float2 dS = fwidth(float2(s, t));
                        float st = OrbNoise3(float3(t * 14.0 + s * 2.5, s * 0.8, 5.0 + time * 0.15));
                        float stAA = saturate(1.0 - 4.0 * max(dS.y * 14.0, dS.x * 2.5));
                        pattern = 0.88 + 0.18 * smoothstep(0.2, 0.9, st) * stAA;   // striae halus (bukan sisir/garis tegas)
                        #if defined(ORBITARIUM_TIER_HIGH)
                            // Butiran debu: titik kecil yang bergerak keluar sepanjang ekor.
                            float2 g = float2(s * 18.0, t * 140.0 - time * 6.0);
                            float2 cell = floor(g);
                            float h = OrbHash13(float3(cell, 11.0));
                            float grain = step(0.93, h) * smoothstep(0.38, 0.0, length(frac(g) - 0.5));
                            float grAA = saturate(1.0 - 3.0 * max(dS.x * 18.0, dS.y * 140.0));
                            pattern += grain * 1.6 * (1.0 - t) * grAA;
                        #endif
                    #endif
                    v = across * edge * along * pattern * 0.55;   // debu lebar & tipis: jangan menutupi ekor ion
                }

                float3 col = lerp(_ColorHead.rgb, _ColorTip.rgb, saturate(t * 1.2));
                if (dust) col *= float3(1.0, 0.88, 0.66);   // keemasan (cahaya Matahari dipantulkan debu)
                col *= v * _TailShape.w * i.dim;
                // Kompres terang: warna biru/emas tetap terlihat (tidak jadi putih polos), HDR tersisa untuk bloom.
                float m = max(col.r, max(col.g, col.b));
                col *= (dust ? 0.9 : 1.3) / (1.0 + m);   // batas terang: debu ±0,9, ion ±1,3 → tetap berwarna, bloom tipis
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}

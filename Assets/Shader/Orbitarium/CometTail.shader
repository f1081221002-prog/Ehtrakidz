// Ekor komet (ion atau debu) sebagai VOLUME 3D, bukan pita datar: mesh hanya kotak pembungkus, dan tiap piksel menjumlahkan
// kepadatan gas/debu di sepanjang garis pandang. Karena itu ekor utuh dari semua arah: tidak terlipat, terpotong, atau tampak pipih,
// termasuk saat dilihat sejajar ekor atau kamera berada di dalamnya.
// Bentuk: garis tengah P(a) = inti + L·(arah·a + lengkung·k·a²), tebalnya berkurang seperti lonceng (Gauss) dan melebar ke ujung.
// Pola (filamen, guratan) dihitung sekali per piksel di titik pusat kepadatan, jadi biaya tetap ringan. Additive HDR.
// Data per komet lewat MaterialPropertyBlock (CometTail.cs). _ColorHead.a: 0 = ekor ion, 1 = ekor debu.
// Hemat GPU: garis pandang dipersempit dulu ke selubung kabutnya, sehingga sedikit langkah sudah halus dan piksel kosong langsung selesai.
// Low (ORBITARIUM_TIER_LOW): langkah lebih sedikit, tanpa pola.
Shader "Ethrakidz/Orbitarium/CometTail"
{
    Properties
    {
        [NoScaleOffset] _NoiseTex ("Noise 3D", 3D) = "" {}
        _Streaks ("Kekuatan Guratan (ekor ion)", Range(0, 1)) = 0.65
        _StreakSpeed ("Kecepatan Guratan", Range(0, 2)) = 0.35
        _DustFlatness ("Tebal Ekor Debu terhadap Lebarnya", Range(0.2, 1)) = 0.55
        _DustBrightness ("Terang Ekor Debu", Range(0, 2)) = 1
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
            Cull Front   // sisi dalam kotak: tetap tergambar saat kamera berada di dalam ekor

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ ORBITARIUM_TIER_LOW ORBITARIUM_TIER_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #define ORB_NOISE_TEXTURE
            #include "OrbitariumNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Streaks, _StreakSpeed, _DustFlatness, _DustBrightness;
                float4 _TailAxis, _TailBend, _TailShape, _ColorHead, _ColorTip;
            CBUFFER_END

            #if defined(ORBITARIUM_TIER_LOW)
                #define STEPS 4
            #else
                #define STEPS 8
            #endif
            #define HEAD 0.16          // pangkal membulat seperti kubah di depan inti, bukan terpotong rata
            #define REACH 2.2          // batas lonceng: di luar 2,2 × lebar kepadatannya nol

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 ray : TEXCOORD0;                    // kamera → titik ini, dalam sumbu ekor (satuan: panjang ekor)
                nointerpolation float3 eye : TEXCOORD2;    // kamera dalam sumbu ekor
                nointerpolation float4 size : TEXCOORD1;   // setengah lebar pangkal & ujung, tebal : lebar, peredupan (satuan: panjang ekor)
            };

            // Sumbu ekor: A = sepanjang ekor, L = arah lengkung, B = tegak lurus keduanya.
            void Frame(out float3 A, out float3 L, out float3 B)
            {
                A = _TailAxis.xyz;
                L = _TailBend.xyz;
                if (dot(L, L) < 1e-4) L = cross(A, abs(A.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0));
                L = normalize(L - A * dot(L, A));
                B = cross(A, L);
            }

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 A, L, B;
                Frame(A, L, B);
                float3 c = TransformObjectToWorld(float3(0, 0, 0));
                float len = max(_TailAxis.w, 1e-5);
                float pixel = length(_WorldSpaceCameraPos - c) * 2.0 / (UNITY_MATRIX_P[1][1] * 1080.0);   // 1 piksel (layar 1080p) di inti
                float tip = max(_TailShape.y, _TailShape.z * pixel);
                float w1 = 0.5 * tip / len;
                float w0 = max(0.5 * max(_TailShape.x, _TailShape.z * pixel * 0.5) / len, w1 * 0.3);
                float thin = _ColorHead.a > 0.5 ? _DustFlatness : 1.0;
                o.size = float4(w0, w1, thin, max(0.45, sqrt(saturate(_TailShape.y / tip))));

                float k = _TailBend.w, r;
                float3 q = v.positionOS.xyz;   // 0..1
                // Selubung mengikuti bentuk kabut: sempit di pangkal, melebar ke ujung, ikut melengkung.
                float along = lerp(-0.03, 1.0, q.x), a = saturate(along);
                r = REACH * 1.06 * lerp(w0, w1, sqrt(a));
                float3 local = float3(along, lerp(k * a * a - r, k * a + r, q.y), lerp(-r * thin, r * thin, q.z));
                float3 positionWS = c + len * (A * local.x + L * local.y + B * local.z);
                float3 eye = (_WorldSpaceCameraPos - c) / len;
                o.eye = float3(dot(eye, A), dot(eye, L), dot(eye, B));
                o.ray = local - o.eye;
                o.positionCS = TransformWorldToHClip(positionWS);
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float3 ro = i.eye, rd = normalize(i.ray);
                float w0 = i.size.x, w1 = i.size.y, thin = i.size.z, k = _TailBend.w;
                bool dust = _ColorHead.a > 0.5;

                // Bagian garis pandang yang berada di dalam kotak pembungkus.
                float r = REACH * w1;
                float3 safe = abs(rd) < 1e-6 ? 1e-6 : rd;
                float3 e0 = (float3(-0.03, -r, -r * thin) - ro) / safe;
                float3 e1 = (float3(1.0, k + r, r * thin) - ro) / safe;
                float3 lo = min(e0, e1), hi = max(e0, e1);
                float from = max(0.0, max(lo.x, max(lo.y, lo.z)));
                float to = min(hi.x, min(hi.y, hi.z));
                if (to <= from) return 0;

                // Persempit ke selubung kabut: di pangkal ekor jauh lebih tipis daripada kotaknya, dan ekor debu melengkung.
                [unroll] for (int cut = 0; cut < 2; cut++)
                {
                    float a0 = saturate(ro.x + rd.x * from), a1 = saturate(ro.x + rd.x * to);
                    float lower = min(a0, a1), upper = max(a0, a1);
                    float reach = REACH * lerp(w0, w1, sqrt(upper));
                    float2 n0 = (float2(k * lower * lower - reach, -reach * thin) - ro.yz) / safe.yz;
                    float2 n1 = (float2(k * upper * upper + reach, reach * thin) - ro.yz) / safe.yz;
                    float2 near2 = min(n0, n1), far2 = max(n0, n1);
                    from = max(from, max(near2.x, near2.y));
                    to = max(from, min(to, min(far2.x, far2.y)));
                }
                if (to <= from) return 0;

                float ds = (to - from) / STEPS, sum = 0.0;
                float3 mean = 0.0;             // (a, samping, tebal) rata-rata tertimbang kepadatan
                [loop] for (int n = 0; n < STEPS; n++)
                {
                    float3 p = ro + rd * (from + (n + 0.5) * ds);
                    float a = saturate(p.x);
                    float w = lerp(w0, w1, sqrt(a));
                    float2 d = float2(p.y - k * a * a, p.z / thin) / w;
                    float q = dot(d, d);
                    float fade = 1.0 - a;
                    float density = max(0.0, exp(-q) - 0.0079) * smoothstep(-0.03, 0.05, p.x - HEAD * q * (w * w) / (w1 * w1)) * fade * (dust ? sqrt(fade) : 1.0) / (w * thin);
                    sum += density;
                    mean += density * float3(a, d);
                }
                if (sum <= 0.0) return 0;
                mean /= sum;
                float v = sum * ds * 0.5642;   // 1/√π: dilihat dari samping, tengah ekor = 1
                float t = mean.x;
                float2 s = mean.yz;

                #if !defined(ORBITARIUM_TIER_LOW)
                    float time = _Time.y * _StreakSpeed;
                    if (!dust)
                    {
                        // Filamen plasma yang mengalir MENJAUHI inti (didorong angin surya), dengan gumpalan yang bergerak keluar.
                        float fil = 0.6 * OrbNoise3(float3(s * 4.0, t * 2.2 - time * 1.6)) + 0.4 * OrbNoise3(float3(s * 9.0 + 8.7, t * 5.0 - time * 2.4));
                        float strands = smoothstep(0.3, 0.85, fil);
                        float knots = smoothstep(0.6, 0.95, OrbNoise3(float3(s * 1.5 + 3.1, t * 9.0 - time * 4.0)));
                        v *= lerp(1.0, 0.45 + 1.2 * strands + 0.6 * knots, _Streaks * smoothstep(0.02, 0.2, t));
                    }
                    else
                    {
                        // Debu: awan halus yang hanyut pelan; sengaja lembut supaya tidak tampak pecah.
                        v *= 0.8 + 0.4 * OrbNoise3(float3(s * 1.4 + 5.0, t * 4.0 - time * 0.4));
                    }
                #endif

                float3 col = lerp(_ColorHead.rgb, _ColorTip.rgb, saturate(t * 1.2));
                if (dust) col *= float3(1.0, 0.88, 0.66) * _DustBrightness;   // keemasan (cahaya Matahari dipantulkan debu)
                col *= v * _TailShape.w * i.size.w;
                // Kompres terang: warna biru/emas tetap terlihat (tidak jadi putih polos), HDR tersisa untuk bloom.
                float m = max(col.r, max(col.g, col.b));
                col *= (dust ? 0.9 : 1.3) / (1.0 + m);
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}

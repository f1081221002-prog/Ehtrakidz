// Garis orbit sebagai pita bercahaya dengan ketebalan konstan di layar.
// Mesh (OrbitPath): uv.x = pecahan putaran dari letak benda (-0,5..0,5), uv.y = sisi (-1/+1).
// Titik elips dihitung di sini RELATIF terhadap benda: selisih cos/sin ditulis sebagai hasil kali, jadi tetap teliti untuk
// jarak sangat kecil di orbit yang sangat besar. Arah pita dihitung dari garis singgung di ruang klip (benar juga untuk
// titik di belakang kamera, jadi pita tidak terbalik).
// Efek: inti terang + pendar, ekor terang di belakang planet (arah gerak), memudar di sekitar planet.
// ZTest LEqual + ZWrite Off: planet/Matahari selalu menutupi garis, garis tidak pernah menutupi planet.
Shader "Ethrakidz/Orbitarium/OrbitLine"
{
    Properties
    {
        [PerRendererData] _OrbitColor ("Warna Orbit", Color) = (0.4, 0.75, 1, 1)
        [PerRendererData] _PlanetPos ("Posisi Planet", Vector) = (0,0,0,0)
        [PerRendererData] _PlanetRadius ("Radius Planet", Float) = 0.5
        [PerRendererData] _OrbitStyle ("Tebal px, Pendar px, Alpha dasar, Alpha pendar", Vector) = (2.4, 9, 0.55, 0.35)
        [PerRendererData] _OrbitStyleB ("Panjang ekor, Pudar dekat planet (×R), Sembunyi 0-1", Vector) = (0.3, 3, 0, 0)
        [PerRendererData] _OrbitA ("Sumbu panjang", Vector) = (1,0,0,0)
        [PerRendererData] _OrbitB ("Sumbu pendek", Vector) = (0,0,1,0)
        [PerRendererData] _OrbitAnomaly ("sin E, cos E, eksentrisitas, peta jarak", Vector) = (0,1,0,0)
        [PerRendererData] _OrbitRadial ("Unit/SA, batas linear, pangkat", Vector) = (315,1.524,0.75,0)
        _TrailBoost ("Terang Ekor (HDR)", Range(0, 3)) = 1.2
        _Brightness ("Kecerahan", Range(0.2, 3)) = 1.15
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "OrbitRibbon"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _OrbitColor;
                float4 _PlanetPos;
                float _PlanetRadius;
                float4 _OrbitStyle;
                float4 _OrbitStyleB;
                float4 _OrbitA, _OrbitB, _OrbitAnomaly, _OrbitRadial;
                float _TrailBoost;
                float _Brightness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };
            // Varyings float (bukan half): lihat PlanetSurface.shader.
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0; // x = pecahan putaran dari benda, y = sisi
                float3 positionWS : TEXCOORD1;
                float  halfPx     : TEXCOORD2;
            };

            // Rumus jarak tampil, sama dengan SimulationSettings.DisplayDistanceSmooth.
            float DisplayDistance(float a)
            {
                float k = _OrbitRadial.x, limit = _OrbitRadial.y, p = _OrbitRadial.z;
                float a0 = limit * 0.75, a1 = limit * 1.5;
                if (a <= a0) return k * a;
                if (a >= a1) return k * limit * pow(a / limit, p);
                float h = a1 - a0, t = (a - a0) / h, t2 = t * t, t3 = t2 * t;
                float y1 = k * limit * pow(1.5, p), m1 = k * p * pow(1.5, p - 1.0);
                return (2 * t3 - 3 * t2 + 1) * k * a0 + (t3 - 2 * t2 + t) * h * k + (-2 * t3 + 3 * t2) * y1 + (t3 - t2) * h * m1;
            }

            // Titik orbit relatif terhadap benda, d = selisih anomali eksentrik.
            float3 Offset(float d)
            {
                float s0 = _OrbitAnomaly.x, c0 = _OrbitAnomaly.y, e = _OrbitAnomaly.z;
                float sh, ch;
                sincos(d * 0.5, sh, ch);
                float sm = s0 * ch + c0 * sh, cm = c0 * ch - s0 * sh;
                float3 dv = 2.0 * sh * (cm * _OrbitB.xyz - sm * _OrbitA.xyz);
                if (_OrbitAnomaly.w < 0.5) return dv;

                // Komet: elips asli (SA), lalu jarak tiap titik dipetakan. g = jarak tampil / jarak asli.
                float a = length(_OrbitA.xyz);
                float3 v0 = (c0 - e) * _OrbitA.xyz + s0 * _OrbitB.xyz;
                float r0 = a * (1.0 - e * c0), dr = 2.0 * a * e * sm * sh, r = r0 + dr;
                float g0 = DisplayDistance(r0) / r0, dg;
                float x = dr / r0;
                if (abs(x) < 0.03 && min(r0, r) > _OrbitRadial.y * 1.5)
                {
                    float y = (_OrbitRadial.z - 1.0) * x * (1.0 - x * (0.5 - x * (1.0 / 3.0 - x * 0.25)));
                    dg = g0 * y * (1.0 + y * (0.5 + y / 6.0));
                }
                else dg = DisplayDistance(r) / r - g0;
                return (g0 + dg) * dv + dg * v0;
            }

            Varyings vert (Attributes v)
            {
                Varyings o;
                float d = v.uv.x * TWO_PI;
                float3 p0 = _PlanetPos.xyz + mul((float3x3)GetObjectToWorldMatrix(), Offset(d));
                float3 tangent = mul((float3x3)GetObjectToWorldMatrix(), Offset(d + 0.002) - Offset(d - 0.002));
                float4 c0 = TransformWorldToHClip(p0);
                float4 ct = mul(GetWorldToHClipMatrix(), float4(normalize(tangent), 0.0));
                float2 halfScreen = _ScreenParams.xy * 0.5;
                float2 dir = (ct.xy * c0.w - c0.xy * ct.w) * halfScreen;
                float len = length(dir);
                dir = len > 1e-9 ? dir / len : float2(1, 0);
                float2 perp = float2(-dir.y, dir.x);
                float scale = _ScreenParams.y / 1080.0;
                float halfPx = (_OrbitStyle.x * 0.5 + _OrbitStyle.y) * scale;
                c0.xy += perp * v.uv.y * halfPx / halfScreen * c0.w;
                o.positionCS = c0;
                o.positionWS = p0;
                o.uv = v.uv;
                o.halfPx = halfPx;
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float scale = _ScreenParams.y / 1080.0;
                float dpx = abs(i.uv.y) * i.halfPx;                  // jarak piksel dari sumbu garis
                float corePx = _OrbitStyle.x * 0.5 * scale;
                float core = 1.0 - smoothstep(corePx - 0.6, corePx + 0.6, dpx);
                float glow = 1.0 - saturate(dpx / i.halfPx);
                glow = glow * glow;

                // Ekor: bagian orbit tepat di belakang planet lebih terang (menunjukkan arah gerak).
                float behind = i.uv.x < 0.0 ? -i.uv.x : 1.0 - i.uv.x;
                float trail = exp(-behind / max(_OrbitStyleB.x, 1e-3) * 3.0);

                float a = core * lerp(_OrbitStyle.z, 1.0, trail) + glow * _OrbitStyle.w * (0.4 + 0.6 * trail);

                // Memudar di sekitar planet agar garis tidak terlihat menusuk planet.
                float d = distance(i.positionWS, _PlanetPos.xyz);
                float r = max(_PlanetRadius, 1e-3);
                a *= smoothstep(r * 1.15, r * max(_OrbitStyleB.y, 1.2), d);

                float3 col = _OrbitColor.rgb * _Brightness * (1.0 + trail * _TrailBoost * core);
                return float4(col, saturate(a) * (1.0 - _OrbitStyleB.z));
            }
            ENDHLSL
        }
    }
}

// Garis orbit sebagai pita bercahaya dengan ketebalan konstan di layar.
// Mesh (OrbitPath): posisi titik orbit, TEXCOORD1 = titik berikutnya, uv.x = posisi sepanjang orbit (0..1, = E/2π),
// uv.y = sisi (-1/+1). Vertex shader mengekstrusi tegak lurus arah garis di ruang layar.
// Efek: inti terang + pendar, ekor terang di belakang planet (arah gerak), memudar di sekitar planet.
// ZTest LEqual + ZWrite Off: planet/Matahari selalu menutupi garis, garis tidak pernah menutupi planet.
Shader "Ethrakidz/Orbitarium/OrbitLine"
{
    Properties
    {
        [PerRendererData] _OrbitColor ("Warna Orbit", Color) = (0.4, 0.75, 1, 1)
        [PerRendererData] _PlanetPos ("Posisi Planet", Vector) = (0,0,0,0)
        [PerRendererData] _PlanetRadius ("Radius Planet", Float) = 0.5
        [PerRendererData] _PlanetU ("Posisi Planet di Orbit (0..1)", Float) = 0
        [PerRendererData] _OrbitStyle ("Tebal px, Pendar px, Alpha dasar, Alpha pendar", Vector) = (2.4, 9, 0.55, 0.35)
        [PerRendererData] _OrbitStyleB ("Panjang ekor, Pudar dekat planet (×R), Sembunyi 0-1", Vector) = (0.3, 3, 0, 0)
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
                float _PlanetU;
                float4 _OrbitStyle;
                float4 _OrbitStyleB;
                float _TrailBoost;
                float _Brightness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float3 nextOS     : TEXCOORD1;
            };
            // Varyings float (bukan half): lihat PlanetSurface.shader.
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0; // x = posisi orbit, y = sisi
                float3 positionWS : TEXCOORD1;
                float  halfPx     : TEXCOORD2;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 p0 = TransformObjectToWorld(v.positionOS.xyz);
                float3 p1 = TransformObjectToWorld(v.nextOS);
                float4 c0 = TransformWorldToHClip(p0);
                float4 c1 = TransformWorldToHClip(p1);
                float2 halfScreen = _ScreenParams.xy * 0.5;
                float2 s0 = c0.xy / max(abs(c0.w), 1e-4) * halfScreen;
                float2 s1 = c1.xy / max(abs(c1.w), 1e-4) * halfScreen;
                float2 dir = s1 - s0;
                dir = dot(dir, dir) > 1e-8 ? normalize(dir) : float2(1, 0);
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
                float behind = frac(_PlanetU - i.uv.x + 1.0);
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

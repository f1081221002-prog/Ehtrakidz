// Koma komet: quad billboard di inti. Additive HDR, ukuran minimum dalam piksel agar terlihat dari jauh.
// Komet TIDAK terbakar: panas Matahari membuat es menyublim → gas & debu menyembur dari sisi siang inti.
// - Inti: titik putih kecil yang sangat terang.
// - Koma: awan gas kehijauan (emisi C₂/CN, warna asli koma komet), tertekan di sisi Matahari dan
//   memanjang ke arah ekor (bentuk "tudung" parabola).
// - Jet: semburan gas-debu dari sisi siang yang berputar mengikuti rotasi inti dan berdenyut (Giotto 1986).
// - Kilau gas: guratan radial halus yang bergerak keluar.
// Data lewat MaterialPropertyBlock (CometTail.cs): _Coma = (radius dunia, radius min px, intensitas, -).
// Tingkat Rendah (_OrbitariumLowTier): tanpa jet dan guratan.
Shader "Ethrakidz/Orbitarium/CometComa"
{
    Properties
    {
        [NoScaleOffset] _NoiseTex ("Noise 3D", 3D) = "" {}
        [HideInInspector] _Coma ("Radius, min px, intensitas", Vector) = (0.4, 7, 1, 0)
        [HideInInspector] _ComaColor ("Warna", Color) = (0.75, 1.15, 1, 1)
        _CoreSharpness ("Ketajaman Inti", Range(5, 400)) = 160
        [HDR] _GasColor ("Warna Gas Koma", Color) = (0.35, 1.0, 0.7, 1)
        [HDR] _JetColor ("Warna Jet", Color) = (1.0, 0.95, 0.85, 1)
        _Jets ("Kekuatan Jet", Range(0, 3)) = 1.2
        _JetSpeed ("Kecepatan Putar Jet", Range(0, 2)) = 0.25
        _MinPixelsBoost ("Pengali Ukuran Minimum", Range(1, 4)) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-19" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "CometComa"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #define ORB_NOISE_TEXTURE
            #include "OrbitariumNoise.hlsl"

            float4 _OrbitariumSunPosition;
            CBUFFER_START(UnityPerMaterial)
                float4 _Coma, _ComaColor, _GasColor, _JetColor;
                float _CoreSharpness, _Jets, _JetSpeed, _MinPixelsBoost;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 q : TEXCOORD0;
                float dim : TEXCOORD1;
                float2 anti : TEXCOORD2;    // arah anti-Matahari di layar
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 c = TransformObjectToWorld(float3(0, 0, 0));
                float3 cVS = TransformWorldToView(c);
                float3 sVS = TransformWorldToView(_OrbitariumSunPosition.xyz);
                float2 a = cVS.xy - sVS.xy;
                o.anti = dot(a, a) > 1e-10 ? normalize(a) : float2(1, 0);
                float pixel = max(-cVS.z, 1e-3) * 2.0 / (UNITY_MATRIX_P[1][1] * 1080.0);
                float r = max(_Coma.x, _Coma.y * _MinPixelsBoost * pixel);
                o.dim = max(sqrt(saturate(_Coma.x / r)), 0.6);
                float3 pVS = cVS + float3(v.positionOS.xy * 2.0 * r, 0);   // quad bawaan ±0,5 → ±r
                o.positionCS = TransformWViewToHClip(pVS);
                o.q = v.positionOS.xy * 2.0;
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float r = length(i.q);
                if (r > 1.0) return 0;
                bool low = _OrbitariumLowTier > 0.5;
                float2 a = i.anti;
                float along = dot(i.q, a);                    // + ke arah ekor, − ke arah Matahari
                float perp = dot(i.q, float2(-a.y, a.x));
                float t = _Time.y;

                // Tudung parabola: tertekan di sisi Matahari, memanjang ke arah ekor.
                float re = length(float2(along * (along > 0.0 ? 0.55 : 1.6), perp));
                float gas = 1.0 / (1.0 + re * 14.0) - 1.0 / 15.0;
                float edge = 1.0 - smoothstep(0.5, 1.0, r);
                float3 col = _GasColor.rgb * _ComaColor.g * gas * edge * 1.6;

                // Inti putih + pendar dalam.
                float core = exp(-r * r * _CoreSharpness);
                float inner = exp(-re * re * 60.0);
                col += float3(1.3, 1.3, 1.2) * core + float3(0.9, 1.0, 0.95) * inner * 0.6;

                if (!low)
                {
                    // Jet sisi siang: 3 kipas sempit di sekitar arah Matahari, berputar pelan & berdenyut.
                    float ang = atan2(perp, -along);           // 0 = tepat ke arah Matahari
                    float spin = t * _JetSpeed;
                    float jets = 0.0;
                    [unroll] for (int k = 0; k < 3; k++)
                    {
                        float c0 = sin(spin + k * 2.1) * 0.9;  // sudut jet bergoyang ±50° karena rotasi inti
                        float d = ang - c0;
                        d -= 6.2831853 * round(d / 6.2831853);
                        float wJet = 0.09 + 0.05 * k;
                        float pulse = 0.6 + 0.4 * sin(t * (1.3 + 0.4 * k) + k * 1.7);
                        jets += exp(-d * d / (wJet * wJet)) * pulse;
                    }
                    // Jet melengkung ke belakang (didorong tekanan radiasi) → memudar lebih cepat di sisi Matahari.
                    float reach = exp(-r * (along < 0.0 ? 5.0 : 9.0)) * smoothstep(0.0, 0.05, r);
                    col += _JetColor.rgb * jets * reach * _Jets * 0.8;

                    // Guratan gas radial yang mengalir keluar.
                    float2 dir = i.q / max(r, 1e-4);
                    float st = OrbNoise3(float3(dir * 6.0, r * 5.0 - t * 0.8));
                    col += _GasColor.rgb * gas * edge * smoothstep(0.55, 0.9, st) * 0.9;
                }

                float4 o = float4(col * _Coma.z * i.dim, 1);
                // Kompres terang (warna tetap, tidak jadi putih polos), sisakan HDR untuk bloom.
                float m = max(o.r, max(o.g, o.b));
                o.rgb *= 1.6 / (1.0 + m * 0.6) ;
                return o;
            }
            ENDHLSL
        }
    }
}

// Sabuk asteroid: posisi tiap asteroid dihitung di GPU dari elemen orbitnya (persamaan Kepler, 3 iterasi Newton).
// UV0 = (a_tampil, e, M0, n rad/hari), UV1 = (i, Ω, ω, laju putar rad/s), UV2 = (radius tampil, seed sumbu).
// _OrbitariumDays (global) = hari sejak J2000 dari SimulationClock. Ukuran minimum di layar agar sabuk terlihat dari jauh.
// Permukaan batu: segi (normal dari turunan layar, tanpa menambah verteks) + cahaya regolit Lommel–Seeliger.
// Warna verteks = jenis spektral (S batuan kemerahan, C karbon gelap, M logam) dari AsteroidBelt.cs.
Shader "Ethrakidz/Orbitarium/AsteroidBelt"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Ambient ("Cahaya Sisi Malam", Range(0, 0.4)) = 0.08
        _MinPixels ("Ukuran Minimum (px 1080p)", Float) = 1.3
        _MaxScale ("Pembesaran Maksimum", Float) = 120
        _Facet ("Permukaan Bersegi", Range(0, 1)) = 0.7
        _LunarLambert ("Regolit: Lommel–Seeliger (0 = Lambert)", Range(0, 1)) = 0.9
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "AsteroidBelt"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _OrbitariumSunPosition;
            float _OrbitariumDays;
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Ambient, _MinPixels, _MaxScale;
                float _Facet, _LunarLambert;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
                float4 orbitA     : TEXCOORD0;
                float4 orbitB     : TEXCOORD1;
                float2 extra      : TEXCOORD2;
            };
            // Varyings float (bukan half): lihat PlanetSurface.shader.
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 color      : TEXCOORD2;
            };

            float3 RotateAxis(float3 v, float3 k, float ang)
            {
                float c = cos(ang), s = sin(ang);
                return v * c + cross(k, v) * s + k * dot(k, v) * (1.0 - c);
            }

            Varyings vert (Attributes v)
            {
                Varyings o;
                float a = v.orbitA.x, e = v.orbitA.y, M0 = v.orbitA.z, n = v.orbitA.w;
                float inc = v.orbitB.x, node = v.orbitB.y, argp = v.orbitB.z, spin = v.orbitB.w;
                float size = v.extra.x, seed = v.extra.y;

                // Anomali rata-rata → eksentrik (Newton, e kecil).
                float M = M0 + n * _OrbitariumDays;
                M -= TWO_PI * floor(M / TWO_PI);
                float E = M + e * sin(M);
                [unroll] for (int it = 0; it < 3; it++) E -= (E - e * sin(E) - M) / (1.0 - e * cos(E));
                float xp = a * (cos(E) - e);
                float yp = a * sqrt(1.0 - e * e) * sin(E);

                float cw = cos(argp), sw = sin(argp), cO = cos(node), sO = sin(node), ci = cos(inc), si = sin(inc);
                float x = (cw * cO - sw * sO * ci) * xp + (-sw * cO - cw * sO * ci) * yp;
                float y = (cw * sO + sw * cO * ci) * xp + (-sw * sO + cw * cO * ci) * yp;
                float z = (sw * si) * xp + (cw * si) * yp;
                float3 centerOS = float3(x, z, y);   // ekliptika → Unity (Y = kutub utara ekliptika)
                float3 centerWS = TransformObjectToWorld(centerOS);

                // Ukuran minimum di layar: asteroid jauh diperbesar agar tetap tampak sebagai titik debu.
                float dist = max(distance(_WorldSpaceCameraPos, centerWS), 1e-3);
                float pxPerUnit = abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y * 0.5 / dist;
                float minPx = _MinPixels * _ScreenParams.y / 1080.0;
                float scale = clamp(minPx / max(size * pxPerUnit, 1e-5), 1.0, _MaxScale);

                float3 axis = normalize(float3(sin(seed), 0.7, cos(seed * 1.3)));
                float ang = spin * _Time.y;
                float3 local = RotateAxis(v.positionOS.xyz, axis, ang) * size * scale;
                float3 nrm = RotateAxis(v.normalOS, axis, ang);

                o.positionWS = centerWS + local;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(nrm);
                o.color = v.color;
                return o;
            }

            float4 frag (Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                // Segi batuan: normal datar per segitiga dari turunan posisi di layar (arahnya disamakan dengan normal halus).
                float3 nF = cross(ddy(i.positionWS), ddx(i.positionWS));
                float lenF = length(nF);
                if (lenF > 1e-12)
                {
                    nF /= lenF;
                    if (dot(nF, N) < 0.0) nF = -nF;
                    N = normalize(lerp(N, nF, _Facet));
                }
                float3 L = normalize(_OrbitariumSunPosition.xyz - i.positionWS);
                float3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                float ndl = dot(N, L);
                float lam = saturate(ndl * 0.85 + 0.15);
                // Lommel–Seeliger (regolit gelap): terang lebih rata, tepi tidak menggelap seperti bola plastik.
                float mu0 = saturate(ndl), mu = saturate(dot(N, V));
                float ls = saturate(min(2.0 * mu0 / max(mu0 + mu, 0.05), 1.3) * 0.85 + 0.15 * saturate(ndl + 1.0));
                float diff = lerp(lam, ls, _LunarLambert);
                return float4(i.color.rgb * _Tint.rgb * (diff + _Ambient), 1);
            }
            ENDHLSL
        }
    }
}

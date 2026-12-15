// Noise bersama untuk shader Orbitarium (Matahari: granulasi, bintik, korona, prominensa).
// Semua float (bukan half): presisi half membuat pola pecah/berbintik di sebagian GPU HP dan Intel Iris Xe.
// Hash tanpa sin() (sin besar tidak stabil di GPU HP), berdasarkan "Hash without Sine" (Dave Hoskins).
#ifndef ORBITARIUM_NOISE_INCLUDED
#define ORBITARIUM_NOISE_INCLUDED

// 0 = Tinggi/Sedang, 1 = Rendah. Diisi TierContentApplier (Shader.SetGlobalFloat).
float _OrbitariumLowTier;

float OrbHash13(float3 p3)
{
    p3 = frac(p3 * 0.1031);
    p3 += dot(p3, p3.zyx + 31.32);
    return frac((p3.x + p3.y) * p3.z);
}

float OrbHash11(float p)
{
    p = frac(p * 0.1031);
    p *= p + 33.33;
    p *= p + p;
    return frac(p);
}

// Value noise 3D halus, hasil 0..1.
// ORB_NOISE_TEXTURE (Matahari, komet): nilai acak dibaca dari tekstur 3D 64³ (satu pembacaan) alih-alih 8 hash per panggilan.
// Interpolasi dikerjakan GPU, bentuk polanya sama, dan jauh lebih ringan di HP. Teksturnya dibuat OrbitariumBuilder.
#ifdef ORB_NOISE_TEXTURE
TEXTURE3D(_NoiseTex); SAMPLER(sampler_NoiseTex);
float OrbNoise3(float3 x)
{
    float3 i = floor(x);
    float3 f = x - i;
    f = f * f * (3.0 - 2.0 * f);
    return SAMPLE_TEXTURE3D_LOD(_NoiseTex, sampler_NoiseTex, (i + f + 0.5) / 64.0, 0).r;
}
#else
float OrbNoise3(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    float a = OrbHash13(i);
    float b = OrbHash13(i + float3(1, 0, 0));
    float c = OrbHash13(i + float3(0, 1, 0));
    float d = OrbHash13(i + float3(1, 1, 0));
    float e = OrbHash13(i + float3(0, 0, 1));
    float g = OrbHash13(i + float3(1, 0, 1));
    float h = OrbHash13(i + float3(0, 1, 1));
    float k = OrbHash13(i + float3(1, 1, 1));
    return lerp(lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y),
                lerp(lerp(e, g, f.x), lerp(h, k, f.x), f.y), f.z);
}
#endif

#endif

// Bayangan gerhana / transit satelit, dihitung analitis per piksel (tanpa shadow map).
// Data per renderer lewat MaterialPropertyBlock dari EclipseShadowSystem.cs:
//   _EclCasters[i] = posisi pusat pemberi bayangan RELATIF pusat penerima, dalam satuan radius penerima (xyz),
//                    w = radius pemberi bayangan (satuan radius penerima).
//   _EclSun        = arah ke Matahari (dunia, xyz) dan radius sudut Matahari dilihat dari penerima (w, radian).
//   _EclParams     = x jumlah pemberi bayangan (0 = mati), y kekuatan cahaya merah (gerhana Bulan total).
// Cahaya = bagian cakram Matahari yang masih terlihat dari titik permukaan → umbra, penumbra, dan
// cincin (anular) muncul dengan sendirinya. Untuk Bumi–Bulan dipakai ukuran & jarak ASLI (gerhana nyata);
// satelit lain memakai ukuran tampil (ilustrasi transit).
#ifndef ORBITARIUM_ECLIPSE_INCLUDED
#define ORBITARIUM_ECLIPSE_INCLUDED

float4 _EclCasters[4];
float4 _EclSun;
float4 _EclParams;

// Bagian luas cakram (radius 1) yang tertutup cakram radius b, jarak pusat d (satuan radius cakram 1).
float OrbDiscOverlap(float d, float b)
{
    if (d >= 1.0 + b) return 0.0;
    if (d <= abs(1.0 - b)) return b < 1.0 ? b * b : 1.0;
    float b2 = b * b, d2 = d * d;
    float x1 = acos(clamp((d2 + 1.0 - b2) / (2.0 * d), -1.0, 1.0));
    float x2 = acos(clamp((d2 + b2 - 1.0) / (2.0 * d * b), -1.0, 1.0));
    float k = 0.5 * sqrt(max((-d + 1.0 + b) * (d + 1.0 - b) * (d - 1.0 + b) * (d + 1.0 + b), 0.0));
    return saturate((x1 + b2 * x2 - k) / PI);
}

// Pengali cahaya Matahari (rgb) di titik permukaan. positionWS/centerWS dunia.
float3 OrbEclipseLight(float3 positionWS, float3 centerWS)
{
    if (_EclParams.x < 0.5) return float3(1, 1, 1);
    float3 p = normalize(positionWS - centerWS);
    float3 s = _EclSun.xyz;
    float sa = max(_EclSun.w, 1e-6);
    float light = 1.0;
    [unroll] for (int k = 0; k < 4; k++)
    {
        if (k < (int)_EclParams.x)
        {
            float4 c = _EclCasters[k];
            float3 v = c.xyz - p;
            float d = length(v);
            float3 u = v / d;
            float cosA = dot(u, s);
            if (cosA > 0.0)
            {
                float sep = atan2(length(cross(u, s)), cosA);
                float rm = asin(saturate(c.w / d));
                light *= 1.0 - OrbDiscOverlap(sep / sa, rm / sa);
            }
        }
    }
    // Gerhana Bulan: cahaya Matahari yang dibiaskan atmosfer Bumi membuat UMBRA berwarna tembaga
    // (penumbra hanya meredup abu-abu, seperti aslinya).
    float umbra = smoothstep(0.8, 1.0, 1.0 - light);
    return light.xxx + umbra * _EclParams.y * float3(0.42, 0.11, 0.04);
}

#endif

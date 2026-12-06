using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Mesh cincin annulus prosedural di bidang XZ (normal +Y), satuan = radius ekuator planet.
    /// UV: u = 0 tepi dalam → 1 tepi luar (radial), v = sudut keliling 0..1 (untuk busur, mis. busur Adams Neptunus).
    /// Cincin tebal (halo/gossamer Jupiter) dibuat dari beberapa lapisan bertumpuk dengan bobot Gaussian
    /// (warna vertex alpha); jumlah alpha semua lapisan = 1, sehingga dari atas tampak sama dengan cincin datar
    /// tetapi dari samping tampak sebagai awan debu yang tebal (sesuai pengamatan Galileo/Juno).
    /// Dua sisi digambar oleh shader (Cull Off).
    /// </summary>
    public static class RingMeshBuilder
    {
        public static Mesh Build(float innerRadius, float outerRadius, int segments, string name,
            int radialSegments = 1, int layers = 1, AnimationCurve thickness = null)
        {
            layers = Mathf.Max(1, layers);
            radialSegments = Mathf.Max(1, radialSegments);
            int cols = segments + 1, rows = radialSegments + 1;
            int perLayer = cols * rows;
            var verts = new Vector3[perLayer * layers];
            var normals = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            var colors = new Color[verts.Length];

            // Bobot Gaussian per lapisan, dinormalkan (jumlah = 1).
            var weights = new float[layers];
            float sum = 0f;
            for (int l = 0; l < layers; l++)
            {
                float x = layers == 1 ? 0f : (l / (float)(layers - 1) - 0.5f) * 2f; // -1..1
                weights[l] = Mathf.Exp(-x * x * 2f);
                sum += weights[l];
            }

            for (int l = 0; l < layers; l++)
            {
                float h = layers == 1 ? 0f : l / (float)(layers - 1) - 0.5f;          // -0.5..0.5
                for (int r = 0; r < rows; r++)
                {
                    float t = (float)r / radialSegments;
                    float radius = Mathf.Lerp(innerRadius, outerRadius, t);
                    float y = thickness != null ? h * thickness.Evaluate(radius) : 0f;
                    for (int i = 0; i < cols; i++)
                    {
                        float a = (float)i / segments * Mathf.PI * 2f;
                        int k = l * perLayer + r * cols + i;
                        verts[k] = new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
                        normals[k] = Vector3.up;
                        uvs[k] = new Vector2(t, (float)i / segments);
                        colors[k] = new Color(1f, 1f, 1f, weights[l] / sum);
                    }
                }
            }

            var tris = new int[layers * radialSegments * segments * 6];
            int n = 0;
            for (int l = 0; l < layers; l++)
            for (int r = 0; r < radialSegments; r++)
            for (int i = 0; i < segments; i++)
            {
                int a = l * perLayer + r * cols + i, b = a + cols, c = a + 1, d = b + 1;
                tris[n++] = a; tris[n++] = b; tris[n++] = c;
                tris[n++] = c; tris[n++] = b; tris[n++] = d;
            }

            var mesh = new Mesh { name = name };
            if (verts.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// UV sphere prosedural untuk peta equirectangular (tekstur planet NASA/SSS).
    /// Kolom vertex di garis jahitan diduplikasi (u=0 dan u=1) agar tidak ada seam,
    /// dan tangent dihitung untuk normal map. Diameter 1 (radius 0,5).
    /// </summary>
    public static class SphereMeshBuilder
    {
        public static Mesh Build(int longitudeSegments, int latitudeSegments, string name = "OrbitariumSphere")
        {
            int cols = longitudeSegments + 1;
            int rows = latitudeSegments + 1;
            var verts = new Vector3[cols * rows];
            var normals = new Vector3[verts.Length];
            var tangents = new Vector4[verts.Length];
            var uvs = new Vector2[verts.Length];

            for (int y = 0; y < rows; y++)
            {
                float v = (float)y / latitudeSegments;           // 0 = kutub selatan, 1 = utara
                float lat = (v - 0.5f) * Mathf.PI;
                float cl = Mathf.Cos(lat), sl = Mathf.Sin(lat);
                for (int x = 0; x < cols; x++)
                {
                    float u = (float)x / longitudeSegments;
                    // Bujur bertambah ke timur; dengan Unity tangan-kiri ini membuat peta tidak terbalik.
                    float lon = u * 2f * Mathf.PI;
                    var n = new Vector3(-cl * Mathf.Cos(lon), sl, -cl * Mathf.Sin(lon));
                    int i = y * cols + x;
                    verts[i] = n * 0.5f;
                    normals[i] = n;
                    uvs[i] = new Vector2(u, v);
                    var t = new Vector3(Mathf.Sin(lon), 0f, -Mathf.Cos(lon));
                    tangents[i] = new Vector4(t.x, t.y, t.z, -1f);
                }
            }

            var tris = new int[longitudeSegments * latitudeSegments * 6];
            int k = 0;
            for (int y = 0; y < latitudeSegments; y++)
            for (int x = 0; x < longitudeSegments; x++)
            {
                int a = y * cols + x, b = a + 1, c = a + cols, d = c + 1;
                tris[k++] = a; tris[k++] = c; tris[k++] = b;
                tris[k++] = b; tris[k++] = c; tris[k++] = d;
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

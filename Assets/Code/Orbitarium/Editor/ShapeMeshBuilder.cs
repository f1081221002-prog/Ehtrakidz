using System.IO;
using UnityEngine;

namespace Ethrakidz.Orbitarium.EditorTools
{
    /// <summary>
    /// Mesh bentuk tak beraturan untuk benda kecil (dibuat sekali di Editor, disimpan sebagai aset).
    /// Bentuknya dibaca dari peta radius Meshes/Radius_*.bytes: Phobos dan Deimos = model bentuk ASLI dari foto wahana
    /// (Ernst dkk. 2023); Proteus, Nereid, dan inti Halley = ilustrasi (lihat CREDITS.md).
    /// Normal map benda yang sama dipanggang dari peta radius ini juga, jadi relief halus dan bentuk besarnya cocok.
    /// </summary>
    public static class ShapeMeshBuilder
    {
        public static string[] Ids => new[] { "Phobos", "Deimos", "Proteus", "Nereid", "Halley" };

        private class RadiusMap
        {
            public int width, height;
            public float low, high;
            public Vector3 divide;      // radius (km) → mesh lokal per sumbu; rasio sumbu dikembalikan oleh skala objek
            public ushort[] data;       // baris 0 = kutub selatan, kolom 0 = bujur 180°

            private float At(int x, int y) => Mathf.Lerp(low, high, data[y * width + x % width] / 65535f);

            public float Sample(float u, float v)
            {
                float x = Mathf.Repeat(u, 1f) * width - 0.5f, y = Mathf.Clamp(v * height - 0.5f, 0f, height - 1f);
                if (x < 0f) x += width;
                int x0 = (int)x, y0 = Mathf.Min((int)y, height - 2);
                float fx = x - x0, fy = y - y0;
                return Mathf.Lerp(Mathf.Lerp(At(x0, y0), At(x0 + 1, y0), fx), Mathf.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), fx), fy);
            }
        }

        private static RadiusMap Load(string path)
        {
            using var r = new BinaryReader(File.OpenRead(path));
            var m = new RadiusMap { width = r.ReadInt32(), height = r.ReadInt32(), low = r.ReadSingle(), high = r.ReadSingle() };
            m.divide = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            m.data = new ushort[m.width * m.height];
            for (int i = 0; i < m.data.Length; i++) m.data[i] = r.ReadUInt16();
            return m;
        }

        private static Vector3 Direction(float u, float v)
        {
            float lat = (v - 0.5f) * Mathf.PI, lon = u * 2f * Mathf.PI, cl = Mathf.Cos(lat);
            return new Vector3(-cl * Mathf.Cos(lon), Mathf.Sin(lat), -cl * Mathf.Sin(lon));
        }

        /// <summary>Bangun mesh (jari-jari rata-rata 0,5, seperti bola SphereMeshBuilder; UV equirectangular).</summary>
        public static Mesh Build(string radiusPath, int columns, int rows, string name)
        {
            var map = Load(radiusPath);
            int cols = columns + 1, lines = rows + 1;
            var verts = new Vector3[cols * lines];
            var uvs = new Vector2[verts.Length];
            for (int y = 0; y < lines; y++)
            for (int x = 0; x < cols; x++)
            {
                float u = (float)x / columns, v = (float)y / rows;
                Vector3 p = Direction(u, v) * map.Sample(u, v);
                int i = y * cols + x;
                verts[i] = new Vector3(p.x / map.divide.x, p.y / map.divide.y, p.z / map.divide.z);
                uvs[i] = new Vector2(u, v);
            }
            foreach (int row in new[] { 0, rows })   // semua titik kutub di tempat yang sama
            {
                Vector3 mean = Vector3.zero;
                for (int x = 0; x < cols; x++) mean += verts[row * cols + x] / cols;
                for (int x = 0; x < cols; x++) verts[row * cols + x] = mean;
            }
            double sum = 0;
            foreach (var p in verts) sum += p.magnitude;
            float scale = 0.5f / (float)(sum / verts.Length);
            for (int i = 0; i < verts.Length; i++) verts[i] *= scale;

            var tris = new int[columns * rows * 6];
            for (int y = 0, k = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
            {
                int a = y * cols + x, b = a + 1, c = a + cols, d = c + 1;
                tris[k++] = a; tris[k++] = c; tris[k++] = b;
                tris[k++] = b; tris[k++] = c; tris[k++] = d;
            }

            // Normal halus; jahitan bujur dan kutub dijumlahkan supaya tidak ada garis.
            var normals = new Vector3[verts.Length];
            for (int t = 0; t < tris.Length; t += 3)
            {
                Vector3 n = Vector3.Cross(verts[tris[t + 1]] - verts[tris[t]], verts[tris[t + 2]] - verts[tris[t]]) * 1e4f;
                normals[tris[t]] += n; normals[tris[t + 1]] += n; normals[tris[t + 2]] += n;
            }
            for (int y = 0; y < lines; y++)
            {
                int first = y * cols, last = first + columns;
                normals[first] = normals[last] = normals[first] + normals[last];
            }
            foreach (int row in new[] { 0, rows })
            {
                Vector3 total = Vector3.zero;
                for (int x = 0; x < cols; x++) total += normals[row * cols + x];
                for (int x = 0; x < cols; x++) normals[row * cols + x] = total;
            }
            var tangents = new Vector4[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 n = normals[i] = normals[i].normalized;
                float lon = uvs[i].x * 2f * Mathf.PI;
                var east = new Vector3(Mathf.Sin(lon), 0f, -Mathf.Cos(lon));
                Vector3 t = (east - n * Vector3.Dot(n, east)).normalized;
                tangents[i] = new Vector4(t.x, t.y, t.z, -1f);
            }

            var mesh = new Mesh { name = name, vertices = verts, normals = normals, tangents = tangents, uv = uvs, triangles = tris };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

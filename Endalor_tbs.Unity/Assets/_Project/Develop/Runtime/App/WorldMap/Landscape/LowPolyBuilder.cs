using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Develop.Runtime.App.WorldMap.Landscape
{
    /// <summary>
    /// Плоско-затенённые low-poly меши (у каждого треугольника свои вершины) с несколькими подмешами —
    /// по подмешу на цвет. Процедурные деревья, валуны и доски моста — заглушки до настоящих моделей.
    /// </summary>
    public sealed class LowPolyBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<int>[] _submeshes;

        public LowPolyBuilder(int submeshCount)
        {
            _submeshes = new List<int>[submeshCount];

            for (int i = 0; i < submeshCount; i++)
                _submeshes[i] = new List<int>();
        }

        public void Clear()
        {
            _vertices.Clear();
            _normals.Clear();

            foreach (List<int> triangles in _submeshes)
                triangles.Clear();
        }

        public void Triangle(int submesh, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            int start = _vertices.Count;
            _vertices.Add(a);
            _vertices.Add(b);
            _vertices.Add(c);
            _normals.Add(normal);
            _normals.Add(normal);
            _normals.Add(normal);
            _submeshes[submesh].Add(start);
            _submeshes[submesh].Add(start + 1);
            _submeshes[submesh].Add(start + 2);
        }

        public void Quad(int submesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Triangle(submesh, a, b, c);
            Triangle(submesh, a, c, d);
        }

        /// <summary>Конус (или усечённая призма при topRadius &gt; 0) вдоль Y.</summary>
        public void Cone(int submesh, Vector3 basePoint, float height, float radius, int sides, float twist,
            float topRadius = 0f)
        {
            Vector3 apex = basePoint + Vector3.up * height;

            for (int i = 0; i < sides; i++)
            {
                Vector3 p0 = basePoint + Ring(i, sides, twist) * radius;
                Vector3 p1 = basePoint + Ring(i + 1, sides, twist) * radius;

                if (topRadius <= 0f)
                {
                    Triangle(submesh, p0, apex, p1);
                }
                else
                {
                    Vector3 t0 = apex + Ring(i, sides, twist) * topRadius;
                    Vector3 t1 = apex + Ring(i + 1, sides, twist) * topRadius;
                    Quad(submesh, p0, t0, t1, p1);
                }

                Triangle(submesh, basePoint, p0, p1);
            }
        }

        /// <summary>Валун: искажённый октаэдр, сплюснутый по высоте.</summary>
        public void Boulder(int submesh, Vector3 center, float size, Vector3[] jitter)
        {
            var v = new Vector3[6];
            v[0] = new Vector3(0f, 0.75f, 0f);
            v[1] = new Vector3(0f, -0.35f, 0f);
            v[2] = new Vector3(1f, 0.05f, 0f);
            v[3] = new Vector3(0f, 0.05f, 1f);
            v[4] = new Vector3(-1f, 0.05f, 0f);
            v[5] = new Vector3(0f, 0.05f, -1f);

            for (int i = 0; i < v.Length; i++)
                v[i] = center + (v[i] + jitter[i]) * size;

            for (int i = 0; i < 4; i++)
            {
                Vector3 a = v[2 + i], b = v[2 + (i + 1) % 4];
                Triangle(submesh, v[0], b, a);
                Triangle(submesh, v[1], a, b);
            }
        }

        /// <summary>Осевой бокс со всеми гранями.</summary>
        public void Box(int submesh, Vector3 center, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            Vector3 c = center;
            Vector3 p000 = c + new Vector3(-h.x, -h.y, -h.z), p100 = c + new Vector3(h.x, -h.y, -h.z);
            Vector3 p010 = c + new Vector3(-h.x, h.y, -h.z), p110 = c + new Vector3(h.x, h.y, -h.z);
            Vector3 p001 = c + new Vector3(-h.x, -h.y, h.z), p101 = c + new Vector3(h.x, -h.y, h.z);
            Vector3 p011 = c + new Vector3(-h.x, h.y, h.z), p111 = c + new Vector3(h.x, h.y, h.z);

            Quad(submesh, p010, p011, p111, p110); // верх
            Quad(submesh, p000, p010, p110, p100); // -Z
            Quad(submesh, p101, p111, p011, p001); // +Z
            Quad(submesh, p100, p110, p111, p101); // +X
            Quad(submesh, p001, p011, p010, p000); // -X
        }

        public void Build(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = _vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.subMeshCount = _submeshes.Length;

            for (int i = 0; i < _submeshes.Length; i++)
                mesh.SetTriangles(_submeshes[i], i, false);

            mesh.RecalculateBounds();
        }

        private static Vector3 Ring(int index, int sides, float twist)
        {
            float angle = twist + index * Mathf.PI * 2f / sides;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }
    }
}

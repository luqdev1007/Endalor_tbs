using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Develop.Runtime.App.WorldMap.Terrain
{
    /// <summary>
    /// Накапливает осевые боксы в один меш: верх и выбранные боковые грани, без низа.
    /// Плоские нормали (у каждой грани свои вершины).
    /// </summary>
    public sealed class BoxMeshBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<int> _triangles = new List<int>();

        public int VertexCount => _vertices.Count;

        public void Clear()
        {
            _vertices.Clear();
            _normals.Clear();
            _triangles.Clear();
        }

        public void AddTop(float minX, float minZ, float maxX, float maxZ, float y) =>
            AddQuad(
                new Vector3(minX, y, minZ), new Vector3(minX, y, maxZ),
                new Vector3(maxX, y, maxZ), new Vector3(maxX, y, minZ), Vector3.up);

        /// <summary>Боковая грань по стороне клетки; side — направление наружу (±X или ±Z).</summary>
        public void AddSide(float minX, float minZ, float maxX, float maxZ, float bottom, float top, Vector3 side)
        {
            if (top <= bottom)
                return;

            if (side == Vector3.forward)
                AddQuad(new Vector3(maxX, bottom, maxZ), new Vector3(maxX, top, maxZ),
                    new Vector3(minX, top, maxZ), new Vector3(minX, bottom, maxZ), side);
            else if (side == Vector3.back)
                AddQuad(new Vector3(minX, bottom, minZ), new Vector3(minX, top, minZ),
                    new Vector3(maxX, top, minZ), new Vector3(maxX, bottom, minZ), side);
            else if (side == Vector3.right)
                AddQuad(new Vector3(maxX, bottom, minZ), new Vector3(maxX, top, minZ),
                    new Vector3(maxX, top, maxZ), new Vector3(maxX, bottom, maxZ), side);
            else
                AddQuad(new Vector3(minX, bottom, maxZ), new Vector3(minX, top, maxZ),
                    new Vector3(minX, top, minZ), new Vector3(minX, bottom, minZ), side);
        }

        public void AddBox(Vector3 center, Vector3 size)
        {
            Vector3 half = size * 0.5f;
            float minX = center.x - half.x, maxX = center.x + half.x;
            float minZ = center.z - half.z, maxZ = center.z + half.z;
            float bottom = center.y - half.y, top = center.y + half.y;

            AddTop(minX, minZ, maxX, maxZ, top);
            AddSide(minX, minZ, maxX, maxZ, bottom, top, Vector3.forward);
            AddSide(minX, minZ, maxX, maxZ, bottom, top, Vector3.back);
            AddSide(minX, minZ, maxX, maxZ, bottom, top, Vector3.right);
            AddSide(minX, minZ, maxX, maxZ, bottom, top, Vector3.left);
        }

        public Mesh Build(string name, Mesh reuse = null)
        {
            Mesh mesh = reuse != null ? reuse : new Mesh { name = name };
            mesh.Clear();
            mesh.indexFormat = _vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Вершины по часовой стрелке, если смотреть снаружи (лицевая сторона в Unity).
        private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int start = _vertices.Count;
            _vertices.Add(a);
            _vertices.Add(b);
            _vertices.Add(c);
            _vertices.Add(d);

            for (int i = 0; i < 4; i++)
                _normals.Add(normal);

            _triangles.Add(start);
            _triangles.Add(start + 1);
            _triangles.Add(start + 2);
            _triangles.Add(start);
            _triangles.Add(start + 2);
            _triangles.Add(start + 3);
        }
    }
}

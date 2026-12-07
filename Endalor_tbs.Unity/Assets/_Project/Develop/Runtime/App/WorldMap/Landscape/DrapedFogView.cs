using System;
using System.Collections.Generic;
using _Project.Develop.Runtime.App.Common;
using Endalor.Core.Map;
using Endalor.Core.Map.Events;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace _Project.Develop.Runtime.App.WorldMap.Landscape
{
    /// <summary>
    /// Туман войны для ландшафта: тёмный покров, повторяющий рельеф (2×2 квадрата на клетку) чуть выше земли и воды,
    /// с «юбкой» вниз на границе с исследованным. Декор и объекты под туманом не строятся. Пересборка при CellsRevealed.
    /// </summary>
    public sealed class DrapedFogView : IDisposable
    {
        private const int Subdivisions = 2;

        private readonly MapSession _session;
        private readonly MapGridLayout _layout;
        private readonly MapHeightField _heights;
        private readonly SceneViewRoot _viewRoot;
        private readonly UnityEventBus _eventBus;
        private readonly WorldMapViewConfig _config;

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<int> _triangles = new List<int>();

        private Mesh _mesh;
        private IDisposable _subscription;

        public DrapedFogView(MapSession session, MapGridLayout layout, MapHeightField heights, SceneViewRoot viewRoot,
            UnityEventBus eventBus, WorldMapViewConfig config)
        {
            _session = session;
            _layout = layout;
            _heights = heights;
            _viewRoot = viewRoot;
            _eventBus = eventBus;
            _config = config;
        }

        public void Build()
        {
            var go = new GameObject("Fog", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(_viewRoot.Root, false);

            _mesh = new Mesh { name = "Fog", indexFormat = IndexFormat.UInt32 };
            _mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = _mesh;

            var meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            ViewMaterials.Paint(meshRenderer, _config.Landscape.DecorMaterial, ViewMaterials.ColorBlock(_config.FogColor));

            Rebuild();
            _subscription = _eventBus.Subscribe<CellsRevealed>(_ => Rebuild());
        }

        public void Dispose()
        {
            _subscription?.Dispose();

            if (_mesh != null)
                Object.Destroy(_mesh);
        }

        private void Rebuild()
        {
            _vertices.Clear();
            _triangles.Clear();

            for (int y = 0; y < _layout.Height; y++)
            {
                for (int x = 0; x < _layout.Width; x++)
                {
                    var cell = new GridPos(x, y);

                    if (!_session.IsExplored(cell))
                        AddCell(cell);
                }
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }

        private void AddCell(GridPos cell)
        {
            Vector3 center = _layout.CellToWorld(cell);
            float minX = center.x - 0.5f, minZ = center.z - 0.5f;
            const float step = 1f / Subdivisions;
            int start = _vertices.Count;

            for (int j = 0; j <= Subdivisions; j++)
                for (int i = 0; i <= Subdivisions; i++)
                    _vertices.Add(Top(minX + i * step, minZ + j * step));

            for (int j = 0; j < Subdivisions; j++)
            {
                for (int i = 0; i < Subdivisions; i++)
                {
                    int a = start + j * (Subdivisions + 1) + i;
                    int b = a + Subdivisions + 1;
                    _triangles.Add(a);
                    _triangles.Add(b);
                    _triangles.Add(b + 1);
                    _triangles.Add(a);
                    _triangles.Add(b + 1);
                    _triangles.Add(a + 1);
                }
            }

            // Юбка там, где сосед открыт или край карты. Север в Core — y-1, в мире +Z.
            float maxX = minX + 1f, maxZ = minZ + 1f;
            if (IsOpen(cell.X, cell.Y - 1)) AddSkirt(new Vector3(maxX, 0f, maxZ), new Vector3(minX, 0f, maxZ));
            if (IsOpen(cell.X, cell.Y + 1)) AddSkirt(new Vector3(minX, 0f, minZ), new Vector3(maxX, 0f, minZ));
            if (IsOpen(cell.X + 1, cell.Y)) AddSkirt(new Vector3(maxX, 0f, minZ), new Vector3(maxX, 0f, maxZ));
            if (IsOpen(cell.X - 1, cell.Y)) AddSkirt(new Vector3(minX, 0f, maxZ), new Vector3(minX, 0f, minZ));
        }

        // Вертикальная полоса от края покрова вниз под землю, двусторонняя.
        private void AddSkirt(Vector3 from, Vector3 to)
        {
            for (int k = 0; k < Subdivisions; k++)
            {
                Vector3 p0 = Vector3.Lerp(from, to, (float)k / Subdivisions);
                Vector3 p1 = Vector3.Lerp(from, to, (float)(k + 1) / Subdivisions);
                Vector3 top0 = Top(p0.x, p0.z), top1 = Top(p1.x, p1.z);
                Vector3 bottom0 = new Vector3(p0.x, top0.y - 0.6f, p0.z);
                Vector3 bottom1 = new Vector3(p1.x, top1.y - 0.6f, p1.z);

                int start = _vertices.Count;
                _vertices.Add(bottom0);
                _vertices.Add(top0);
                _vertices.Add(top1);
                _vertices.Add(bottom1);
                _triangles.Add(start);
                _triangles.Add(start + 1);
                _triangles.Add(start + 2);
                _triangles.Add(start);
                _triangles.Add(start + 2);
                _triangles.Add(start + 3);
                // Обратная сторона — чтобы юбку было видно при любом повороте камеры.
                _triangles.Add(start);
                _triangles.Add(start + 2);
                _triangles.Add(start + 1);
                _triangles.Add(start);
                _triangles.Add(start + 3);
                _triangles.Add(start + 2);
            }
        }

        // Максимум рельефа вокруг вершины: покров грубее террейна, острые пики не должны протыкать туман.
        private Vector3 Top(float x, float z)
        {
            const float reach = 0.3f;
            float ground = _heights.WaterLevel;
            ground = Mathf.Max(ground, _heights.Sample(x, z));
            ground = Mathf.Max(ground, _heights.Sample(x + reach, z));
            ground = Mathf.Max(ground, _heights.Sample(x - reach, z));
            ground = Mathf.Max(ground, _heights.Sample(x, z + reach));
            ground = Mathf.Max(ground, _heights.Sample(x, z - reach));
            return new Vector3(x, ground + _config.Landscape.FogLift, z);
        }

        private bool IsOpen(int x, int y)
        {
            var cell = new GridPos(x, y);
            return !_layout.InBounds(cell) || _session.IsExplored(cell);
        }
    }
}

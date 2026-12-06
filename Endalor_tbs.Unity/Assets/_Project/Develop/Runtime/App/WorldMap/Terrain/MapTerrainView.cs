using System;
using Endalor.Core.Map;
using _Project.Develop.Runtime.App.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Develop.Runtime.App.WorldMap.Terrain
{
    /// <summary>
    /// Рисует местность: по одному объединённому мешу на тип (≈6 объектов на всю карту), без коллайдеров.
    /// Боковая грань строится, только если сосед ниже — скрытые грани не рисуются.
    /// </summary>
    public sealed class MapTerrainView : IDisposable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly MapDefinition _map;
        private readonly MapGridLayout _layout;
        private readonly WorldMapViewConfig _config;
        private readonly SceneViewRoot _viewRoot;

        private Transform _root;

        public MapTerrainView(MapDefinition map, MapGridLayout layout, WorldMapViewConfig config, SceneViewRoot viewRoot)
        {
            _map = map;
            _layout = layout;
            _config = config;
            _viewRoot = viewRoot;
        }

        public void Build()
        {
            _root = _viewRoot.CreateChild("Terrain");
            var builder = new BoxMeshBuilder();

            foreach (TerrainType terrain in (TerrainType[])Enum.GetValues(typeof(TerrainType)))
            {
                builder.Clear();
                AddCells(builder, terrain);

                if (builder.VertexCount > 0)
                    CreateRenderer(terrain, builder.Build($"Terrain_{terrain}"));
            }
        }

        public void Dispose()
        {
            if (_root == null)
                return;

            foreach (MeshFilter filter in _root.GetComponentsInChildren<MeshFilter>())
                Object.Destroy(filter.sharedMesh);
        }

        private void AddCells(BoxMeshBuilder builder, TerrainType terrain)
        {
            float bottom = _config.TileBottom;

            for (int y = 0; y < _map.Height; y++)
            {
                for (int x = 0; x < _map.Width; x++)
                {
                    var cell = new GridPos(x, y);

                    if (_map.GetTerrain(cell) != terrain)
                        continue;

                    float top = _config.GetLook(terrain).Height;
                    Vector3 center = _layout.CellToWorld(cell);
                    float minX = center.x - 0.5f, maxX = center.x + 0.5f;
                    float minZ = center.z - 0.5f, maxZ = center.z + 0.5f;

                    builder.AddTop(minX, minZ, maxX, maxZ, top);
                    // В координатах Core север — y-1, в мире это +Z.
                    builder.AddSide(minX, minZ, maxX, maxZ, NeighbourTop(x, y - 1, bottom), top, Vector3.forward);
                    builder.AddSide(minX, minZ, maxX, maxZ, NeighbourTop(x, y + 1, bottom), top, Vector3.back);
                    builder.AddSide(minX, minZ, maxX, maxZ, NeighbourTop(x + 1, y, bottom), top, Vector3.right);
                    builder.AddSide(minX, minZ, maxX, maxZ, NeighbourTop(x - 1, y, bottom), top, Vector3.left);
                }
            }
        }

        private float NeighbourTop(int x, int y, float outside)
        {
            var cell = new GridPos(x, y);
            return _map.InBounds(cell) ? _config.GetLook(_map.GetTerrain(cell)).Height : outside;
        }

        private void CreateRenderer(TerrainType terrain, Mesh mesh)
        {
            var go = new GameObject($"Terrain_{terrain}", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(_root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;

            var meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _config.TileMaterial;

            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, _config.GetLook(terrain).Color);
            meshRenderer.SetPropertyBlock(block);
        }
    }
}

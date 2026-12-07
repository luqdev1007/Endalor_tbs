using System;
using _Project.Develop.Runtime.App.Common;
using Endalor.Core.Map;
using Endalor.Core.Map.Events;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Develop.Runtime.App.WorldMap.Terrain
{
    /// <summary>
    /// Рисует местность: по одному объединённому мешу на тип (≈6 объектов на всю карту), без коллайдеров.
    /// Только исследованные клетки — силуэт скрытого в тумане не выдаётся; пересборка при CellsRevealed.
    /// Боковая грань строится, только если сосед ниже (неисследованный сосед считается «пустотой»).
    /// </summary>
    public sealed class MapTerrainView : IDisposable
    {
        private readonly MapSession _session;
        private readonly MapGridLayout _layout;
        private readonly WorldMapViewConfig _config;
        private readonly SceneViewRoot _viewRoot;
        private readonly UnityEventBus _eventBus;
        private readonly BoxMeshBuilder _builder = new BoxMeshBuilder();
        private readonly TerrainType[] _types = (TerrainType[])Enum.GetValues(typeof(TerrainType));

        private Mesh[] _meshes;
        private IDisposable _subscription;

        public MapTerrainView(MapSession session, MapGridLayout layout, WorldMapViewConfig config,
            SceneViewRoot viewRoot, UnityEventBus eventBus)
        {
            _session = session;
            _layout = layout;
            _config = config;
            _viewRoot = viewRoot;
            _eventBus = eventBus;
        }

        private MapDefinition Map => _session.Map;

        public void Build()
        {
            Transform root = _viewRoot.CreateChild("Terrain");
            _meshes = new Mesh[_types.Length];

            for (int i = 0; i < _types.Length; i++)
            {
                _meshes[i] = new Mesh { name = $"Terrain_{_types[i]}" };
                _meshes[i].MarkDynamic();
                CreateRenderer(root, _types[i], _meshes[i]);
            }

            Rebuild();
            _subscription = _eventBus.Subscribe<CellsRevealed>(_ => Rebuild());
        }

        public void Dispose()
        {
            _subscription?.Dispose();

            if (_meshes == null)
                return;

            foreach (Mesh mesh in _meshes)
                Object.Destroy(mesh);
        }

        private void Rebuild()
        {
            for (int i = 0; i < _types.Length; i++)
            {
                _builder.Clear();
                AddCells(_types[i]);
                _builder.Build(_meshes[i].name, _meshes[i]);
            }
        }

        private void AddCells(TerrainType terrain)
        {
            float bottom = _config.TileBottom;
            float top = _config.GetLook(terrain).Height;

            for (int y = 0; y < Map.Height; y++)
            {
                for (int x = 0; x < Map.Width; x++)
                {
                    var cell = new GridPos(x, y);

                    if (Map.GetTerrain(cell) != terrain || !_session.IsExplored(cell))
                        continue;

                    Vector3 center = _layout.CellToWorld(cell);
                    float minX = center.x - 0.5f, maxX = center.x + 0.5f;
                    float minZ = center.z - 0.5f, maxZ = center.z + 0.5f;

                    _builder.AddTop(minX, minZ, maxX, maxZ, top);
                    // В координатах Core север — y-1, в мире это +Z.
                    _builder.AddSide(minX, minZ, maxX, maxZ, NeighbourTop(x, y - 1, bottom), top, Vector3.forward);
                    _builder.AddSide(minX, minZ, maxX, maxZ, NeighbourTop(x, y + 1, bottom), top, Vector3.back);
                    _builder.AddSide(minX, minZ, maxX, maxZ, NeighbourTop(x + 1, y, bottom), top, Vector3.right);
                    _builder.AddSide(minX, minZ, maxX, maxZ, NeighbourTop(x - 1, y, bottom), top, Vector3.left);
                }
            }
        }

        private float NeighbourTop(int x, int y, float outside)
        {
            var cell = new GridPos(x, y);
            return Map.InBounds(cell) && _session.IsExplored(cell)
                ? _config.GetLook(Map.GetTerrain(cell)).Height
                : outside;
        }

        private void CreateRenderer(Transform root, TerrainType terrain, Mesh mesh)
        {
            var go = new GameObject($"Terrain_{terrain}", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            ViewMaterials.Paint(go.GetComponent<MeshRenderer>(), _config.TileMaterial,
                ViewMaterials.ColorBlock(_config.GetLook(terrain).Color));
        }
    }
}

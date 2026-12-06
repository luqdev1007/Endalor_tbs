using System;
using _Project.Develop.Runtime.App.Common;
using _Project.Develop.Runtime.App.WorldMap.Terrain;
using Endalor.Core.Map;
using Endalor.Core.Map.Events;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace _Project.Develop.Runtime.App.WorldMap.Fog
{
    /// <summary>
    /// Туман войны: один меш низких тёмных боксов над неисследованными клетками (местность там не рисуется).
    /// Боковые грани — только на границе с исследованными. Пересобирается при CellsRevealed.
    /// </summary>
    public sealed class FogView : IDisposable
    {
        private readonly MapSession _session;
        private readonly MapGridLayout _layout;
        private readonly SceneViewRoot _viewRoot;
        private readonly WorldMapViewConfig _config;
        private readonly UnityEventBus _eventBus;
        private readonly BoxMeshBuilder _builder = new BoxMeshBuilder();

        private Mesh _mesh;
        private IDisposable _subscription;

        public FogView(MapSession session, MapGridLayout layout, SceneViewRoot viewRoot, WorldMapViewConfig config,
            UnityEventBus eventBus)
        {
            _session = session;
            _layout = layout;
            _viewRoot = viewRoot;
            _config = config;
            _eventBus = eventBus;
        }

        public void Build()
        {
            var go = new GameObject("Fog", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(_viewRoot.Root, false);

            _mesh = new Mesh { name = "Fog" };
            _mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = _mesh;

            var meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            ViewMaterials.Paint(meshRenderer, _config.TileMaterial, ViewMaterials.ColorBlock(_config.FogColor));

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
            _builder.Clear();
            float top = _config.FogHeight;
            float bottom = _config.TileBottom;

            for (int y = 0; y < _layout.Height; y++)
            {
                for (int x = 0; x < _layout.Width; x++)
                {
                    var cell = new GridPos(x, y);

                    if (_session.IsExplored(cell))
                        continue;

                    Vector3 center = _layout.CellToWorld(cell);
                    float minX = center.x - 0.5f, maxX = center.x + 0.5f;
                    float minZ = center.z - 0.5f, maxZ = center.z + 0.5f;

                    _builder.AddTop(minX, minZ, maxX, maxZ, top);

                    // Грань нужна, если сосед открыт или это край карты. Север в Core — y-1, в мире +Z.
                    AddSideIfOpen(x, y - 1, minX, minZ, maxX, maxZ, bottom, top, Vector3.forward);
                    AddSideIfOpen(x, y + 1, minX, minZ, maxX, maxZ, bottom, top, Vector3.back);
                    AddSideIfOpen(x + 1, y, minX, minZ, maxX, maxZ, bottom, top, Vector3.right);
                    AddSideIfOpen(x - 1, y, minX, minZ, maxX, maxZ, bottom, top, Vector3.left);
                }
            }

            _builder.Build("Fog", _mesh);
        }

        private void AddSideIfOpen(int x, int y, float minX, float minZ, float maxX, float maxZ, float bottom, float top,
            Vector3 side)
        {
            var neighbour = new GridPos(x, y);

            if (_layout.InBounds(neighbour) && !_session.IsExplored(neighbour))
                return;

            _builder.AddSide(minX, minZ, maxX, maxZ, bottom, top, side);
        }
    }
}

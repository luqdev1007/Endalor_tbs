using System;
using System.Collections.Generic;
using _Project.Develop.Runtime.App.Common;
using _Project.Develop.Runtime.App.WorldMap.Terrain;
using Endalor.Core.Map;
using Endalor.Core.Map.Events;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Develop.Runtime.App.WorldMap.Objects
{
    /// <summary>
    /// Подбираемые объекты (кучки золота — жёлтые кубики). Видны только в исследованных клетках и пока не собраны.
    /// Видимость берётся из Core (MapSession.GetVisibleObjectAt), обновляется по событиям.
    /// </summary>
    public sealed class MapObjectsView : IDisposable
    {
        private static readonly Vector3 PileScale = new Vector3(0.42f, 0.28f, 0.42f);

        private readonly MapSession _session;
        private readonly MapSurface _surface;
        private readonly SceneViewRoot _viewRoot;
        private readonly WorldMapViewConfig _config;
        private readonly UnityEventBus _eventBus;
        private readonly List<GameObject> _views = new List<GameObject>();
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        private Mesh _mesh;

        public MapObjectsView(MapSession session, MapSurface surface, SceneViewRoot viewRoot, WorldMapViewConfig config,
            UnityEventBus eventBus)
        {
            _session = session;
            _surface = surface;
            _viewRoot = viewRoot;
            _config = config;
            _eventBus = eventBus;
        }

        public void Build()
        {
            Transform root = _viewRoot.CreateChild("Objects");

            var builder = new BoxMeshBuilder();
            builder.AddBox(new Vector3(0f, 0.5f, 0f), Vector3.one);
            _mesh = builder.Build("GoldPile");
            MaterialPropertyBlock goldBlock = ViewMaterials.ColorBlock(_config.GoldColor);

            foreach (MapObject mapObject in _session.Map.Objects)
            {
                var go = new GameObject($"{mapObject.Type}_{mapObject.Id}", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                go.transform.position = _surface.PointOn(mapObject.Position);
                go.transform.localScale = PileScale;
                go.transform.rotation = Quaternion.Euler(0f, 20f, 0f);
                go.GetComponent<MeshFilter>().sharedMesh = _mesh;
                ViewMaterials.Paint(go.GetComponent<MeshRenderer>(), _config.TileMaterial, goldBlock);
                _views.Add(go);
            }

            Refresh();
            _subscriptions.Add(_eventBus.Subscribe<CellsRevealed>(_ => Refresh()));
            _subscriptions.Add(_eventBus.Subscribe<GoldPicked>(_ => Refresh()));
        }

        public void Dispose()
        {
            foreach (IDisposable subscription in _subscriptions)
                subscription.Dispose();

            if (_mesh != null)
                Object.Destroy(_mesh);
        }

        private void Refresh()
        {
            IReadOnlyList<MapObject> objects = _session.Map.Objects;

            for (int i = 0; i < objects.Count; i++)
                _views[i].SetActive(_session.GetVisibleObjectAt(objects[i].Position) != null);
        }
    }
}

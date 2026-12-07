using System;
using System.Collections.Generic;
using _Project.Develop.Runtime.App.Common;
using _Project.Develop.Runtime.App.WorldMap.Terrain;
using Endalor.Core.Map;
using Endalor.Core.Map.Events;
using Endalor.Core.Map.Pathfinding;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace _Project.Develop.Runtime.App.WorldMap.Route
{
    /// <summary>
    /// Маршрут на карте: маркеры (сегодня — один цвет, следующие дни — другой), крупный маркер цели
    /// и подпись над целью со стоимостью и числом дней. Маркеры — пул без коллайдеров.
    /// </summary>
    public sealed class RoutePreviewView : IDisposable
    {
        private const float MarkerLift = 0.04f;
        private static readonly Vector3 StepScale = new Vector3(0.28f, 0.05f, 0.28f);
        private static readonly Vector3 TargetScale = new Vector3(0.55f, 0.09f, 0.55f);

        private readonly MapSession _session;
        private readonly MapSurface _surface;
        private readonly SceneViewRoot _viewRoot;
        private readonly WorldMapViewConfig _config;
        private readonly Camera _camera;
        private readonly UnityEventBus _eventBus;
        private readonly List<MeshRenderer> _markers = new List<MeshRenderer>();
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        private Transform _root;
        private Mesh _markerMesh;
        private MaterialPropertyBlock _todayBlock;
        private MaterialPropertyBlock _laterBlock;
        private Text _label;
        private Vector3 _labelAnchor;
        private int _activeMarkers;

        public RoutePreviewView(MapSession session, MapSurface surface, SceneViewRoot viewRoot,
            WorldMapViewConfig config, Camera camera, UnityEventBus eventBus)
        {
            _session = session;
            _surface = surface;
            _viewRoot = viewRoot;
            _config = config;
            _camera = camera;
            _eventBus = eventBus;
        }

        /// <summary>Есть показанный маршрут, по которому можно пойти повторным кликом.</summary>
        public bool HasRoute { get; private set; }

        public GridPos Target { get; private set; }

        /// <summary>Показан сохранённый маршрут героя из Core (а не новый, ещё не подтверждённый путь).</summary>
        public bool IsStoredRoute { get; private set; }

        public void Build(Canvas canvas)
        {
            _root = _viewRoot.CreateChild("Route");

            var builder = new BoxMeshBuilder();
            builder.AddBox(new Vector3(0f, 0.5f, 0f), Vector3.one);
            _markerMesh = builder.Build("RouteMarker");

            _todayBlock = ViewMaterials.ColorBlock(_config.RouteTodayColor);
            _laterBlock = ViewMaterials.ColorBlock(_config.RouteLaterColor);

            _label = RuntimeUi.CreateText(canvas.transform, "RouteLabel", string.Empty, 24, TextAnchor.LowerCenter);
            _label.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            RuntimeUi.Place(_label.rectTransform, Vector2.zero, Vector2.zero, new Vector2(320f, 40f));
            _label.rectTransform.pivot = new Vector2(0.5f, 0f);
            _label.enabled = false;

            _subscriptions.Add(_eventBus.Subscribe<HeroRouteChanged>(_ => ShowStoredRoute()));
            _subscriptions.Add(_eventBus.Subscribe<HeroStepped>(_ => ShowStoredRoute()));
            _subscriptions.Add(_eventBus.Subscribe<HeroStopped>(_ => ShowStoredRoute()));
            _subscriptions.Add(_eventBus.Subscribe<DayEnded>(_ => ShowStoredRoute()));
        }

        /// <summary>Показать новый путь (предпросмотр, ещё не подтверждён).</summary>
        public void Show(RoutePlan plan) => Show(plan, false);

        private void Show(RoutePlan plan, bool isStored)
        {
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                RouteStep step = plan.Steps[i];
                bool isTarget = i == plan.Steps.Count - 1;
                MeshRenderer marker = GetMarker(i);
                marker.transform.position = _surface.PointOn(step.Position, MarkerLift);
                marker.transform.localScale = isTarget ? TargetScale : StepScale;
                marker.SetPropertyBlock(step.DayOffset == 0 ? _todayBlock : _laterBlock);
            }

            HideMarkersFrom(plan.Steps.Count);

            HasRoute = true;
            IsStoredRoute = isStored;
            Target = plan.Target;
            _labelAnchor = _surface.PointOn(plan.Target, 0.6f);
            _label.text = plan.DaysNeeded == 1
                ? $"{plan.TotalCost} · сегодня"
                : $"{plan.TotalCost} · дней: {plan.DaysNeeded}";
            _label.color = Color.white;
            _label.enabled = true;
        }

        public void ShowNoPath(GridPos cell)
        {
            Clear();
            _labelAnchor = _surface.PointOn(cell, 0.6f);
            _label.text = "Нет пути";
            _label.color = new Color(1f, 0.55f, 0.5f);
            _label.enabled = true;
        }

        public void Clear()
        {
            HideMarkersFrom(0);
            HasRoute = false;
            IsStoredRoute = false;
            _label.enabled = false;
        }

        /// <summary>Показать оставшийся маршрут героя из Core (после шага, остановки, конца дня).</summary>
        public void ShowStoredRoute()
        {
            RoutePlan plan = _session.PlanStoredRoute();

            if (plan == null)
                Clear();
            else
                Show(plan, true);
        }

        public void UpdateLabel()
        {
            if (_label == null || !_label.enabled)
                return;

            Vector3 screen = _camera.WorldToScreenPoint(_labelAnchor);
            bool visible = screen.z > 0f;
            _label.canvasRenderer.SetAlpha(visible ? 1f : 0f);

            if (!visible)
                return;

            var canvasRect = (RectTransform)_label.canvas.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
            _label.rectTransform.anchoredPosition = local + canvasRect.rect.size * 0.5f;
        }

        public void Dispose()
        {
            foreach (IDisposable subscription in _subscriptions)
                subscription.Dispose();

            if (_markerMesh != null)
                Object.Destroy(_markerMesh);
        }

        private MeshRenderer GetMarker(int index)
        {
            while (_markers.Count <= index)
            {
                var go = new GameObject($"RouteMarker_{_markers.Count}", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(_root, false);
                go.GetComponent<MeshFilter>().sharedMesh = _markerMesh;
                var meshRenderer = go.GetComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = _config.TileMaterial;
                meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _markers.Add(meshRenderer);
            }

            MeshRenderer marker = _markers[index];
            marker.gameObject.SetActive(true);
            _activeMarkers = Mathf.Max(_activeMarkers, index + 1);
            return marker;
        }

        private void HideMarkersFrom(int index)
        {
            for (int i = index; i < _activeMarkers; i++)
                _markers[i].gameObject.SetActive(false);

            _activeMarkers = Mathf.Min(_activeMarkers, index);
        }
    }
}

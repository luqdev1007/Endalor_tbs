using _Project.Develop.Runtime.App.Common;
using Endalor.Core.Map;
using UnityEngine;

namespace _Project.Develop.Runtime.App.WorldMap.Hero
{
    /// <summary>Герой — капсула без коллайдера. Плавно переходит из клетки в клетку.</summary>
    public sealed class HeroView
    {
        private const float HalfHeight = 0.45f;

        private readonly SceneViewRoot _viewRoot;
        private readonly MapSurface _surface;
        private readonly WorldMapViewConfig _config;

        private Transform _transform;
        private Vector3 _from;
        private Vector3 _to;
        private float _elapsed;
        private float _duration;

        public HeroView(SceneViewRoot viewRoot, MapSurface surface, WorldMapViewConfig config)
        {
            _viewRoot = viewRoot;
            _surface = surface;
            _config = config;
        }

        public bool IsAnimating { get; private set; }

        public Vector3 Position => _transform.position;

        public void Build(GridPos start)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Hero";
            // Клики по карте считаются математикой плоскости — коллайдер не нужен.
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_viewRoot.Root, false);
            go.transform.localScale = new Vector3(0.5f, HalfHeight, 0.5f);
            ViewMaterials.Paint(go.GetComponent<Renderer>(), _config.TileMaterial, ViewMaterials.ColorBlock(_config.HeroColor));

            _transform = go.transform;
            _transform.position = Stand(start);
        }

        public void BeginStep(GridPos from, GridPos to)
        {
            _from = _transform.position;
            _to = Stand(to);
            bool diagonal = from.X != to.X && from.Y != to.Y;
            _duration = _config.HeroStepSeconds * (diagonal ? 1.41f : 1f);
            _elapsed = 0f;
            IsAnimating = true;
        }

        public void Tick(float deltaTime)
        {
            if (!IsAnimating)
                return;

            _elapsed += deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            _transform.position = Vector3.Lerp(_from, _to, t);

            if (t >= 1f)
                IsAnimating = false;
        }

        private Vector3 Stand(GridPos cell) => _surface.PointOn(cell, HalfHeight);
    }
}

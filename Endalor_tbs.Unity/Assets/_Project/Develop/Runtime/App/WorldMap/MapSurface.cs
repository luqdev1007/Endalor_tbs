using _Project.Develop.Runtime.App.WorldMap.Landscape;
using Endalor.Core.Map;
using UnityEngine;

namespace _Project.Develop.Runtime.App.WorldMap
{
    /// <summary>
    /// Поверхность карты: где стоят герой, маркеры и объекты, и какая клетка под курсором.
    /// Боксы — высота верхней грани; ландшафт — рельеф (не ниже воды).
    /// </summary>
    public sealed class MapSurface
    {
        private const float MaxPickDistance = 400f;
        private const float PickStep = 0.25f;

        private readonly MapDefinition _map;
        private readonly MapGridLayout _layout;
        private readonly WorldMapViewConfig _config;
        private readonly MapHeightField _heights;

        public MapSurface(MapDefinition map, MapGridLayout layout, WorldMapViewConfig config, MapHeightField heights)
        {
            _map = map;
            _layout = layout;
            _config = config;
            _heights = heights;
        }

        private bool IsLandscape => _config.Style == WorldMapVisualStyle.Landscape;

        public float TopAt(GridPos cell) => IsLandscape
            ? _heights.StandHeight(_layout.CellToWorld(cell))
            : _config.GetLook(_map.GetTerrain(cell)).Height;

        public Vector3 PointOn(GridPos cell, float lift = 0f) => _layout.CellToWorld(cell, TopAt(cell) + lift);

        /// <summary>Клетка под лучом. Ландшафт — шаг по лучу до пересечения с рельефом и уточнение делением пополам.</summary>
        public bool TryPickCell(Ray ray, out GridPos cell)
        {
            if (!IsLandscape)
                return _layout.TryRaycastCell(ray, out cell);

            float previous = 0f;

            for (float t = PickStep; t < MaxPickDistance; t += PickStep)
            {
                if (!IsBelowSurface(ray.GetPoint(t)))
                {
                    previous = t;
                    continue;
                }

                float low = previous, high = t;

                for (int i = 0; i < 12; i++)
                {
                    float middle = (low + high) * 0.5f;

                    if (IsBelowSurface(ray.GetPoint(middle)))
                        high = middle;
                    else
                        low = middle;
                }

                cell = _layout.WorldToCell(ray.GetPoint(high));
                return _layout.InBounds(cell);
            }

            cell = default;
            return false;
        }

        private bool IsBelowSurface(Vector3 point) =>
            point.y <= Mathf.Max(_heights.Sample(point.x, point.z), _heights.WaterLevel);
    }
}

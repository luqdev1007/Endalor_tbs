using Endalor.Core.Map;
using UnityEngine;

namespace _Project.Develop.Runtime.App.WorldMap
{
    /// <summary>Точки на верхней грани клеток — куда ставить героя, маркеры и объекты.</summary>
    public sealed class MapSurface
    {
        private readonly MapDefinition _map;
        private readonly MapGridLayout _layout;
        private readonly WorldMapViewConfig _config;

        public MapSurface(MapDefinition map, MapGridLayout layout, WorldMapViewConfig config)
        {
            _map = map;
            _layout = layout;
            _config = config;
        }

        public float TopAt(GridPos cell) => _config.GetLook(_map.GetTerrain(cell)).Height;

        public Vector3 PointOn(GridPos cell, float lift = 0f) => _layout.CellToWorld(cell, TopAt(cell) + lift);
    }
}

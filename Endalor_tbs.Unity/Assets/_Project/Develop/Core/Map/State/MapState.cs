using System.Collections.Generic;

namespace Endalor.Core.Map.State
{
    /// <summary>
    /// Изменяемое состояние карты. Снаружи — только чтение; меняет его MapSession по командам.
    /// </summary>
    public sealed class MapState
    {
        private readonly bool[] _collected;
        private readonly List<GridPos> _route = new List<GridPos>();

        internal MapState(MapDefinition map)
        {
            HeroPosition = map.HeroStart;
            MovePoints = map.Settings.HeroMovePoints;
            Day = 1;
            Fog = new FogOfWar(map.Width, map.Height);
            _collected = new bool[map.Objects.Count];
        }

        public GridPos HeroPosition { get; internal set; }

        public int MovePoints { get; internal set; }

        /// <summary>Номер текущего дня, с единицы.</summary>
        public int Day { get; internal set; }

        public int Gold { get; internal set; }

        /// <summary>Герой идёт по маршруту (View посылает шаги).</summary>
        public bool IsMoving { get; internal set; }

        public FogOfWar Fog { get; }

        /// <summary>Оставшиеся клетки маршрута, без текущей позиции героя.</summary>
        public IReadOnlyList<GridPos> Route => _route;

        public bool IsCollected(int objectId) => _collected[objectId];

        internal void MarkCollected(int objectId) => _collected[objectId] = true;

        internal void SetRoute(IReadOnlyList<GridPos> route)
        {
            _route.Clear();
            _route.AddRange(route);
        }

        internal GridPos TakeNextRouteStep()
        {
            GridPos next = _route[0];
            _route.RemoveAt(0);
            return next;
        }
    }
}

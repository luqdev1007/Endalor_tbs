using System;
using System.Collections.Generic;
using Endalor.Core.Map.State;

namespace Endalor.Core.Map.Pathfinding
{
    /// <summary>
    /// A* по сетке с 8 направлениями. Детерминирован: порядок открытого списка — (f, h, индекс клетки),
    /// соседи перебираются в фиксированном порядке, путь улучшается только при строго меньшей стоимости.
    /// Экземпляр переиспользует буферы; не потокобезопасен.
    /// </summary>
    public sealed class AStarPathfinder
    {
        // Порядок соседей: С, СВ, В, ЮВ, Ю, ЮЗ, З, СЗ (Y растёт вниз).
        private readonly int[] _dx = { 0, 1, 1, 1, 0, -1, -1, -1 };
        private readonly int[] _dy = { -1, -1, 0, 1, 1, 1, 0, -1 };

        private readonly MapDefinition _map;
        private readonly int[] _cost;
        private readonly int[] _parent;
        private readonly bool[] _closed;
        private readonly OpenList _open = new OpenList();

        public AStarPathfinder(MapDefinition map)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _cost = new int[map.CellCount];
            _parent = new int[map.CellCount];
            _closed = new bool[map.CellCount];
        }

        /// <summary>
        /// Путь от start до goal без стартовой клетки или null, если пути нет (или start == goal).
        /// fog == null — проходимы все клетки по местности.
        /// </summary>
        public List<GridPos> FindPath(GridPos start, GridPos goal, FogOfWar fog)
        {
            if (!_map.InBounds(start) || !_map.InBounds(goal) || start == goal)
                return null;

            if (MovementRules.IsBlocked(_map, fog, goal))
                return null;

            Reset();

            int startIndex = _map.IndexOf(start);
            int goalIndex = _map.IndexOf(goal);
            _cost[startIndex] = 0;
            int startH = Heuristic(start, goal);
            _open.Push(new OpenNode(startH, startH, startIndex));

            while (_open.Count > 0)
            {
                OpenNode node = _open.Pop();

                if (_closed[node.Index])
                    continue;

                _closed[node.Index] = true;

                if (node.Index == goalIndex)
                    return BuildPath(startIndex, goalIndex);

                GridPos current = _map.PositionOf(node.Index);
                int currentCost = _cost[node.Index];

                for (int direction = 0; direction < _dx.Length; direction++)
                {
                    var next = new GridPos(current.X + _dx[direction], current.Y + _dy[direction]);

                    if (!_map.InBounds(next))
                        continue;

                    int nextIndex = _map.IndexOf(next);

                    if (_closed[nextIndex])
                        continue;

                    if (!MovementRules.TryGetStepCost(_map, fog, current, next, out int stepCost))
                        continue;

                    int newCost = currentCost + stepCost;

                    if (newCost >= _cost[nextIndex])
                        continue;

                    _cost[nextIndex] = newCost;
                    _parent[nextIndex] = node.Index;
                    int h = Heuristic(next, goal);
                    _open.Push(new OpenNode(newCost + h, h, nextIndex));
                }
            }

            return null;
        }

        /// <summary>Октильная эвристика по самой дешёвой местности — не переоценивает путь.</summary>
        public static int Heuristic(GridPos from, GridPos to)
        {
            int dx = Math.Abs(to.X - from.X);
            int dy = Math.Abs(to.Y - from.Y);
            int diagonal = Math.Min(dx, dy);
            int straight = Math.Max(dx, dy) - diagonal;

            return straight * TerrainRules.MinCost
                   + diagonal * (TerrainRules.MinCost * MovementRules.DiagonalMultiplier / MovementRules.DiagonalDivisor);
        }

        private void Reset()
        {
            for (int i = 0; i < _cost.Length; i++)
            {
                _cost[i] = int.MaxValue;
                _parent[i] = -1;
                _closed[i] = false;
            }

            _open.Clear();
        }

        private List<GridPos> BuildPath(int startIndex, int goalIndex)
        {
            var path = new List<GridPos>();

            for (int index = goalIndex; index != startIndex; index = _parent[index])
                path.Add(_map.PositionOf(index));

            path.Reverse();
            return path;
        }

        private readonly struct OpenNode
        {
            public OpenNode(int f, int h, int index)
            {
                F = f;
                H = h;
                Index = index;
            }

            public int F { get; }

            public int H { get; }

            public int Index { get; }

            /// <summary>Строгий полный порядок: равных узлов не бывает, выбор всегда один.</summary>
            public bool IsBefore(OpenNode other)
            {
                if (F != other.F)
                    return F < other.F;

                if (H != other.H)
                    return H < other.H;

                return Index < other.Index;
            }
        }

        /// <summary>Двоичная куча с минимумом по OpenNode.IsBefore.</summary>
        private sealed class OpenList
        {
            private readonly List<OpenNode> _items = new List<OpenNode>();

            public int Count => _items.Count;

            public void Clear() => _items.Clear();

            public void Push(OpenNode node)
            {
                _items.Add(node);
                int child = _items.Count - 1;

                while (child > 0)
                {
                    int parent = (child - 1) / 2;

                    if (!_items[child].IsBefore(_items[parent]))
                        break;

                    Swap(child, parent);
                    child = parent;
                }
            }

            public OpenNode Pop()
            {
                OpenNode top = _items[0];
                int last = _items.Count - 1;
                _items[0] = _items[last];
                _items.RemoveAt(last);

                int parent = 0;

                while (true)
                {
                    int left = parent * 2 + 1;
                    int right = left + 1;
                    int best = parent;

                    if (left < _items.Count && _items[left].IsBefore(_items[best]))
                        best = left;

                    if (right < _items.Count && _items[right].IsBefore(_items[best]))
                        best = right;

                    if (best == parent)
                        break;

                    Swap(parent, best);
                    parent = best;
                }

                return top;
            }

            private void Swap(int a, int b)
            {
                OpenNode temp = _items[a];
                _items[a] = _items[b];
                _items[b] = temp;
            }
        }
    }
}

using System;
using Endalor.Core.Map.State;

namespace Endalor.Core.Map.Pathfinding
{
    /// <summary>
    /// Правила одного шага: 8 направлений, цена — стоимость клетки назначения,
    /// по диагонали ×141/100 (целочисленное деление вниз). Диагональ между двумя
    /// заблокированными клетками запрещена (нельзя «срезать» угол).
    /// </summary>
    public static class MovementRules
    {
        public const int DiagonalMultiplier = 141;
        public const int DiagonalDivisor = 100;

        public static int MaxStepCost => GetStepCost(TerrainType.Rough, true);

        public static int GetStepCost(TerrainType destination, bool diagonal)
        {
            int cost = TerrainRules.GetCost(destination);
            return diagonal ? cost * DiagonalMultiplier / DiagonalDivisor : cost;
        }

        /// <summary>
        /// Можно ли шагнуть из from в соседнюю клетку to и сколько это стоит.
        /// fog == null — туман не учитывается. Неисследованная клетка считается заблокированной,
        /// в том числе для правила среза угла: путь не выдаёт, что скрыто в тумане.
        /// </summary>
        public static bool TryGetStepCost(MapDefinition map, FogOfWar fog, GridPos from, GridPos to, out int cost)
        {
            cost = 0;
            int dx = to.X - from.X;
            int dy = to.Y - from.Y;

            if ((dx == 0 && dy == 0) || Math.Abs(dx) > 1 || Math.Abs(dy) > 1)
                return false;

            if (!map.InBounds(from) || !map.InBounds(to) || IsBlocked(map, fog, to))
                return false;

            bool diagonal = dx != 0 && dy != 0;

            if (diagonal
                && IsBlocked(map, fog, new GridPos(from.X + dx, from.Y))
                && IsBlocked(map, fog, new GridPos(from.X, from.Y + dy)))
                return false;

            cost = GetStepCost(map.GetTerrain(to), diagonal);
            return true;
        }

        public static bool IsBlocked(MapDefinition map, FogOfWar fog, GridPos position) =>
            !map.InBounds(position)
            || !TerrainRules.IsPassable(map.GetTerrain(position))
            || (fog != null && !fog.IsExplored(position));
    }
}

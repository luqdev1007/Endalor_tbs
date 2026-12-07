using System;

namespace Endalor.Core.Map
{
    /// <summary>Стоимость и проходимость местности. Стоимость — за вход в клетку по прямой.</summary>
    public static class TerrainRules
    {
        public const int GrassCost = 100;
        public const int RoadCost = 75;
        public const int RoughCost = 150;

        /// <summary>Самая дешёвая проходимая местность — нужна для допустимой эвристики A*.</summary>
        public const int MinCost = RoadCost;

        /// <summary>Самая дорогая проходимая местность.</summary>
        public const int MaxCost = RoughCost;

        public static bool IsPassable(TerrainType terrain) =>
            terrain == TerrainType.Grass || terrain == TerrainType.Road || terrain == TerrainType.Rough;

        public static int GetCost(TerrainType terrain)
        {
            switch (terrain)
            {
                case TerrainType.Grass: return GrassCost;
                case TerrainType.Road: return RoadCost;
                case TerrainType.Rough: return RoughCost;
                default: throw new ArgumentException($"Местность {terrain} непроходима, у неё нет стоимости.", nameof(terrain));
            }
        }
    }
}

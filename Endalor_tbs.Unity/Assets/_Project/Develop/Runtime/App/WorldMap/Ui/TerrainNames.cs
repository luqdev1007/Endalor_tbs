using Endalor.Core.Map;

namespace _Project.Develop.Runtime.App.WorldMap.Ui
{
    /// <summary>Временно: технические подписи без локализации (refactor_notes, «Подписи без локализации»).</summary>
    public static class TerrainNames
    {
        public static string Of(TerrainType terrain)
        {
            switch (terrain)
            {
                case TerrainType.Grass: return "Трава";
                case TerrainType.Road: return "Дорога";
                case TerrainType.Rough: return "Пересечённая местность";
                case TerrainType.Forest: return "Лес";
                case TerrainType.Water: return "Вода";
                case TerrainType.Rock: return "Скалы";
                default: return terrain.ToString();
            }
        }

        public static string Of(MapObjectType type) => type == MapObjectType.Gold ? "Золото" : type.ToString();
    }
}

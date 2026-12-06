namespace Endalor.Core.Map
{
    /// <summary>Подбираемый объект карты. Id — порядковый номер при чтении карты (строка за строкой).</summary>
    public sealed class MapObject
    {
        public MapObject(int id, MapObjectType type, GridPos position, int amount)
        {
            Id = id;
            Type = type;
            Position = position;
            Amount = amount;
        }

        public int Id { get; }

        public MapObjectType Type { get; }

        public GridPos Position { get; }

        public int Amount { get; }
    }
}

using System;
using System.Collections.Generic;

namespace Endalor.Core.Map
{
    /// <summary>Неизменяемое описание карты: сетка местности, старт героя, объекты, параметры.</summary>
    public sealed class MapDefinition
    {
        private readonly TerrainType[] _terrain;
        private readonly int[] _objectIdAtCell;
        private readonly MapObject[] _objects;

        public MapDefinition(
            int width,
            int height,
            TerrainType[] terrain,
            GridPos heroStart,
            IReadOnlyList<MapObject> objects,
            MapSettings settings)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "Размер карты должен быть положительным.");

            if (terrain == null || terrain.Length != width * height)
                throw new ArgumentException("Число клеток не совпадает с размером карты.", nameof(terrain));

            Width = width;
            Height = height;
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _terrain = (TerrainType[])terrain.Clone();

            if (!InBounds(heroStart) || !TerrainRules.IsPassable(GetTerrain(heroStart)))
                throw new ArgumentException("Старт героя вне карты или на непроходимой клетке.", nameof(heroStart));

            HeroStart = heroStart;

            _objectIdAtCell = new int[width * height];

            for (int i = 0; i < _objectIdAtCell.Length; i++)
                _objectIdAtCell[i] = -1;

            _objects = new MapObject[objects.Count];

            for (int i = 0; i < objects.Count; i++)
            {
                MapObject mapObject = objects[i];

                if (mapObject.Id != i)
                    throw new ArgumentException("Id объектов должны идти по порядку с нуля.", nameof(objects));

                _objects[i] = mapObject;
                _objectIdAtCell[IndexOf(mapObject.Position)] = i;
            }
        }

        public int Width { get; }

        public int Height { get; }

        public int CellCount => Width * Height;

        public GridPos HeroStart { get; }

        public IReadOnlyList<MapObject> Objects => _objects;

        public MapSettings Settings { get; }

        public bool InBounds(GridPos position) =>
            position.X >= 0 && position.Y >= 0 && position.X < Width && position.Y < Height;

        public int IndexOf(GridPos position) => position.Y * Width + position.X;

        public GridPos PositionOf(int index) => new GridPos(index % Width, index / Width);

        public TerrainType GetTerrain(GridPos position) => _terrain[IndexOf(position)];

        /// <summary>Id объекта в клетке или -1. Не учитывает, собран ли объект.</summary>
        public int GetObjectIdAt(GridPos position) => InBounds(position) ? _objectIdAtCell[IndexOf(position)] : -1;
    }
}

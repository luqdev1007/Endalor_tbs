using System;
using System.Collections.Generic;

namespace Endalor.Core.Map.State
{
    /// <summary>Исследованные клетки. Открытая клетка больше не закрывается.</summary>
    public sealed class FogOfWar
    {
        private readonly bool[] _explored;

        public FogOfWar(int width, int height)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException(nameof(width));

            Width = width;
            Height = height;
            _explored = new bool[width * height];
        }

        public int Width { get; }

        public int Height { get; }

        public int ExploredCount { get; private set; }

        public bool IsExplored(GridPos position) =>
            position.X >= 0 && position.Y >= 0 && position.X < Width && position.Y < Height
            && _explored[position.Y * Width + position.X];

        public bool IsExplored(int index) => _explored[index];

        /// <summary>
        /// Открывает круг dx² + dy² ≤ r² вокруг центра. Возвращает только новые клетки, строка за строкой.
        /// </summary>
        internal List<GridPos> Reveal(GridPos center, int radius)
        {
            var revealed = new List<GridPos>();
            int radiusSquared = radius * radius;

            for (int y = Math.Max(0, center.Y - radius); y <= Math.Min(Height - 1, center.Y + radius); y++)
            {
                for (int x = Math.Max(0, center.X - radius); x <= Math.Min(Width - 1, center.X + radius); x++)
                {
                    int dx = x - center.X;
                    int dy = y - center.Y;
                    int index = y * Width + x;

                    if (dx * dx + dy * dy > radiusSquared || _explored[index])
                        continue;

                    _explored[index] = true;
                    ExploredCount++;
                    revealed.Add(new GridPos(x, y));
                }
            }

            return revealed;
        }

        internal void RevealAll()
        {
            for (int i = 0; i < _explored.Length; i++)
                _explored[i] = true;

            ExploredCount = _explored.Length;
        }
    }
}

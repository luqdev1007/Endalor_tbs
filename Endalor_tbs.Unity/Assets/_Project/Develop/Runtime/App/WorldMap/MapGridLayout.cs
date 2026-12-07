using Endalor.Core.Map;
using UnityEngine;

namespace _Project.Develop.Runtime.App.WorldMap
{
    /// <summary>
    /// Связь клеток Core и мира Unity. Клетка = 1×1 по XZ. Строка 0 файла карты — север (дальний край, большой Z),
    /// чтобы карта на экране выглядела как в текстовом файле.
    /// </summary>
    public sealed class MapGridLayout
    {
        public MapGridLayout(MapDefinition map)
        {
            Width = map.Width;
            Height = map.Height;
        }

        public int Width { get; }

        public int Height { get; }

        public Vector3 Center => new Vector3(Width * 0.5f, 0f, Height * 0.5f);

        public Vector3 CellToWorld(GridPos cell, float y = 0f) =>
            new Vector3(cell.X + 0.5f, y, Height - 1 - cell.Y + 0.5f);

        public GridPos WorldToCell(Vector3 world) =>
            new GridPos(Mathf.FloorToInt(world.x), Height - 1 - Mathf.FloorToInt(world.z));

        public bool InBounds(GridPos cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < Width && cell.Y < Height;

        /// <summary>Клетка под лучом из камеры: пересечение с плоскостью y = 0, без коллайдеров.</summary>
        public bool TryRaycastCell(Ray ray, out GridPos cell)
        {
            var ground = new Plane(Vector3.up, Vector3.zero);

            if (ground.Raycast(ray, out float distance))
            {
                cell = WorldToCell(ray.GetPoint(distance));
                return InBounds(cell);
            }

            cell = default;
            return false;
        }
    }
}

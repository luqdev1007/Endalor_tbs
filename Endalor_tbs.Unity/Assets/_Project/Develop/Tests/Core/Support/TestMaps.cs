using System.Text;
using Endalor.Core.Map;

namespace Endalor.Core.Tests.Support
{
    /// <summary>
    /// Сборка маленьких карт для тестов: заголовок формируется автоматически из строк сетки.
    /// </summary>
    internal static class TestMaps
    {
        public const int DefaultMovePoints = 1500;
        public const int DefaultSight = 100;
        public const int DefaultGold = 500;

        public static string Text(int movePoints, int sight, int gold, params string[] rows)
        {
            var builder = new StringBuilder();
            builder.Append("format: 1\n");
            builder.Append("size: ").Append(rows[0].Length).Append('x').Append(rows.Length).Append('\n');
            builder.Append("hero.movePoints: ").Append(movePoints).Append('\n');
            builder.Append("hero.sight: ").Append(sight).Append('\n');
            builder.Append("gold.amount: ").Append(gold).Append('\n');
            builder.Append("---\n");

            foreach (string row in rows)
                builder.Append(row).Append('\n');

            return builder.ToString();
        }

        /// <summary>Карта с обзором на всю карту: туман не мешает тестам движения.</summary>
        public static MapDefinition Parse(params string[] rows) =>
            MapParser.Parse(Text(DefaultMovePoints, DefaultSight, DefaultGold, rows));

        public static MapDefinition Parse(int movePoints, int sight, int gold, params string[] rows) =>
            MapParser.Parse(Text(movePoints, sight, gold, rows));

        public static string Grass(int width, int height, int heroX = 0, int heroY = 0)
        {
            var builder = new StringBuilder();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                    builder.Append(x == heroX && y == heroY ? 'H' : '.');

                if (y < height - 1)
                    builder.Append('\n');
            }

            return builder.ToString();
        }

        public static string[] GrassRows(int width, int height, int heroX = 0, int heroY = 0) =>
            Grass(width, height, heroX, heroY).Split('\n');
    }
}

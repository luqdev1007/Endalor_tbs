using System;
using System.Collections.Generic;
using System.Globalization;
using Endalor.Core.Map.Pathfinding;

namespace Endalor.Core.Map
{
    /// <summary>
    /// Чтение карты из текста. Формат описан в Endalor_tbs.Docs/world_map.md:
    /// заголовок «ключ: значение», строка «---», затем Height строк по Width символов.
    /// </summary>
    public static class MapParser
    {
        public const int SupportedFormat = 1;
        public const int MaxSize = 256;
        public const string Separator = "---";

        private const string KeyFormat = "format";
        private const string KeySize = "size";
        private const string KeyMovePoints = "hero.movePoints";
        private const string KeySight = "hero.sight";
        private const string KeyGold = "gold.amount";

        private static readonly string KnownKeysList =
            string.Join(", ", KeyFormat, KeySize, KeyMovePoints, KeySight, KeyGold);

        public static MapDefinition Parse(string text)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));

            if (text.Length > 0 && text[0] == '﻿')
                text = text.Substring(1);

            if (string.IsNullOrWhiteSpace(text))
                throw new MapFormatException("файл карты пуст.");

            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            var header = ReadHeader(lines, out int separatorIndex);

            int format = RequirePositiveInt(header, KeyFormat);
            if (format != SupportedFormat)
                throw new MapFormatException(
                    $"неподдерживаемая версия формата {format}, ожидается {SupportedFormat}.", header[KeyFormat].Line);

            (int width, int height) = ReadSize(header);
            MapSettings settings = ReadSettings(header);

            return ReadGrid(lines, separatorIndex, width, height, settings);
        }

        private static Dictionary<string, HeaderValue> ReadHeader(string[] lines, out int separatorIndex)
        {
            // Словарь только для поиска по ключу: порядок обхода на результат не влияет.
            var header = new Dictionary<string, HeaderValue>(StringComparer.Ordinal);
            separatorIndex = -1;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                int lineNumber = i + 1;

                if (line == Separator)
                {
                    separatorIndex = i;
                    break;
                }

                if (line.Length == 0 || line[0] == '#')
                    continue;

                int colon = line.IndexOf(':');

                if (colon <= 0)
                    throw new MapFormatException($"в заголовке ожидается «ключ: значение», найдено «{line}».", lineNumber);

                string key = line.Substring(0, colon).Trim();
                string value = line.Substring(colon + 1).Trim();

                if (!IsKnownKey(key))
                    throw new MapFormatException($"неизвестный ключ «{key}». Допустимые: {KnownKeysList}.", lineNumber);

                if (header.ContainsKey(key))
                    throw new MapFormatException($"ключ «{key}» указан повторно.", lineNumber);

                header.Add(key, new HeaderValue(value, lineNumber));
            }

            if (separatorIndex < 0)
                throw new MapFormatException($"не найден разделитель «{Separator}» между заголовком и картой.");

            return header;
        }

        private static (int Width, int Height) ReadSize(Dictionary<string, HeaderValue> header)
        {
            HeaderValue size = Require(header, KeySize);
            string[] parts = size.Value.Split('x', 'X', '×');

            if (parts.Length != 2
                || !TryParseInt(parts[0].Trim(), out int width)
                || !TryParseInt(parts[1].Trim(), out int height))
                throw new MapFormatException(
                    $"«{KeySize}» должен быть в виде ШИРИНАxВЫСОТА (например 72x72), найдено «{size.Value}».", size.Line);

            if (width < 1 || height < 1 || width > MaxSize || height > MaxSize)
                throw new MapFormatException(
                    $"«{KeySize}»: ширина и высота должны быть от 1 до {MaxSize}, найдено {width}x{height}.", size.Line);

            return (width, height);
        }

        private static MapSettings ReadSettings(Dictionary<string, HeaderValue> header)
        {
            int movePoints = RequirePositiveInt(header, KeyMovePoints);
            int sight = RequirePositiveInt(header, KeySight);
            int gold = RequirePositiveInt(header, KeyGold);

            int maxStep = MovementRules.MaxStepCost;
            if (movePoints < maxStep)
                throw new MapFormatException(
                    $"«{KeyMovePoints}» ({movePoints}) меньше самого дорогого шага ({maxStep}): герой может застрять.",
                    header[KeyMovePoints].Line);

            return new MapSettings(movePoints, sight, gold);
        }

        private static MapDefinition ReadGrid(string[] lines, int separatorIndex, int width, int height, MapSettings settings)
        {
            int first = separatorIndex + 1;
            int last = lines.Length - 1;

            // Пустые строки в конце файла не считаются строками карты.
            while (last >= first && lines[last].Length == 0)
                last--;

            int rowCount = last - first + 1;
            if (rowCount != height)
                throw new MapFormatException($"Ожидалось {height} строк карты (size: {width}x{height}), найдено {rowCount}.");

            var terrain = new TerrainType[width * height];
            var objects = new List<MapObject>();
            GridPos? heroStart = null;

            for (int y = 0; y < height; y++)
            {
                string row = lines[first + y];
                int lineNumber = first + y + 1;

                if (row.Length != width)
                    throw new MapFormatException(
                        $"в строке карты {y + 1} ожидалось {width} символов, найдено {row.Length}.", lineNumber);

                for (int x = 0; x < width; x++)
                {
                    char symbol = row[x];
                    var position = new GridPos(x, y);
                    int column = x + 1;

                    switch (symbol)
                    {
                        case 'H':
                            if (heroStart.HasValue)
                                throw new MapFormatException(
                                    $"старт героя «H» указан повторно (первый — строка {first + heroStart.Value.Y + 1}, колонка {heroStart.Value.X + 1}).",
                                    lineNumber, column);

                            heroStart = position;
                            terrain[y * width + x] = TerrainType.Grass;
                            break;

                        case '$':
                            objects.Add(new MapObject(objects.Count, MapObjectType.Gold, position, settings.GoldPileAmount));
                            terrain[y * width + x] = TerrainType.Grass;
                            break;

                        default:
                            if (!TryGetTerrain(symbol, out TerrainType type))
                                throw new MapFormatException(
                                    $"неизвестный символ '{symbol}' (U+{(int)symbol:X4}). Допустимые: . = , # ~ ^ $ H.",
                                    lineNumber, column);

                            terrain[y * width + x] = type;
                            break;
                    }
                }
            }

            if (!heroStart.HasValue)
                throw new MapFormatException("на карте нет старта героя «H».");

            return new MapDefinition(width, height, terrain, heroStart.Value, objects, settings);
        }

        public static bool TryGetTerrain(char symbol, out TerrainType terrain)
        {
            switch (symbol)
            {
                case '.': terrain = TerrainType.Grass; return true;
                case '=': terrain = TerrainType.Road; return true;
                case ',': terrain = TerrainType.Rough; return true;
                case '#': terrain = TerrainType.Forest; return true;
                case '~': terrain = TerrainType.Water; return true;
                case '^': terrain = TerrainType.Rock; return true;
                default: terrain = TerrainType.Grass; return false;
            }
        }

        private static bool IsKnownKey(string key) =>
            key == KeyFormat || key == KeySize || key == KeyMovePoints || key == KeySight || key == KeyGold;

        private static HeaderValue Require(Dictionary<string, HeaderValue> header, string key)
        {
            if (!header.TryGetValue(key, out HeaderValue value))
                throw new MapFormatException($"не указан ключ «{key}».");

            return value;
        }

        private static int RequirePositiveInt(Dictionary<string, HeaderValue> header, string key)
        {
            HeaderValue value = Require(header, key);

            if (!TryParseInt(value.Value, out int number))
                throw new MapFormatException(
                    $"значение «{key}» должно быть целым числом, найдено «{value.Value}».", value.Line);

            if (number <= 0)
                throw new MapFormatException($"значение «{key}» должно быть больше нуля, найдено {number}.", value.Line);

            return number;
        }

        private static bool TryParseInt(string text, out int value) =>
            int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

        private readonly struct HeaderValue
        {
            public HeaderValue(string value, int line)
            {
                Value = value;
                Line = line;
            }

            public string Value { get; }

            public int Line { get; }
        }
    }
}

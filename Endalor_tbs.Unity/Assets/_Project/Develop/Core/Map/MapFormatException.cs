using System;

namespace Endalor.Core.Map
{
    /// <summary>Ошибка в тексте карты. Line/Column — с единицы; 0 — позиция не применима.</summary>
    public sealed class MapFormatException : FormatException
    {
        public MapFormatException(string reason, int line = 0, int column = 0)
            : base(BuildMessage(reason, line, column))
        {
            Reason = reason;
            Line = line;
            Column = column;
        }

        public string Reason { get; }

        public int Line { get; }

        public int Column { get; }

        private static string BuildMessage(string reason, int line, int column)
        {
            if (line <= 0)
                return $"Ошибка в карте: {reason}";

            return column <= 0
                ? $"Ошибка в карте (строка {line}): {reason}"
                : $"Ошибка в карте (строка {line}, колонка {column}): {reason}";
        }
    }
}

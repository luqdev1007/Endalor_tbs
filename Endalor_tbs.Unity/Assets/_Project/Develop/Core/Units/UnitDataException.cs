using System;

namespace Endalor.Core.Units
{
    /// <summary>Ошибка в данных юнитов. Line/Column — позиция в JSON (0, если неизвестна).</summary>
    public sealed class UnitDataException : Exception
    {
        public UnitDataException(string reason, int line = 0, int column = 0)
            : base(line > 0 ? $"Ошибка в данных юнитов (строка {line}, колонка {column}): {reason}." : $"Ошибка в данных юнитов: {reason}.")
        {
            Reason = reason;
            Line = line;
            Column = column;
        }

        public string Reason { get; }

        public int Line { get; }

        public int Column { get; }
    }
}

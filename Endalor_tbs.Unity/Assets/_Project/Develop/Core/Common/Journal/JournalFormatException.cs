using System;

namespace Endalor.Core.Common.Journal
{
    /// <summary>Ошибка в файле журнала. Line/Column — позиция в JSON (0, если неизвестна).</summary>
    public sealed class JournalFormatException : Exception
    {
        public JournalFormatException(string reason, int line = 0, int column = 0)
            : base(line > 0 ? $"Ошибка в журнале (строка {line}, колонка {column}): {reason}." : $"Ошибка в журнале: {reason}.")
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

using System;
using System.Collections.Generic;

namespace Endalor.Core.Common.Journal
{
    /// <summary>
    /// Журнал для сохранения и воспроизведения: seed RNG и принятые команды по порядку.
    /// Одинаковые начальные данные + seed + команды → одинаковый результат (правило 4).
    /// </summary>
    public sealed class CommandJournal
    {
        public CommandJournal(ulong seed, IReadOnlyList<ICommand> commands)
        {
            if (commands == null)
                throw new ArgumentNullException(nameof(commands));

            Seed = seed;
            Commands = new List<ICommand>(commands);
        }

        public ulong Seed { get; }

        public IReadOnlyList<ICommand> Commands { get; }
    }
}

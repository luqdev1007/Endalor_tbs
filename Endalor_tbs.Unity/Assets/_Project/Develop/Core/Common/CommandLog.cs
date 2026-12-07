using System;
using System.Collections.Generic;

namespace Endalor.Core.Common
{
    /// <summary>
    /// Журнал принятых команд в порядке выполнения. Пока живёт только в памяти сессии.
    /// </summary>
    public sealed class CommandLog
    {
        private readonly List<ICommand> _commands = new List<ICommand>();

        public IReadOnlyList<ICommand> Commands => _commands;

        public int Count => _commands.Count;

        public void Add(ICommand command)
        {
            if (command == null)
                throw new ArgumentNullException(nameof(command));

            _commands.Add(command);
        }
    }
}

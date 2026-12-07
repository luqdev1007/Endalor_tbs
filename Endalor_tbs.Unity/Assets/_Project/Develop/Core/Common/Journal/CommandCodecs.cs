using System;
using System.Collections.Generic;
using Endalor.Core.Common.Json;
using Newtonsoft.Json.Linq;

namespace Endalor.Core.Common.Journal
{
    /// <summary>
    /// Таблица «тип команды ↔ имя в журнале». Имя — часть формата файла: не переименовывать
    /// (переименование C#-класса журналы не ломает). Без TypeNameHandling — только явно зарегистрированные типы.
    /// </summary>
    public sealed class CommandCodecs
    {
        private readonly Dictionary<Type, Codec> _byType = new Dictionary<Type, Codec>();
        private readonly Dictionary<string, Codec> _byName = new Dictionary<string, Codec>(StringComparer.Ordinal);

        internal delegate ICommand ReadFields(JObject fields, string path, StrictJson json);

        internal void Add<TCommand>(string name, Action<TCommand, JObject> write, Func<JObject, string, StrictJson, TCommand> read,
            params string[] fieldNames)
            where TCommand : ICommand
        {
            if (_byName.ContainsKey(name) || _byType.ContainsKey(typeof(TCommand)))
                throw new InvalidOperationException($"Команда {name} / {typeof(TCommand).Name} уже зарегистрирована.");

            var codec = new Codec(name, fieldNames, (command, target) => write((TCommand)command, target),
                (fields, path, json) => read(fields, path, json));
            _byType.Add(typeof(TCommand), codec);
            _byName.Add(name, codec);
        }

        internal Codec ForCommand(ICommand command)
        {
            if (!_byType.TryGetValue(command.GetType(), out Codec codec))
                throw new InvalidOperationException($"Команда {command.GetType().Name} не зарегистрирована для журнала.");

            return codec;
        }

        internal bool TryGetByName(string name, out Codec codec) => _byName.TryGetValue(name, out codec);

        internal sealed class Codec
        {
            private readonly Action<ICommand, JObject> _write;
            private readonly ReadFields _read;

            public Codec(string name, string[] fieldNames, Action<ICommand, JObject> write, ReadFields read)
            {
                Name = name;
                FieldNames = fieldNames;
                _write = write;
                _read = read;
            }

            public string Name { get; }

            public string[] FieldNames { get; }

            public void Write(ICommand command, JObject target) => _write(command, target);

            public ICommand Read(JObject fields, string path, StrictJson json) => _read(fields, path, json);
        }
    }
}

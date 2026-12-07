using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Endalor.Core.Common.Json;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Endalor.Core.Common.Journal
{
    /// <summary>
    /// Журнал ↔ текст JSON. Одна команда — одна строка (читаемые диффы). Seed — строкой: ulong не влезает в long.
    /// Файлы пишет вызывающий (Core про диски не знает).
    /// </summary>
    public sealed class CommandJournalSerializer
    {
        public const int SupportedFormat = 1;

        private static readonly StrictJson Json =
            new StrictJson((reason, line, column) => new JournalFormatException(reason, line, column));

        private readonly CommandCodecs _codecs;

        public CommandJournalSerializer(CommandCodecs codecs)
        {
            _codecs = codecs ?? throw new ArgumentNullException(nameof(codecs));
        }

        public string Serialize(CommandJournal journal)
        {
            if (journal == null)
                throw new ArgumentNullException(nameof(journal));

            var text = new StringBuilder();
            text.Append("{\n");
            text.Append("  \"format\": ").Append(SupportedFormat.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            text.Append("  \"seed\": \"").Append(journal.Seed.ToString(CultureInfo.InvariantCulture)).Append("\",\n");
            text.Append("  \"commands\": [");

            IReadOnlyList<ICommand> commands = journal.Commands;

            for (int i = 0; i < commands.Count; i++)
            {
                CommandCodecs.Codec codec = _codecs.ForCommand(commands[i]);
                var item = new JObject { ["type"] = codec.Name };
                codec.Write(commands[i], item);

                text.Append(i == 0 ? "\n" : ",\n");
                text.Append("    ").Append(item.ToString(Formatting.None));
            }

            text.Append(commands.Count == 0 ? "]\n" : "\n  ]\n");
            text.Append("}\n");
            return text.ToString();
        }

        public CommandJournal Deserialize(string text)
        {
            JObject root = Json.ParseObject(text);
            Json.AllowOnly(root, "файл", "format", "seed", "commands");
            Json.RequireInt(root, "файл", "format", SupportedFormat, SupportedFormat);
            ulong seed = ReadSeed(root);
            JArray array = Json.RequireArray(root, "файл", "commands");

            var commands = new List<ICommand>(array.Count);

            for (int i = 0; i < array.Count; i++)
            {
                string path = $"commands[{i}]";
                JObject item = Json.AsObject(array[i], path);
                string name = Json.RequireString(item, path, "type");

                if (!_codecs.TryGetByName(name, out CommandCodecs.Codec codec))
                    throw Json.Fail($"{path}: неизвестная команда \"{name}\"", item["type"]);

                var allowed = new string[codec.FieldNames.Length + 1];
                allowed[0] = "type";
                Array.Copy(codec.FieldNames, 0, allowed, 1, codec.FieldNames.Length);
                Json.AllowOnly(item, path, allowed);

                commands.Add(codec.Read(item, path, Json));
            }

            return new CommandJournal(seed, commands);
        }

        private static ulong ReadSeed(JObject root)
        {
            JToken token = Json.Require(root, "файл", "seed");

            if (token.Type != JTokenType.String
                || !ulong.TryParse((string)token, NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed))
                throw Json.Fail("файл.seed: ожидается строка с целым числом от 0 до 18446744073709551615", token);

            return seed;
        }
    }
}

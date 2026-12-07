using System;
using System.IO;
using System.Linq;
using Endalor.Core.Common;
using Endalor.Core.Common.Journal;
using Endalor.Core.Map;
using Endalor.Core.Map.Commands;
using Endalor.Core.Tests.Support;
using NUnit.Framework;

namespace Endalor.Core.Tests.Journal
{
    public sealed class CommandJournalTests
    {
        private static readonly string[] Rows =
        {
            "H..$.....",
            ".##.,,,..",
            "..~~=~~..",
            "...$....$",
        };

        private static MapSession NewSession() =>
            new MapSession(TestMaps.Parse(300, 3, 250, Rows), new RecordingEventBus());

        private static CommandJournalSerializer Serializer() => new CommandJournalSerializer(MapCommandCodecs.Create());

        [Test]
        public void JournalOfTenCommands_WrittenToFileAndReplayed_GivesIdenticalState()
        {
            // Критерий P0: журнал из 10+ команд → файл → чтение → воспроизведение → то же состояние.
            MapSession original = NewSession();
            original.Execute(new MoveHeroCommand(new GridPos(3, 0)));
            original.Execute(new HeroStepCommand());
            original.Execute(new StopHeroCommand());
            original.Execute(new ResumeHeroCommand());
            original.Execute(new HeroStepCommand());
            original.Execute(new HeroStepCommand());   // золото
            original.Execute(new EndDayCommand());
            original.Execute(new MoveHeroCommand(new GridPos(4, 2)));
            original.Execute(new HeroStepCommand());
            original.Execute(new HeroStepCommand());
            original.Execute(new EndDayCommand());
            original.Execute(new ResumeHeroCommand());
            original.Execute(new HeroStepCommand());

            Assert.That(original.Commands.Count, Is.GreaterThanOrEqualTo(10));
            Assert.That(original.State.Gold, Is.EqualTo(250), "сценарий подбирает золото");

            string path = Path.Combine(Path.GetTempPath(), "endalor_journal_test.json");

            try
            {
                File.WriteAllText(path, Serializer().Serialize(new CommandJournal(20261207UL, original.Commands)));
                CommandJournal loaded = Serializer().Deserialize(File.ReadAllText(path));

                Assert.That(loaded.Seed, Is.EqualTo(20261207UL));
                Assert.That(loaded.Commands.Select(c => c.ToString()), Is.EqualTo(original.Commands.Select(c => c.ToString())));

                MapSession replayed = NewSession();
                foreach (ICommand command in loaded.Commands)
                    Assert.That(replayed.Execute(command).IsSuccess, Is.True, $"команда {command} при воспроизведении");

                StateAssert.AreEqual(original, replayed);
            }
            finally
            {
                File.Delete(path);
            }
        }

        private const string Golden =
            "{\n" +
            "  \"format\": 1,\n" +
            "  \"seed\": \"18446744073709551615\",\n" +
            "  \"commands\": [\n" +
            "    {\"type\":\"MoveHero\",\"x\":3,\"y\":-1},\n" +
            "    {\"type\":\"HeroStep\"},\n" +
            "    {\"type\":\"StopHero\"},\n" +
            "    {\"type\":\"ResumeHero\"},\n" +
            "    {\"type\":\"EndDay\"}\n" +
            "  ]\n" +
            "}\n";

        private static ICommand[] GoldenCommands() => new ICommand[]
        {
            new MoveHeroCommand(new GridPos(3, -1)),
            new HeroStepCommand(),
            new StopHeroCommand(),
            new ResumeHeroCommand(),
            new EndDayCommand(),
        };

        [Test]
        public void Serialize_IsStableText()
        {
            // Падение теста = формат журнала изменился: поднять "format" и добавить чтение старой версии.
            string text = Serializer().Serialize(new CommandJournal(ulong.MaxValue, GoldenCommands()));

            Assert.That(text, Is.EqualTo(Golden));
        }

        [Test]
        public void Deserialize_Golden_RestoresAllCommandTypes()
        {
            CommandJournal journal = Serializer().Deserialize(Golden);

            Assert.That(journal.Seed, Is.EqualTo(ulong.MaxValue));
            Assert.That(journal.Commands.Select(c => c.ToString()), Is.EqualTo(GoldenCommands().Select(c => c.ToString())));
            Assert.That(((MoveHeroCommand)journal.Commands[0]).Target, Is.EqualTo(new GridPos(3, -1)));
        }

        [Test]
        public void Deserialize_EmptyJournal_Works()
        {
            CommandJournal journal = Serializer().Deserialize("{ \"format\": 1, \"seed\": \"0\", \"commands\": [] }");

            Assert.That(journal.Commands, Is.Empty);
        }

        [TestCase("{ \"format\": 1, \"seed\": \"0\", \"commands\": [ {\"type\":\"HeroStep\"}, {\"type\":\"Fly\"} ] }", "commands[1]")]
        [TestCase("{ \"format\": 1, \"seed\": \"0\", \"commands\": [ {\"type\":\"Fly\"} ] }", "Fly")]
        [TestCase("{ \"format\": 1, \"seed\": \"0\", \"commands\": [ {\"type\":\"MoveHero\",\"x\":3} ] }", "y")]
        [TestCase("{ \"format\": 1, \"seed\": \"0\", \"commands\": [ {\"type\":\"HeroStep\",\"x\":3} ] }", "x")]
        [TestCase("{ \"format\": 1, \"seed\": \"0\", \"commands\": [ {\"x\":3} ] }", "type")]
        [TestCase("{ \"format\": 1, \"seed\": \"-5\", \"commands\": [] }", "seed")]
        [TestCase("{ \"format\": 1, \"seed\": 5, \"commands\": [] }", "seed")]
        [TestCase("{ \"format\": 9, \"seed\": \"0\", \"commands\": [] }", "format")]
        [TestCase("{ \"format\": 1, \"seed\": \"0\" }", "commands")]
        public void Deserialize_InvalidJournal_ThrowsWithLocation(string text, string expected)
        {
            var error = Assert.Throws<JournalFormatException>(() => Serializer().Deserialize(text));

            Assert.That(error.Message, Does.Contain(expected));
        }

        [Test]
        public void Serialize_UnregisteredCommand_Throws()
        {
            var journal = new CommandJournal(0UL, new ICommand[] { new UnknownCommand() });

            Assert.Throws<InvalidOperationException>(() => Serializer().Serialize(journal));
        }

        private sealed class UnknownCommand : ICommand
        {
        }
    }
}

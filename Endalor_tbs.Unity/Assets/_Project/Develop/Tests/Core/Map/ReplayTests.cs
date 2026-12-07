using System.Linq;
using Endalor.Core.Common;
using Endalor.Core.Map;
using Endalor.Core.Map.Commands;
using Endalor.Core.Tests.Support;
using NUnit.Framework;

namespace Endalor.Core.Tests.Map
{
    public sealed class ReplayTests
    {
        private static readonly string[] Rows =
        {
            "H..$.....",
            ".##.,,,..",
            "..~~=~~..",
            "...$....$",
        };

        [Test]
        public void ReplayingCommandLog_OnNewSession_GivesSameState()
        {
            MapDefinition map = TestMaps.Parse(300, 3, 250, Rows);
            var original = new MapSession(map, new RecordingEventBus());

            Play(original, new MoveHeroCommand(new GridPos(3, 0)), 5);   // день 1: золото
            original.Execute(new EndDayCommand());
            Play(original, new MoveHeroCommand(new GridPos(4, 2)), 10);  // день 2: на мост
            original.Execute(new EndDayCommand());
            Play(original, new MoveHeroCommand(new GridPos(2, 3)), 1);   // день 3: шаг на золото и остановка
            original.Execute(new StopHeroCommand());
            original.Execute(new EndDayCommand());
            Play(original, new MoveHeroCommand(new GridPos(6, 3)), 10);  // день 4: ровно на весь запас

            Assert.That(original.State.Gold, Is.EqualTo(500), "сценарий собирает две кучки");
            Assert.That(original.State.Day, Is.EqualTo(4));

            var replayBus = new RecordingEventBus();
            var replayed = new MapSession(MapParser.Parse(TestMaps.Text(300, 3, 250, Rows)), replayBus);

            foreach (ICommand command in original.Commands)
                Assert.That(replayed.Execute(command).IsSuccess, Is.True, $"команда {command} при воспроизведении");

            StateAssert.AreEqual(original, replayed);
            Assert.That(replayed.Commands.Count, Is.EqualTo(original.Commands.Count));
        }

        [Test]
        public void ReplayingLogWithStopsAndResumes_GivesSameState()
        {
            var original = new MapSession(TestMaps.Parse(300, 3, 250, Rows), new RecordingEventBus());

            Play(original, new MoveHeroCommand(new GridPos(3, 0)), 1);   // шаг, стоп, продолжить — до золота
            original.Execute(new StopHeroCommand());
            original.Execute(new ResumeHeroCommand());
            StepWhileMoving(original, 10);
            original.Execute(new EndDayCommand());
            Play(original, new MoveHeroCommand(new GridPos(4, 2)), 1);   // шаг, стоп, конец дня, продолжить
            original.Execute(new StopHeroCommand());
            original.Execute(new EndDayCommand());
            original.Execute(new ResumeHeroCommand());
            StepWhileMoving(original, 10);

            Assert.That(original.Commands.Count(c => c is ResumeHeroCommand), Is.EqualTo(2));
            Assert.That(original.State.HeroPosition, Is.EqualTo(new GridPos(4, 2)));
            Assert.That(original.State.Gold, Is.EqualTo(250));

            var replayed = new MapSession(TestMaps.Parse(300, 3, 250, Rows), new RecordingEventBus());
            foreach (ICommand command in original.Commands)
                Assert.That(replayed.Execute(command).IsSuccess, Is.True, $"команда {command} при воспроизведении");

            StateAssert.AreEqual(original, replayed);
        }

        [Test]
        public void RejectedCommands_AreNotLogged()
        {
            var session = new MapSession(TestMaps.Parse(Rows), new RecordingEventBus());

            session.Execute(new HeroStepCommand());
            session.Execute(new StopHeroCommand());
            session.Execute(new MoveHeroCommand(new GridPos(1, 1)));
            session.Execute(new EndDayCommand());

            Assert.That(session.Commands.Select(c => c.GetType()), Is.EqualTo(new[] { typeof(EndDayCommand) }));
        }

        private static void Play(MapSession session, MoveHeroCommand move, int maxSteps)
        {
            Assert.That(session.Execute(move).IsSuccess, Is.True, $"{move}");

            StepWhileMoving(session, maxSteps);
        }

        private static void StepWhileMoving(MapSession session, int maxSteps)
        {
            for (int i = 0; i < maxSteps && session.State.IsMoving; i++)
                session.Execute(new HeroStepCommand());
        }
    }
}

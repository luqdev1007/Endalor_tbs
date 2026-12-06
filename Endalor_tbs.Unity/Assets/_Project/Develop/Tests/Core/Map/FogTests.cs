using System.Linq;
using Endalor.Core.Map;
using Endalor.Core.Map.Commands;
using Endalor.Core.Map.Events;
using Endalor.Core.Map.State;
using Endalor.Core.Tests.Support;
using NUnit.Framework;

namespace Endalor.Core.Tests.Map
{
    public sealed class FogTests
    {
        [Test]
        public void Reveal_IsCircle()
        {
            var fog = new FogOfWar(9, 9);

            fog.Reveal(new GridPos(4, 4), 2);

            Assert.That(fog.IsExplored(new GridPos(6, 4)), Is.True, "(2,0)");
            Assert.That(fog.IsExplored(new GridPos(5, 5)), Is.True, "(1,1)");
            Assert.That(fog.IsExplored(new GridPos(6, 5)), Is.False, "(2,1): 5 > 4");
            Assert.That(fog.IsExplored(new GridPos(6, 6)), Is.False, "(2,2)");
            Assert.That(fog.ExploredCount, Is.EqualTo(13));
        }

        [Test]
        public void Reveal_ReturnsOnlyNewCellsInRowOrder()
        {
            var fog = new FogOfWar(9, 1);
            fog.Reveal(new GridPos(2, 0), 1);

            var revealed = fog.Reveal(new GridPos(3, 0), 1);

            Assert.That(revealed, Is.EqualTo(new[] { new GridPos(4, 0) }));
        }

        [Test]
        public void Reveal_AtMapCorner_IsClipped()
        {
            var fog = new FogOfWar(3, 3);

            Assert.DoesNotThrow(() => fog.Reveal(new GridPos(0, 0), 5));
            Assert.That(fog.ExploredCount, Is.EqualTo(9));
            Assert.That(fog.IsExplored(new GridPos(-1, 0)), Is.False);
        }

        [Test]
        public void NewSession_RevealsAroundHeroStart()
        {
            var session = new MapSession(TestMaps.Parse(1500, 2, 500, TestMaps.GrassRows(10, 1)), new RecordingEventBus());

            Assert.That(session.IsExplored(new GridPos(2, 0)), Is.True);
            Assert.That(session.IsExplored(new GridPos(3, 0)), Is.False);
        }

        [Test]
        public void Step_RevealsNewCells_AndExploredStayOpen()
        {
            var bus = new RecordingEventBus();
            var session = new MapSession(TestMaps.Parse(1500, 2, 500, TestMaps.GrassRows(10, 1)), bus);

            session.Execute(new MoveHeroCommand(new GridPos(2, 0)));
            session.Execute(new HeroStepCommand());
            session.Execute(new HeroStepCommand());

            Assert.That(session.IsExplored(new GridPos(4, 0)), Is.True);
            Assert.That(session.IsExplored(new GridPos(5, 0)), Is.False);
            Assert.That(session.IsExplored(new GridPos(0, 0)), Is.True, "исследованное не закрывается");

            var revealed = bus.OfType<CellsRevealed>().SelectMany(e => e.Cells).ToList();
            Assert.That(revealed, Is.EqualTo(new[] { new GridPos(3, 0), new GridPos(4, 0) }));
        }

        [Test]
        public void ObjectsInUnexploredCells_AreHidden()
        {
            var session = new MapSession(TestMaps.Parse(1500, 1, 500, "H...$"), new RecordingEventBus());

            Assert.That(session.GetVisibleObjectAt(new GridPos(4, 0)), Is.Null);
        }

        [Test]
        public void MoveHero_ToUnexploredCell_IsRejected()
        {
            var session = new MapSession(TestMaps.Parse(1500, 1, 500, TestMaps.GrassRows(5, 1)), new RecordingEventBus());

            Assert.That(session.PlanRoute(new GridPos(3, 0)), Is.Null);
            Assert.That(session.Execute(new MoveHeroCommand(new GridPos(3, 0))).IsSuccess, Is.False);
        }
    }
}

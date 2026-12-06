using System.Linq;
using Endalor.Core.Map;
using Endalor.Core.Map.Commands;
using Endalor.Core.Map.Events;
using Endalor.Core.Tests.Support;
using NUnit.Framework;

namespace Endalor.Core.Tests.Map
{
    public sealed class PickupTests
    {
        [Test]
        public void StepOntoGold_AddsAmountAndRemovesObject()
        {
            var bus = new RecordingEventBus();
            var session = new MapSession(TestMaps.Parse(1500, 100, 300, "H$."), bus);
            var goldCell = new GridPos(1, 0);
            Assert.That(session.GetVisibleObjectAt(goldCell), Is.Not.Null);

            session.Execute(new MoveHeroCommand(goldCell));
            session.Execute(new HeroStepCommand());

            Assert.That(session.State.Gold, Is.EqualTo(300));
            Assert.That(session.State.IsCollected(0), Is.True);
            Assert.That(session.GetVisibleObjectAt(goldCell), Is.Null);

            GoldPicked picked = bus.OfType<GoldPicked>().Single();
            Assert.That(picked.ObjectId, Is.EqualTo(0));
            Assert.That(picked.Position, Is.EqualTo(goldCell));
            Assert.That(picked.Amount, Is.EqualTo(300));
            Assert.That(picked.TotalGold, Is.EqualTo(300));
        }

        [Test]
        public void ReturningToCollectedCell_DoesNotPayTwice()
        {
            var bus = new RecordingEventBus();
            var session = new MapSession(TestMaps.Parse(1500, 100, 300, "H$."), bus);

            session.Execute(new MoveHeroCommand(new GridPos(2, 0)));
            session.Execute(new HeroStepCommand());
            session.Execute(new HeroStepCommand());
            session.Execute(new MoveHeroCommand(new GridPos(1, 0)));
            session.Execute(new HeroStepCommand());

            Assert.That(session.State.Gold, Is.EqualTo(300));
            Assert.That(bus.OfType<GoldPicked>().Count, Is.EqualTo(1));
        }

        [Test]
        public void PassingThroughGold_PicksItUp()
        {
            var session = new MapSession(TestMaps.Parse(1500, 100, 300, "H$$."), new RecordingEventBus());

            session.Execute(new MoveHeroCommand(new GridPos(3, 0)));
            for (int i = 0; i < 3; i++)
                session.Execute(new HeroStepCommand());

            Assert.That(session.State.Gold, Is.EqualTo(600));
        }
    }
}

using System.Linq;
using Endalor.Core.Common;
using Endalor.Core.Map;
using Endalor.Core.Map.Commands;
using Endalor.Core.Map.Events;
using Endalor.Core.Map.Pathfinding;
using Endalor.Core.Tests.Support;
using NUnit.Framework;

namespace Endalor.Core.Tests.Map
{
    public sealed class MovementTests
    {
        private RecordingEventBus _bus;

        [SetUp]
        public void SetUp() => _bus = new RecordingEventBus();

        // 250 очков: по траве два шага (200), на третий не хватает.
        private MapSession CreateLine(int movePoints = 250, int length = 8) =>
            new MapSession(TestMaps.Parse(movePoints, 100, 500, TestMaps.GrassRows(length, 1)), _bus);

        [Test]
        public void NewSession_HasStartState()
        {
            MapSession session = CreateLine();

            Assert.That(session.State.HeroPosition, Is.EqualTo(new GridPos(0, 0)));
            Assert.That(session.State.MovePoints, Is.EqualTo(250));
            Assert.That(session.State.Day, Is.EqualTo(1));
            Assert.That(session.State.Gold, Is.EqualTo(0));
            Assert.That(session.State.IsMoving, Is.False);
            Assert.That(session.State.Route, Is.Empty);
        }

        [Test]
        public void MoveHero_SetsRouteAndStartsMoving_WithoutSpendingPoints()
        {
            MapSession session = CreateLine();

            CommandResult result = session.Execute(new MoveHeroCommand(new GridPos(3, 0)));

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(session.State.IsMoving, Is.True);
            Assert.That(session.State.Route, Is.EqualTo(new[] { new GridPos(1, 0), new GridPos(2, 0), new GridPos(3, 0) }));
            Assert.That(session.State.HeroPosition, Is.EqualTo(new GridPos(0, 0)));
            Assert.That(session.State.MovePoints, Is.EqualTo(250));
            Assert.That(_bus.OfType<HeroRouteChanged>().Count, Is.EqualTo(1));
        }

        [Test]
        public void MoveHero_Unreachable_IsRejectedAndNotLogged()
        {
            var session = new MapSession(TestMaps.Parse("H#."), _bus);

            CommandResult result = session.Execute(new MoveHeroCommand(new GridPos(2, 0)));

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.Not.Empty);
            Assert.That(session.Commands, Is.Empty);
            Assert.That(session.State.IsMoving, Is.False);
        }

        [Test]
        public void HeroStep_MovesOneCellAndSpendsCost()
        {
            MapSession session = CreateLine();
            session.Execute(new MoveHeroCommand(new GridPos(3, 0)));

            CommandResult result = session.Execute(new HeroStepCommand());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(session.State.HeroPosition, Is.EqualTo(new GridPos(1, 0)));
            Assert.That(session.State.MovePoints, Is.EqualTo(150));
            Assert.That(session.State.Route.Count, Is.EqualTo(2));

            HeroStepped stepped = _bus.OfType<HeroStepped>().Single();
            Assert.That(stepped.From, Is.EqualTo(new GridPos(0, 0)));
            Assert.That(stepped.To, Is.EqualTo(new GridPos(1, 0)));
            Assert.That(stepped.Cost, Is.EqualTo(100));
            Assert.That(stepped.MovePointsLeft, Is.EqualTo(150));
        }

        [Test]
        public void HeroStep_NotEnoughPoints_StopsAndKeepsRemainingRoute()
        {
            MapSession session = CreateLine();
            session.Execute(new MoveHeroCommand(new GridPos(4, 0)));

            session.Execute(new HeroStepCommand());
            session.Execute(new HeroStepCommand());
            CommandResult third = session.Execute(new HeroStepCommand());

            Assert.That(third.IsSuccess, Is.True, "остановка меняет состояние — это успешная команда");
            Assert.That(session.State.HeroPosition, Is.EqualTo(new GridPos(2, 0)));
            Assert.That(session.State.MovePoints, Is.EqualTo(50));
            Assert.That(session.State.IsMoving, Is.False);
            Assert.That(session.State.Route, Is.EqualTo(new[] { new GridPos(3, 0), new GridPos(4, 0) }));
            Assert.That(_bus.OfType<HeroStopped>().Single().Reason, Is.EqualTo(HeroStopReason.NotEnoughPoints));
        }

        [Test]
        public void HeroStep_LastCell_StopsWithArrived()
        {
            MapSession session = CreateLine();
            session.Execute(new MoveHeroCommand(new GridPos(1, 0)));

            session.Execute(new HeroStepCommand());

            Assert.That(session.State.IsMoving, Is.False);
            Assert.That(session.State.Route, Is.Empty);
            Assert.That(_bus.OfType<HeroStopped>().Single().Reason, Is.EqualTo(HeroStopReason.Arrived));
        }

        [Test]
        public void HeroStep_WhenNotMoving_IsRejected()
        {
            MapSession session = CreateLine();

            Assert.That(session.Execute(new HeroStepCommand()).IsSuccess, Is.False);
            Assert.That(session.Commands, Is.Empty);
        }

        [Test]
        public void StopHero_StopsAndKeepsRoute()
        {
            MapSession session = CreateLine();
            session.Execute(new MoveHeroCommand(new GridPos(3, 0)));
            session.Execute(new HeroStepCommand());

            CommandResult result = session.Execute(new StopHeroCommand());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(session.State.IsMoving, Is.False);
            Assert.That(session.State.HeroPosition, Is.EqualTo(new GridPos(1, 0)));
            Assert.That(session.State.Route, Is.EqualTo(new[] { new GridPos(2, 0), new GridPos(3, 0) }));
            Assert.That(_bus.OfType<HeroStopped>().Single().Reason, Is.EqualTo(HeroStopReason.ByCommand));
            Assert.That(session.Execute(new StopHeroCommand()).IsSuccess, Is.False, "повторная остановка");
        }

        [Test]
        public void ResumeHero_AfterStop_ContinuesSameRoute()
        {
            MapSession session = CreateLine();
            session.Execute(new MoveHeroCommand(new GridPos(4, 0)));
            session.Execute(new HeroStepCommand());
            session.Execute(new StopHeroCommand());
            GridPos[] storedRoute = session.State.Route.ToArray();
            _bus.Clear();

            CommandResult result = session.Execute(new ResumeHeroCommand());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(session.State.IsMoving, Is.True);
            Assert.That(session.State.Route, Is.EqualTo(storedRoute), "маршрут не пересчитывается");
            Assert.That(session.State.MovePoints, Is.EqualTo(150), "очки не тратятся");
            Assert.That(_bus.OfType<HeroRouteChanged>().Single().Route, Is.EqualTo(storedRoute));

            session.Execute(new HeroStepCommand());
            Assert.That(session.State.HeroPosition, Is.EqualTo(new GridPos(2, 0)));
        }

        [Test]
        public void ResumeHero_AfterEndDay_ContinuesStoredRoute()
        {
            MapSession session = CreateLine();
            session.Execute(new MoveHeroCommand(new GridPos(4, 0)));
            for (int i = 0; i < 3; i++)
                session.Execute(new HeroStepCommand());
            session.Execute(new EndDayCommand());

            session.Execute(new ResumeHeroCommand());
            session.Execute(new HeroStepCommand());
            session.Execute(new HeroStepCommand());

            Assert.That(session.State.HeroPosition, Is.EqualTo(new GridPos(4, 0)));
            Assert.That(session.State.IsMoving, Is.False);
        }

        [Test]
        public void ResumeHero_WithoutStoredRoute_IsRejected()
        {
            MapSession session = CreateLine();

            CommandResult result = session.Execute(new ResumeHeroCommand());

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(session.Commands, Is.Empty);
        }

        [Test]
        public void ResumeHero_WhileMoving_IsRejected()
        {
            MapSession session = CreateLine();
            session.Execute(new MoveHeroCommand(new GridPos(4, 0)));

            Assert.That(session.Execute(new ResumeHeroCommand()).IsSuccess, Is.False);
            Assert.That(session.Commands.Count, Is.EqualTo(1));
        }

        [Test]
        public void EndDay_IncrementsDayRestoresPointsAndKeepsRoute()
        {
            MapSession session = CreateLine();
            session.Execute(new MoveHeroCommand(new GridPos(4, 0)));
            session.Execute(new HeroStepCommand());
            session.Execute(new HeroStepCommand());
            session.Execute(new HeroStepCommand());

            CommandResult result = session.Execute(new EndDayCommand());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(session.State.Day, Is.EqualTo(2));
            Assert.That(session.State.MovePoints, Is.EqualTo(250), "очки не копятся, а восстанавливаются до запаса");
            Assert.That(session.State.Route, Is.EqualTo(new[] { new GridPos(3, 0), new GridPos(4, 0) }));

            DayEnded dayEnded = _bus.OfType<DayEnded>().Single();
            Assert.That(dayEnded.Day, Is.EqualTo(2));
            Assert.That(dayEnded.MovePoints, Is.EqualTo(250));
        }

        [Test]
        public void EndDay_WhileMoving_StopsHero()
        {
            MapSession session = CreateLine();
            session.Execute(new MoveHeroCommand(new GridPos(4, 0)));

            session.Execute(new EndDayCommand());

            Assert.That(session.State.IsMoving, Is.False);
            Assert.That(_bus.OfType<HeroStopped>().Single().Reason, Is.EqualTo(HeroStopReason.DayEnded));
        }

        [Test]
        public void AfterEndDay_MoveToSameTarget_ContinuesRoute()
        {
            MapSession session = CreateLine();
            session.Execute(new MoveHeroCommand(new GridPos(4, 0)));
            for (int i = 0; i < 3; i++)
                session.Execute(new HeroStepCommand());
            session.Execute(new EndDayCommand());

            session.Execute(new MoveHeroCommand(new GridPos(4, 0)));
            session.Execute(new HeroStepCommand());
            session.Execute(new HeroStepCommand());

            Assert.That(session.State.HeroPosition, Is.EqualTo(new GridPos(4, 0)));
            Assert.That(session.State.MovePoints, Is.EqualTo(50));
        }

        [Test]
        public void PlanRoute_SplitsStepsByDays()
        {
            MapSession session = CreateLine();

            RoutePlan plan = session.PlanRoute(new GridPos(5, 0));

            Assert.That(plan.Steps.Select(s => s.DayOffset), Is.EqualTo(new[] { 0, 0, 1, 1, 2 }));
            Assert.That(plan.Steps.Select(s => s.TotalCost), Is.EqualTo(new[] { 100, 200, 300, 400, 500 }));
            Assert.That(plan.TotalCost, Is.EqualTo(500));
            Assert.That(plan.DaysNeeded, Is.EqualTo(3));
            Assert.That(plan.Target, Is.EqualTo(new GridPos(5, 0)));
        }

        [Test]
        public void PlanRoute_DoesNotChangeState()
        {
            MapSession session = CreateLine();

            session.PlanRoute(new GridPos(5, 0));

            Assert.That(session.State.Route, Is.Empty);
            Assert.That(session.Commands, Is.Empty);
            Assert.That(_bus.Events, Is.Empty);
        }

        [Test]
        public void PlanStoredRoute_UsesCurrentPoints()
        {
            MapSession session = CreateLine();
            session.Execute(new MoveHeroCommand(new GridPos(5, 0)));
            session.Execute(new HeroStepCommand());

            RoutePlan plan = session.PlanStoredRoute();

            Assert.That(plan.Steps.Select(s => s.DayOffset), Is.EqualTo(new[] { 0, 1, 1, 2 }));
            Assert.That(plan.Target, Is.EqualTo(new GridPos(5, 0)));
        }
    }
}

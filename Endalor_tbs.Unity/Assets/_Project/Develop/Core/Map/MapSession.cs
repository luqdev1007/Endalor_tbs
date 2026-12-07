using System;
using System.Collections.Generic;
using Endalor.Core.Common;
using Endalor.Core.Map.Commands;
using Endalor.Core.Map.Events;
using Endalor.Core.Map.Pathfinding;
using Endalor.Core.Map.State;

namespace Endalor.Core.Map
{
    /// <summary>
    /// Сессия на стратегической карте: единственная точка изменения MapState.
    /// Изменения — только через Execute(команда); принятые команды пишутся в журнал, события — в IEventBus.
    /// Одинаковая карта + одинаковый журнал → одинаковое состояние.
    /// </summary>
    public sealed class MapSession
    {
        private readonly IEventBus _eventBus;
        private readonly AStarPathfinder _pathfinder;
        private readonly CommandLog _log = new CommandLog();

        public MapSession(MapDefinition map, IEventBus eventBus)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            _pathfinder = new AStarPathfinder(map);

            State = new MapState(map);
            // Стартовый обзор — часть начального состояния, а не команда: событий нет, View читает State.
            State.Fog.Reveal(State.HeroPosition, map.Settings.HeroSightRadius);
        }

        public MapDefinition Map { get; }

        public MapState State { get; }

        /// <summary>Принятые команды в порядке выполнения.</summary>
        public IReadOnlyList<ICommand> Commands => _log.Commands;

        public CommandResult Execute(ICommand command)
        {
            if (command == null)
                throw new ArgumentNullException(nameof(command));

            CommandResult result;

            switch (command)
            {
                case MoveHeroCommand move:
                    result = ExecuteMove(move);
                    break;
                case HeroStepCommand _:
                    result = ExecuteStep();
                    break;
                case StopHeroCommand _:
                    result = ExecuteStop();
                    break;
                case ResumeHeroCommand _:
                    result = ExecuteResume();
                    break;
                case EndDayCommand _:
                    result = ExecuteEndDay();
                    break;
                default:
                    result = CommandResult.Fail($"Неизвестная команда {command.GetType().Name}.");
                    break;
            }

            if (result.IsSuccess)
                _log.Add(command);

            return result;
        }

        public bool IsExplored(GridPos position) => State.Fog.IsExplored(position);

        /// <summary>Несобранный объект в исследованной клетке или null.</summary>
        public MapObject GetVisibleObjectAt(GridPos position)
        {
            if (!IsExplored(position))
                return null;

            int id = Map.GetObjectIdAt(position);
            return id >= 0 && !State.IsCollected(id) ? Map.Objects[id] : null;
        }

        /// <summary>Предпросмотр маршрута к цели с разбивкой по дням; null — пути нет. Состояние не меняет.</summary>
        public RoutePlan PlanRoute(GridPos target)
        {
            List<GridPos> path = _pathfinder.FindPath(State.HeroPosition, target, State.Fog);
            return path == null ? null : BuildPlan(path);
        }

        /// <summary>Разбивка по дням для сохранённого маршрута; null — маршрута нет.</summary>
        public RoutePlan PlanStoredRoute() =>
            State.Route.Count == 0 ? null : BuildPlan(State.Route);

        private RoutePlan BuildPlan(IReadOnlyList<GridPos> path) =>
            RoutePlan.Build(Map, State.HeroPosition, path, State.MovePoints, Map.Settings.HeroMovePoints);

        private CommandResult ExecuteMove(MoveHeroCommand command)
        {
            List<GridPos> path = _pathfinder.FindPath(State.HeroPosition, command.Target, State.Fog);

            if (path == null)
                return CommandResult.Fail($"Нет пути к {command.Target} по исследованным клеткам.");

            State.SetRoute(path);
            State.IsMoving = true;
            _eventBus.Publish(new HeroRouteChanged(path.ToArray()));
            return CommandResult.Ok();
        }

        private CommandResult ExecuteStep()
        {
            if (!State.IsMoving || State.Route.Count == 0)
                return CommandResult.Fail("Герой не движется.");

            GridPos from = State.HeroPosition;
            GridPos next = State.Route[0];

            if (!MovementRules.TryGetStepCost(Map, State.Fog, from, next, out int cost))
            {
                Stop(HeroStopReason.RouteBlocked);
                return CommandResult.Ok();
            }

            if (cost > State.MovePoints)
            {
                Stop(HeroStopReason.NotEnoughPoints);
                return CommandResult.Ok();
            }

            State.TakeNextRouteStep();
            State.HeroPosition = next;
            State.MovePoints -= cost;
            _eventBus.Publish(new HeroStepped(from, next, cost, State.MovePoints));

            List<GridPos> revealed = State.Fog.Reveal(next, Map.Settings.HeroSightRadius);
            if (revealed.Count > 0)
                _eventBus.Publish(new CellsRevealed(revealed));

            TryPickUp(next);

            if (State.Route.Count == 0)
                Stop(HeroStopReason.Arrived);

            return CommandResult.Ok();
        }

        private CommandResult ExecuteStop()
        {
            if (!State.IsMoving)
                return CommandResult.Fail("Герой не движется.");

            Stop(HeroStopReason.ByCommand);
            return CommandResult.Ok();
        }

        private CommandResult ExecuteResume()
        {
            if (State.IsMoving)
                return CommandResult.Fail("Герой уже движется.");

            if (State.Route.Count == 0)
                return CommandResult.Fail("Нет сохранённого маршрута.");

            State.IsMoving = true;
            _eventBus.Publish(new HeroRouteChanged(ToArray(State.Route)));
            return CommandResult.Ok();
        }

        private static GridPos[] ToArray(IReadOnlyList<GridPos> route)
        {
            var copy = new GridPos[route.Count];

            for (int i = 0; i < copy.Length; i++)
                copy[i] = route[i];

            return copy;
        }

        private CommandResult ExecuteEndDay()
        {
            if (State.IsMoving)
                Stop(HeroStopReason.DayEnded);

            State.Day++;
            State.MovePoints = Map.Settings.HeroMovePoints;
            _eventBus.Publish(new DayEnded(State.Day, State.MovePoints));
            return CommandResult.Ok();
        }

        private void TryPickUp(GridPos position)
        {
            int id = Map.GetObjectIdAt(position);

            if (id < 0 || State.IsCollected(id))
                return;

            MapObject mapObject = Map.Objects[id];
            State.MarkCollected(id);
            State.Gold += mapObject.Amount;
            _eventBus.Publish(new GoldPicked(id, position, mapObject.Amount, State.Gold));
        }

        private void Stop(HeroStopReason reason)
        {
            State.IsMoving = false;
            _eventBus.Publish(new HeroStopped(State.HeroPosition, reason));
        }
    }
}

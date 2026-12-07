using System;
using System.Collections.Generic;

namespace Endalor.Core.Map.Pathfinding
{
    public sealed class RouteStep
    {
        public RouteStep(GridPos position, int stepCost, int totalCost, int dayOffset)
        {
            Position = position;
            StepCost = stepCost;
            TotalCost = totalCost;
            DayOffset = dayOffset;
        }

        public GridPos Position { get; }

        public int StepCost { get; }

        /// <summary>Сумма стоимостей от начала маршрута до этой клетки включительно.</summary>
        public int TotalCost { get; }

        /// <summary>0 — герой дойдёт сегодня, 1 — завтра и т.д.</summary>
        public int DayOffset { get; }
    }

    /// <summary>Маршрут с разбивкой по дням — для показа игроку. Состояние не меняет.</summary>
    public sealed class RoutePlan
    {
        private RoutePlan(IReadOnlyList<RouteStep> steps)
        {
            Steps = steps;
        }

        public IReadOnlyList<RouteStep> Steps { get; }

        public GridPos Target => Steps[Steps.Count - 1].Position;

        public int TotalCost => Steps[Steps.Count - 1].TotalCost;

        /// <summary>Сколько дней займёт маршрут, считая сегодняшний.</summary>
        public int DaysNeeded => Steps[Steps.Count - 1].DayOffset + 1;

        /// <summary>
        /// Раскладывает путь по дням: шаг делается, пока на него хватает очков; иначе — следующий день
        /// с полным запасом (неистраченные очки не переносятся).
        /// </summary>
        public static RoutePlan Build(MapDefinition map, GridPos start, IReadOnlyList<GridPos> path,
            int currentMovePoints, int maxMovePoints)
        {
            if (path == null || path.Count == 0)
                throw new ArgumentException("Маршрут пуст.", nameof(path));

            var steps = new List<RouteStep>(path.Count);
            int points = currentMovePoints;
            int day = 0;
            int total = 0;
            GridPos current = start;

            foreach (GridPos next in path)
            {
                if (!MovementRules.TryGetStepCost(map, null, current, next, out int cost))
                    throw new ArgumentException($"Шаг {current} → {next} невозможен.", nameof(path));

                if (cost > points)
                {
                    day++;
                    points = maxMovePoints;
                }

                points -= cost;
                total += cost;
                steps.Add(new RouteStep(next, cost, total, day));
                current = next;
            }

            return new RoutePlan(steps);
        }
    }
}

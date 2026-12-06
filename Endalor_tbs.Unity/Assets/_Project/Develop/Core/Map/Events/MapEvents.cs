using System.Collections.Generic;

namespace Endalor.Core.Map.Events
{
    public enum HeroStopReason
    {
        Arrived = 0,
        NotEnoughPoints = 1,
        ByCommand = 2,
        DayEnded = 3,
        RouteBlocked = 4,
    }

    /// <summary>Маршрут героя заменён. Route — копия, без текущей позиции.</summary>
    public readonly struct HeroRouteChanged
    {
        public HeroRouteChanged(IReadOnlyList<GridPos> route) => Route = route;

        public IReadOnlyList<GridPos> Route { get; }
    }

    public readonly struct HeroStepped
    {
        public HeroStepped(GridPos from, GridPos to, int cost, int movePointsLeft)
        {
            From = from;
            To = to;
            Cost = cost;
            MovePointsLeft = movePointsLeft;
        }

        public GridPos From { get; }

        public GridPos To { get; }

        public int Cost { get; }

        public int MovePointsLeft { get; }
    }

    public readonly struct HeroStopped
    {
        public HeroStopped(GridPos position, HeroStopReason reason)
        {
            Position = position;
            Reason = reason;
        }

        public GridPos Position { get; }

        public HeroStopReason Reason { get; }
    }

    /// <summary>Новые исследованные клетки, строка за строкой.</summary>
    public readonly struct CellsRevealed
    {
        public CellsRevealed(IReadOnlyList<GridPos> cells) => Cells = cells;

        public IReadOnlyList<GridPos> Cells { get; }
    }

    public readonly struct GoldPicked
    {
        public GoldPicked(int objectId, GridPos position, int amount, int totalGold)
        {
            ObjectId = objectId;
            Position = position;
            Amount = amount;
            TotalGold = totalGold;
        }

        public int ObjectId { get; }

        public GridPos Position { get; }

        public int Amount { get; }

        public int TotalGold { get; }
    }

    public readonly struct DayEnded
    {
        public DayEnded(int day, int movePoints)
        {
            Day = day;
            MovePoints = movePoints;
        }

        /// <summary>Номер нового дня.</summary>
        public int Day { get; }

        public int MovePoints { get; }
    }
}

using Endalor.Core.Common;

namespace Endalor.Core.Map.Commands
{
    /// <summary>Проложить маршрут к цели (только по исследованным клеткам) и начать движение. Очки не тратит.</summary>
    public sealed class MoveHeroCommand : ICommand
    {
        public MoveHeroCommand(GridPos target)
        {
            Target = target;
        }

        public GridPos Target { get; }

        public override string ToString() => $"MoveHero {Target}";
    }
}

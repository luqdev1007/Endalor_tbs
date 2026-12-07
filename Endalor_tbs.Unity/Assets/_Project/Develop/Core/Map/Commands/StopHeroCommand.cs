using Endalor.Core.Common;

namespace Endalor.Core.Map.Commands
{
    /// <summary>Остановить движение. Оставшийся маршрут сохраняется.</summary>
    public sealed class StopHeroCommand : ICommand
    {
        public override string ToString() => "StopHero";
    }
}

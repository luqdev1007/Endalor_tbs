using Endalor.Core.Common;

namespace Endalor.Core.Map.Commands
{
    /// <summary>Конец дня: день +1, очки хода восстанавливаются до запаса, движение прерывается, маршрут сохраняется.</summary>
    public sealed class EndDayCommand : ICommand
    {
        public override string ToString() => "EndDay";
    }
}

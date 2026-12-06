using Endalor.Core.Common;

namespace Endalor.Core.Map.Commands
{
    /// <summary>
    /// Один шаг героя по текущему маршруту. Если очков на шаг не хватает — герой останавливается.
    /// View посылает эту команду после анимации каждого шага, пока герой в движении (ADR 0004).
    /// </summary>
    public sealed class HeroStepCommand : ICommand
    {
        public override string ToString() => "HeroStep";
    }
}

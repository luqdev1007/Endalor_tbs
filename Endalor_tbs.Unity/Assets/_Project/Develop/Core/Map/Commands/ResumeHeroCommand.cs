using Endalor.Core.Common;

namespace Endalor.Core.Map.Commands
{
    /// <summary>
    /// Продолжить сохранённый маршрут без пересчёта (после остановки или конца дня). Очки не тратит (ADR 0004).
    /// </summary>
    public sealed class ResumeHeroCommand : ICommand
    {
        public override string ToString() => "ResumeHero";
    }
}

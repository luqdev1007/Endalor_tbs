namespace Endalor.Core.Rng
{
    /// <summary>
    /// Детерминированный источник случайности для логики. Передаётся явно (конструктор), без статики (ADR 0002).
    /// </summary>
    public interface IRandom
    {
        /// <summary>Равномерное 32-битное значение.</summary>
        uint NextUInt();

        /// <summary>Равномерно в [0, maxExclusive), без смещения. maxExclusive ≥ 1.</summary>
        int Next(int maxExclusive);

        /// <summary>Равномерно в [minInclusive, maxExclusive), без смещения. min &lt; max.</summary>
        int Range(int minInclusive, int maxExclusive);
    }
}

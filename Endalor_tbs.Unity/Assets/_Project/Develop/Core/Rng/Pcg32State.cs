namespace Endalor.Core.Rng
{
    /// <summary>Полное состояние PCG32: сохраняется вместе с состоянием игры, чтобы продолжить с того же места.</summary>
    public readonly struct Pcg32State
    {
        public Pcg32State(ulong state, ulong increment)
        {
            State = state;
            Increment = increment;
        }

        public ulong State { get; }

        /// <summary>Номер потока в виде (stream &lt;&lt; 1) | 1 — всегда нечётный.</summary>
        public ulong Increment { get; }

        public override string ToString() => $"Pcg32State({State}, {Increment})";
    }
}

using System;

namespace Endalor.Core.Rng
{
    /// <summary>
    /// PCG32 (PCG-XSH-RR, 64-битное состояние, 32-битный выход), O'Neill, pcg-random.org — порт pcg-c-basic.
    /// Только целочисленная арифметика; результат одинаков на любой платформе (ADR 0002).
    /// </summary>
    public sealed class Pcg32 : IRandom
    {
        private const ulong Multiplier = 6364136223846793005UL;

        private ulong _state;
        private readonly ulong _increment;

        /// <param name="seed">Начальное значение.</param>
        /// <param name="stream">Номер потока: разные потоки с одним seed дают разные последовательности.</param>
        public Pcg32(ulong seed, ulong stream = 0UL)
        {
            // pcg32_srandom_r
            _state = 0UL;
            _increment = (stream << 1) | 1UL;
            NextUInt();
            _state += seed;
            NextUInt();
        }

        private Pcg32(Pcg32State state)
        {
            _state = state.State;
            _increment = state.Increment;
        }

        public static Pcg32 FromState(Pcg32State state)
        {
            if ((state.Increment & 1UL) == 0UL)
                throw new ArgumentException("Инкремент PCG32 должен быть нечётным.", nameof(state));

            return new Pcg32(state);
        }

        public Pcg32State SaveState() => new Pcg32State(_state, _increment);

        public uint NextUInt()
        {
            // pcg32_random_r
            ulong old = _state;
            _state = unchecked(old * Multiplier + _increment);
            uint xorShifted = (uint)(((old >> 18) ^ old) >> 27);
            int rotation = (int)(old >> 59);
            return (xorShifted >> rotation) | (xorShifted << ((-rotation) & 31));
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive < 1)
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "Должно быть не меньше 1.");

            return (int)NextBounded((uint)maxExclusive);
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            if (minInclusive >= maxExclusive)
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive,
                    $"Должно быть больше minInclusive ({minInclusive}).");

            uint span = (uint)((long)maxExclusive - minInclusive);
            return (int)((long)minInclusive + NextBounded(span));
        }

        // pcg32_boundedrand_r: отбрасываем значения ниже порога, чтобы остаток делился без смещения.
        private uint NextBounded(uint bound)
        {
            uint threshold = unchecked(0u - bound) % bound;

            while (true)
            {
                uint value = NextUInt();

                if (value >= threshold)
                    return value % bound;
            }
        }
    }
}

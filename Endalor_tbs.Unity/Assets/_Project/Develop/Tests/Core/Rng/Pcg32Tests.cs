using System;
using System.Collections.Generic;
using Endalor.Core.Rng;
using NUnit.Framework;

namespace Endalor.Core.Tests.Rng
{
    public sealed class Pcg32Tests
    {
        [Test]
        public void NextUInt_Seed42Stream54_MatchesReferenceImplementation()
        {
            // Эталон — вывод pcg32-demo из pcg-c-basic (pcg32_srandom_r(&rng, 42u, 54u)).
            // Падение теста = алгоритм изменился, все журналы и повторы сломаны (ADR 0002).
            var random = new Pcg32(42UL, 54UL);
            uint[] expected = { 0xa15c02b7u, 0x7b47f409u, 0xba1d3330u, 0x83d2f293u, 0xbfa4784bu, 0xcbed606eu };

            foreach (uint value in expected)
                Assert.That(random.NextUInt(), Is.EqualTo(value));
        }

        [Test]
        public void Next_Seed42Stream54_MatchesReferenceBoundedRand()
        {
            // pcg32_boundedrand_r(&rng, 6) — отбрасывание без смещения.
            var random = new Pcg32(42UL, 54UL);
            int[] expected = { 3, 3, 2, 1, 1, 4, 5, 3, 0, 2 };

            foreach (int value in expected)
                Assert.That(random.Next(6), Is.EqualTo(value));
        }

        [Test]
        public void SameSeed_GivesSameSequence()
        {
            var a = new Pcg32(20261207UL);
            var b = new Pcg32(20261207UL);

            for (int i = 0; i < 1000; i++)
                Assert.That(b.Next(1000), Is.EqualTo(a.Next(1000)), $"значение {i}");
        }

        [Test]
        public void DifferentSeeds_GiveDifferentSequences()
        {
            var a = new Pcg32(1UL);
            var b = new Pcg32(2UL);
            int same = 0;

            for (int i = 0; i < 100; i++)
                if (a.NextUInt() == b.NextUInt())
                    same++;

            Assert.That(same, Is.LessThan(5));
        }

        [Test]
        public void Range_StaysInBoundsAndHitsEveryValue()
        {
            var random = new Pcg32(7UL);
            var seen = new HashSet<int>();

            for (int i = 0; i < 2000; i++)
            {
                int value = random.Range(-3, 4);
                Assert.That(value, Is.InRange(-3, 3));
                seen.Add(value);
            }

            Assert.That(seen.Count, Is.EqualTo(7));
        }

        [Test]
        public void Range_FullIntSpan_DoesNotOverflow()
        {
            var random = new Pcg32(9UL);

            for (int i = 0; i < 100; i++)
                Assert.That(random.Range(int.MinValue, int.MaxValue), Is.LessThan(int.MaxValue));
        }

        [Test]
        public void RestoredState_ContinuesSameSequence()
        {
            var original = new Pcg32(555UL, 3UL);
            for (int i = 0; i < 10; i++)
                original.NextUInt();

            Pcg32State saved = original.SaveState();
            var restored = Pcg32.FromState(saved);

            for (int i = 0; i < 100; i++)
                Assert.That(restored.NextUInt(), Is.EqualTo(original.NextUInt()), $"значение {i}");
        }

        [Test]
        public void InvalidArguments_Throw()
        {
            var random = new Pcg32(1UL);

            Assert.Throws<ArgumentOutOfRangeException>(() => random.Next(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => random.Range(5, 5));
            Assert.Throws<ArgumentException>(() => Pcg32.FromState(new Pcg32State(1UL, 2UL)), "чётный инкремент");
        }
    }
}

using Endalor.Core.Map;
using Endalor.Core.Map.Pathfinding;
using Endalor.Core.Tests.Support;
using NUnit.Framework;

namespace Endalor.Core.Tests.Map
{
    public sealed class StepCostTests
    {
        [TestCase(TerrainType.Grass, false, 100)]
        [TestCase(TerrainType.Road, false, 75)]
        [TestCase(TerrainType.Rough, false, 150)]
        [TestCase(TerrainType.Grass, true, 141)]
        [TestCase(TerrainType.Road, true, 105)]
        [TestCase(TerrainType.Rough, true, 211)]
        public void GetStepCost_UsesDestinationCostAndIntegerDiagonal(TerrainType terrain, bool diagonal, int expected)
        {
            Assert.That(MovementRules.GetStepCost(terrain, diagonal), Is.EqualTo(expected));
        }

        [TestCase(TerrainType.Forest)]
        [TestCase(TerrainType.Water)]
        [TestCase(TerrainType.Rock)]
        public void ImpassableTerrain_IsNotPassable(TerrainType terrain)
        {
            Assert.That(TerrainRules.IsPassable(terrain), Is.False);
        }

        [Test]
        public void TryGetStepCost_StraightAndDiagonal_UseDestinationCell()
        {
            MapDefinition map = TestMaps.Parse(
                "H=.",
                ",..");

            AssertCost(map, new GridPos(0, 0), new GridPos(1, 0), 75);
            AssertCost(map, new GridPos(1, 0), new GridPos(2, 0), 100);
            AssertCost(map, new GridPos(1, 0), new GridPos(0, 1), 211);
            AssertCost(map, new GridPos(0, 1), new GridPos(1, 0), 105);
        }

        [Test]
        public void TryGetStepCost_IntoImpassable_IsForbidden([Values('#', '~', '^')] char blocked)
        {
            MapDefinition map = TestMaps.Parse("H" + blocked + ".");

            Assert.That(MovementRules.TryGetStepCost(map, null, new GridPos(0, 0), new GridPos(1, 0), out _), Is.False);
        }

        [Test]
        public void TryGetStepCost_NotAdjacentOrSameCell_IsForbidden()
        {
            MapDefinition map = TestMaps.Parse("H..");

            Assert.That(MovementRules.TryGetStepCost(map, null, new GridPos(0, 0), new GridPos(2, 0), out _), Is.False);
            Assert.That(MovementRules.TryGetStepCost(map, null, new GridPos(0, 0), new GridPos(0, 0), out _), Is.False);
        }

        [Test]
        public void TryGetStepCost_DiagonalBetweenTwoImpassable_IsForbidden()
        {
            MapDefinition map = TestMaps.Parse(
                "H#",
                "~.");

            Assert.That(MovementRules.TryGetStepCost(map, null, new GridPos(0, 0), new GridPos(1, 1), out _), Is.False);
            Assert.That(MovementRules.TryGetStepCost(map, null, new GridPos(1, 1), new GridPos(0, 0), out _), Is.False);
        }

        [Test]
        public void TryGetStepCost_DiagonalWithOneSideOpen_IsAllowed()
        {
            MapDefinition map = TestMaps.Parse(
                "H#",
                "..");

            AssertCost(map, new GridPos(0, 0), new GridPos(1, 1), 141);
        }

        private static void AssertCost(MapDefinition map, GridPos from, GridPos to, int expected)
        {
            Assert.That(MovementRules.TryGetStepCost(map, null, from, to, out int cost), Is.True, $"{from} → {to}");
            Assert.That(cost, Is.EqualTo(expected), $"{from} → {to}");
        }
    }
}

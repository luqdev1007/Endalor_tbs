using Endalor.Core.Map;
using Endalor.Core.Map.State;
using NUnit.Framework;

namespace Endalor.Core.Tests.Support
{
    internal static class StateAssert
    {
        /// <summary>Полное сравнение состояния двух сессий на одной карте.</summary>
        public static void AreEqual(MapSession expected, MapSession actual)
        {
            MapState e = expected.State;
            MapState a = actual.State;

            Assert.That(a.HeroPosition, Is.EqualTo(e.HeroPosition), "позиция героя");
            Assert.That(a.MovePoints, Is.EqualTo(e.MovePoints), "очки хода");
            Assert.That(a.Day, Is.EqualTo(e.Day), "день");
            Assert.That(a.Gold, Is.EqualTo(e.Gold), "золото");
            Assert.That(a.IsMoving, Is.EqualTo(e.IsMoving), "флаг движения");
            Assert.That(a.Route, Is.EqualTo(e.Route), "маршрут");

            MapDefinition map = expected.Map;

            for (int i = 0; i < map.Width * map.Height; i++)
                Assert.That(a.Fog.IsExplored(i), Is.EqualTo(e.Fog.IsExplored(i)), $"туман, клетка {map.PositionOf(i)}");

            foreach (MapObject mapObject in map.Objects)
                Assert.That(a.IsCollected(mapObject.Id), Is.EqualTo(e.IsCollected(mapObject.Id)), $"объект {mapObject.Id}");
        }
    }
}

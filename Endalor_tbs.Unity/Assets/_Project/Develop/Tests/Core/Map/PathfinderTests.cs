using System.Collections.Generic;
using System.Linq;
using Endalor.Core.Map;
using Endalor.Core.Map.Pathfinding;
using Endalor.Core.Map.State;
using Endalor.Core.Tests.Support;
using NUnit.Framework;

namespace Endalor.Core.Tests.Map
{
    public sealed class PathfinderTests
    {
        [Test]
        public void FindPath_OpenGrass_ReturnsOptimalPathWithoutStart()
        {
            MapDefinition map = TestMaps.Parse(TestMaps.GrassRows(6, 4));

            List<GridPos> path = new AStarPathfinder(map).FindPath(new GridPos(0, 0), new GridPos(4, 2), AllExplored(map));

            Assert.That(path, Is.Not.Null);
            Assert.That(path.Count, Is.EqualTo(4));
            Assert.That(path.Last(), Is.EqualTo(new GridPos(4, 2)));
            Assert.That(path, Has.None.EqualTo(new GridPos(0, 0)));
            Assert.That(PathCost(map, new GridPos(0, 0), path), Is.EqualTo(2 * 141 + 2 * 100));
        }

        [Test]
        public void FindPath_GoesThroughGapInWall()
        {
            MapDefinition map = TestMaps.Parse(
                "H.#...",
                "..#...",
                "..~...",
                "..^...",
                "......");

            List<GridPos> path = new AStarPathfinder(map).FindPath(new GridPos(0, 0), new GridPos(4, 0), AllExplored(map));

            Assert.That(path, Is.Not.Null);
            Assert.That(path.Select(p => map.GetTerrain(p)), Has.All.Matches<TerrainType>(TerrainRules.IsPassable));
            Assert.That(path, Has.Some.Matches<GridPos>(p => p.Y == 4 && p.X == 2), "путь обходит стену снизу");
        }

        [Test]
        public void FindPath_PrefersCheaperRoad()
        {
            MapDefinition map = TestMaps.Parse(
                "H,,,,.",
                ".====.");

            List<GridPos> path = new AStarPathfinder(map).FindPath(new GridPos(0, 0), new GridPos(5, 0), AllExplored(map));

            // Прямо по болоту: 150*4 + 100 = 700. Через дорогу: 105 + 75*3 + 141 = 471.
            Assert.That(PathCost(map, new GridPos(0, 0), path), Is.EqualTo(471));
        }

        [Test]
        public void FindPath_DoesNotCutCornerBetweenTwoImpassable()
        {
            MapDefinition map = TestMaps.Parse(
                "H#.",
                "#..");

            Assert.That(new AStarPathfinder(map).FindPath(new GridPos(0, 0), new GridPos(1, 1), AllExplored(map)), Is.Null);
        }

        [Test]
        public void FindPath_ToImpassableOrOutsideOrSelf_ReturnsNull()
        {
            MapDefinition map = TestMaps.Parse("H.#");
            var pathfinder = new AStarPathfinder(map);
            FogOfWar fog = AllExplored(map);

            Assert.That(pathfinder.FindPath(new GridPos(0, 0), new GridPos(2, 0), fog), Is.Null);
            Assert.That(pathfinder.FindPath(new GridPos(0, 0), new GridPos(5, 0), fog), Is.Null);
            Assert.That(pathfinder.FindPath(new GridPos(0, 0), new GridPos(0, 0), fog), Is.Null);
        }

        [Test]
        public void FindPath_ToUnexploredCell_ReturnsNull()
        {
            MapDefinition map = TestMaps.Parse(TestMaps.GrassRows(5, 1));
            var fog = new FogOfWar(map.Width, map.Height);
            fog.Reveal(new GridPos(0, 0), 2);

            Assert.That(new AStarPathfinder(map).FindPath(new GridPos(0, 0), new GridPos(3, 0), fog), Is.Null);
            Assert.That(new AStarPathfinder(map).FindPath(new GridPos(0, 0), new GridPos(2, 0), fog), Is.Not.Null);
        }

        [Test]
        public void FindPath_DoesNotGoThroughUnexploredCells()
        {
            // Короткий путь по верхнему ряду, но средняя клетка не исследована — путь идёт в обход.
            MapDefinition map = TestMaps.Parse(TestMaps.GrassRows(5, 3));
            var fog = new FogOfWar(map.Width, map.Height);

            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (!(x == 2 && y < 2))
                    fog.Reveal(new GridPos(x, y), 0);

            List<GridPos> path = new AStarPathfinder(map).FindPath(new GridPos(0, 0), new GridPos(4, 0), fog);

            Assert.That(path, Is.Not.Null);
            Assert.That(path, Has.All.Matches<GridPos>(fog.IsExplored));
            Assert.That(path, Has.Some.Matches<GridPos>(p => p.Y == 2));
        }

        [Test]
        public void FindPath_EqualCostAlternatives_IsDeterministic()
        {
            MapDefinition map = TestMaps.Parse(TestMaps.GrassRows(12, 12));
            FogOfWar fog = AllExplored(map);
            var start = new GridPos(0, 0);
            var goal = new GridPos(9, 4);

            List<GridPos> first = new AStarPathfinder(map).FindPath(start, goal, fog);
            var reused = new AStarPathfinder(map);

            for (int i = 0; i < 50; i++)
            {
                Assert.That(new AStarPathfinder(map).FindPath(start, goal, fog), Is.EqualTo(first), "новый экземпляр");
                Assert.That(reused.FindPath(start, goal, fog), Is.EqualTo(first), "переиспользованный экземпляр");
                reused.FindPath(goal, start, fog);
            }
        }

        [Test]
        public void FindPath_EqualCostAlternatives_MatchesReferencePath()
        {
            // Эталон фиксирует правило выбора при равной стоимости: (f, затем h, затем индекс клетки).
            // Изменился порядок — поменяются сохранённые маршруты и повторы; менять только осознанно.
            // Вывод: у цели (4,2) претенденты (3,1) f=446 и (3,2) f=457 → раньше (3,1);
            // у (3,1) — (2,0) f=410 раньше (2,1) f=421; у (2,0) родитель (1,0).
            MapDefinition map = TestMaps.Parse(TestMaps.GrassRows(6, 4));

            List<GridPos> path = new AStarPathfinder(map).FindPath(new GridPos(0, 0), new GridPos(4, 2), AllExplored(map));

            Assert.That(path, Is.EqualTo(new[]
            {
                new GridPos(1, 0), new GridPos(2, 0), new GridPos(3, 1), new GridPos(4, 2)
            }));
        }

        private static FogOfWar AllExplored(MapDefinition map)
        {
            var fog = new FogOfWar(map.Width, map.Height);
            fog.RevealAll();
            return fog;
        }

        private static int PathCost(MapDefinition map, GridPos start, IEnumerable<GridPos> path)
        {
            int total = 0;
            GridPos current = start;

            foreach (GridPos next in path)
            {
                Assert.That(MovementRules.TryGetStepCost(map, null, current, next, out int cost), Is.True);
                total += cost;
                current = next;
            }

            return total;
        }
    }
}

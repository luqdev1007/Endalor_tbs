using System.IO;
using System.Linq;
using Endalor.Core.Map;
using Endalor.Core.Map.Pathfinding;
using Endalor.Core.Map.State;
using Endalor.Core.Tests.Support;
using NUnit.Framework;
using UnityEngine;

namespace Endalor.Core.Tests.Map
{
    public sealed class MapParserTests
    {
        private const string ValidHeader =
            "format: 1\n" +
            "size: 3x3\n" +
            "hero.movePoints: 1500\n" +
            "hero.sight: 5\n" +
            "gold.amount: 500\n" +
            "---\n";

        private const string ValidGrid =
            "H.=\n" +
            ",#~\n" +
            "^$.\n";

        [Test]
        public void Parse_ValidMap_ReadsSizeAndSettings()
        {
            MapDefinition map = MapParser.Parse(ValidHeader + ValidGrid);

            Assert.That(map.Width, Is.EqualTo(3));
            Assert.That(map.Height, Is.EqualTo(3));
            Assert.That(map.Settings.HeroMovePoints, Is.EqualTo(1500));
            Assert.That(map.Settings.HeroSightRadius, Is.EqualTo(5));
            Assert.That(map.Settings.GoldPileAmount, Is.EqualTo(500));
        }

        [Test]
        public void Parse_ValidMap_ReadsAllTerrainSymbols()
        {
            MapDefinition map = MapParser.Parse(ValidHeader + ValidGrid);

            Assert.That(map.GetTerrain(new GridPos(1, 0)), Is.EqualTo(TerrainType.Grass));
            Assert.That(map.GetTerrain(new GridPos(2, 0)), Is.EqualTo(TerrainType.Road));
            Assert.That(map.GetTerrain(new GridPos(0, 1)), Is.EqualTo(TerrainType.Rough));
            Assert.That(map.GetTerrain(new GridPos(1, 1)), Is.EqualTo(TerrainType.Forest));
            Assert.That(map.GetTerrain(new GridPos(2, 1)), Is.EqualTo(TerrainType.Water));
            Assert.That(map.GetTerrain(new GridPos(0, 2)), Is.EqualTo(TerrainType.Rock));
        }

        [Test]
        public void Parse_HeroAndGoldCells_AreGrassWithMarkers()
        {
            MapDefinition map = MapParser.Parse(ValidHeader + ValidGrid);

            Assert.That(map.HeroStart, Is.EqualTo(new GridPos(0, 0)));
            Assert.That(map.GetTerrain(new GridPos(0, 0)), Is.EqualTo(TerrainType.Grass));
            Assert.That(map.GetTerrain(new GridPos(1, 2)), Is.EqualTo(TerrainType.Grass));

            Assert.That(map.Objects.Count, Is.EqualTo(1));
            MapObject gold = map.Objects[0];
            Assert.That(gold.Id, Is.EqualTo(0));
            Assert.That(gold.Type, Is.EqualTo(MapObjectType.Gold));
            Assert.That(gold.Position, Is.EqualTo(new GridPos(1, 2)));
            Assert.That(gold.Amount, Is.EqualTo(500));
            Assert.That(map.GetObjectIdAt(new GridPos(1, 2)), Is.EqualTo(0));
            Assert.That(map.GetObjectIdAt(new GridPos(0, 2)), Is.EqualTo(-1));
        }

        [Test]
        public void Parse_Objects_AreNumberedRowByRow()
        {
            MapDefinition map = TestMaps.Parse(
                "H.$",
                "$.$");

            Assert.That(map.Objects.Select(o => o.Position), Is.EqualTo(new[]
            {
                new GridPos(2, 0), new GridPos(0, 1), new GridPos(2, 1)
            }));
            Assert.That(map.Objects.Select(o => o.Id), Is.EqualTo(new[] { 0, 1, 2 }));
        }

        [Test]
        public void Parse_CommentsBlankLinesCrLfAndBom_AreAccepted()
        {
            string text = "﻿# тестовая карта\r\n\r\n" +
                          ValidHeader.Replace("\n", "\r\n").Replace("size: 3x3", "  size :  3x3  ") +
                          ValidGrid.Replace("\n", "\r\n") + "\r\n\r\n";

            MapDefinition map = MapParser.Parse(text);

            Assert.That(map.Width, Is.EqualTo(3));
            Assert.That(map.GetTerrain(new GridPos(2, 1)), Is.EqualTo(TerrainType.Water));
        }

        [TestCase("")]
        [TestCase("   \n  \n")]
        public void Parse_EmptyText_Throws(string text)
        {
            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(text));
            StringAssert.Contains("пуст", error.Message);
        }

        [Test]
        public void Parse_UnknownSymbol_ReportsLineAndColumn()
        {
            string grid = "H.=\n,x~\n^$.\n";

            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(ValidHeader + grid));

            Assert.That(error.Line, Is.EqualTo(8));
            Assert.That(error.Column, Is.EqualTo(2));
            StringAssert.Contains("'x'", error.Message);
            StringAssert.Contains("строка 8", error.Message);
            StringAssert.Contains("колонка 2", error.Message);
        }

        [Test]
        public void Parse_SpaceInGrid_IsReportedAsUnknownSymbol()
        {
            string grid = "H.=\n,# \n^$.\n";

            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(ValidHeader + grid));

            Assert.That(error.Line, Is.EqualTo(8));
            Assert.That(error.Column, Is.EqualTo(3));
            StringAssert.Contains("U+0020", error.Message);
        }

        [TestCase("H.\n,#~\n^$.\n", 7, "ожидалось 3")]
        [TestCase("H.=.\n,#~\n^$.\n", 7, "ожидалось 3")]
        public void Parse_WrongRowLength_Throws(string grid, int line, string fragment)
        {
            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(ValidHeader + grid));

            Assert.That(error.Line, Is.EqualTo(line));
            StringAssert.Contains(fragment, error.Message);
        }

        [TestCase("H.=\n,#~\n", "найдено 2")]
        [TestCase("H.=\n,#~\n^$.\n...\n", "найдено 4")]
        public void Parse_WrongRowCount_Throws(string grid, string fragment)
        {
            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(ValidHeader + grid));

            StringAssert.Contains("Ожидалось 3 строк", error.Message);
            StringAssert.Contains(fragment, error.Message);
        }

        [Test]
        public void Parse_MissingSeparator_Throws()
        {
            string text = ValidHeader.Replace("---\n", "") ;

            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(text));
            StringAssert.Contains("---", error.Message);
        }

        [TestCase("format")]
        [TestCase("size")]
        [TestCase("hero.movePoints")]
        [TestCase("hero.sight")]
        [TestCase("gold.amount")]
        public void Parse_MissingKey_Throws(string key)
        {
            string header = string.Join("\n", ValidHeader.Split('\n').Where(l => !l.StartsWith(key + ":")));

            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(header + ValidGrid));
            StringAssert.Contains($"«{key}»", error.Message);
        }

        [Test]
        public void Parse_UnknownKey_Throws()
        {
            string text = ValidHeader.Replace("format: 1\n", "format: 1\nhero.speed: 3\n") + ValidGrid;

            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(text));

            Assert.That(error.Line, Is.EqualTo(2));
            StringAssert.Contains("hero.speed", error.Message);
        }

        [Test]
        public void Parse_DuplicateKey_Throws()
        {
            string text = ValidHeader.Replace("format: 1\n", "format: 1\nformat: 1\n") + ValidGrid;

            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(text));

            Assert.That(error.Line, Is.EqualTo(2));
            StringAssert.Contains("повторно", error.Message);
        }

        [Test]
        public void Parse_HeaderLineWithoutColon_Throws()
        {
            string text = ValidHeader.Replace("format: 1\n", "format 1\n") + ValidGrid;

            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(text));

            Assert.That(error.Line, Is.EqualTo(1));
            StringAssert.Contains("ключ: значение", error.Message);
        }

        [TestCase("hero.sight: five", "целым числом")]
        [TestCase("hero.sight: 0", "больше нуля")]
        [TestCase("gold.amount: -5", "больше нуля")]
        [TestCase("hero.movePoints: 200", "самого дорогого шага")]
        public void Parse_InvalidValue_Throws(string line, string fragment)
        {
            string key = line.Substring(0, line.IndexOf(':'));
            string header = string.Join("\n", ValidHeader.Split('\n').Select(l => l.StartsWith(key + ":") ? line : l));

            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(header + ValidGrid));
            StringAssert.Contains(fragment, error.Message);
        }

        [Test]
        public void Parse_UnsupportedFormatVersion_Throws()
        {
            string text = ValidHeader.Replace("format: 1", "format: 2") + ValidGrid;

            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(text));
            StringAssert.Contains("версия формата 2", error.Message);
        }

        [TestCase("size: 3")]
        [TestCase("size: 3x")]
        [TestCase("size: 0x3")]
        [TestCase("size: 300x3")]
        public void Parse_InvalidSize_Throws(string sizeLine)
        {
            string text = ValidHeader.Replace("size: 3x3", sizeLine) + ValidGrid;

            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(text));
            StringAssert.Contains("size", error.Message);
        }

        [Test]
        public void Parse_NoHero_Throws()
        {
            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(ValidHeader + "..=\n,#~\n^$.\n"));
            StringAssert.Contains("нет старта героя", error.Message);
        }

        [Test]
        public void Parse_TwoHeroes_Throws()
        {
            var error = Assert.Throws<MapFormatException>(() => MapParser.Parse(ValidHeader + "H.=\n,#~\n^$H\n"));

            Assert.That(error.Line, Is.EqualTo(9));
            Assert.That(error.Column, Is.EqualTo(3));
            StringAssert.Contains("повторно", error.Message);
        }

        [Test]
        public void Parse_ProjectTestMap_IsValidAndPlayable()
        {
            string path = Path.Combine(Application.dataPath, "_Project/Resources/Data/Maps/test_map_72.txt");
            MapDefinition map = MapParser.Parse(File.ReadAllText(path));

            Assert.That(map.Width, Is.EqualTo(72));
            Assert.That(map.Height, Is.EqualTo(72));
            Assert.That(map.Objects.Count, Is.InRange(8, 12));

            var explored = new FogOfWar(map.Width, map.Height);
            explored.RevealAll();
            var pathfinder = new AStarPathfinder(map);

            foreach (MapObject gold in map.Objects)
                Assert.That(pathfinder.FindPath(map.HeroStart, gold.Position, explored), Is.Not.Null,
                    $"золото {gold.Id} в {gold.Position} недостижимо со старта");
        }
    }
}

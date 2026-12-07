using System.IO;
using System.Linq;
using Endalor.Core.Units;
using NUnit.Framework;
using UnityEngine;

namespace Endalor.Core.Tests.Units
{
    public sealed class UnitCatalogParserTests
    {
        private const string ValidUnit = "{ \"id\": \"U1\", \"tier\": 1, \"hp\": 10, \"attack\": 2, \"size\": 1, \"initiative\": 5 }";

        private static string File(params string[] units) =>
            "{ \"format\": 1, \"units\": [" + string.Join(",", units) + "] }";

        [Test]
        public void Parse_ProjectTestUnits_LoadsThreeUnitsInFileOrder()
        {
            string path = Path.Combine(Application.dataPath, "_Project/Resources/Data/Units/units_test.json");

            UnitCatalog catalog = UnitCatalogParser.Parse(System.IO.File.ReadAllText(path));

            Assert.That(catalog.Units.Select(u => u.Id), Is.EqualTo(new[] { "TestUnit_A", "TestUnit_B", "TestUnit_C" }));
            Assert.That(catalog.Units.Select(u => u.Size), Is.EqualTo(new[] { UnitSize.Small, UnitSize.Medium, UnitSize.Large }));

            UnitDefinition a = catalog.Get("TestUnit_A");
            Assert.That(a.Tier, Is.EqualTo(1));
            Assert.That(a.Hp, Is.EqualTo(10));
            Assert.That(a.Attack, Is.EqualTo(3));
            Assert.That(a.Initiative, Is.EqualTo(12));
            Assert.That((int)catalog.Get("TestUnit_C").Size, Is.EqualTo(4), "размер = число клеток");
        }

        [Test]
        public void Parse_ValidUnit_ReadsAllFields()
        {
            UnitDefinition unit = UnitCatalogParser.Parse(File(ValidUnit)).Get("U1");

            Assert.That(unit.Id, Is.EqualTo("U1"));
            Assert.That(unit.Tier, Is.EqualTo(1));
            Assert.That(unit.Hp, Is.EqualTo(10));
            Assert.That(unit.Attack, Is.EqualTo(2));
            Assert.That(unit.Size, Is.EqualTo(UnitSize.Small));
            Assert.That(unit.Initiative, Is.EqualTo(5));
        }

        [Test]
        public void TryGet_UnknownId_ReturnsFalse()
        {
            UnitCatalog catalog = UnitCatalogParser.Parse(File(ValidUnit));

            Assert.That(catalog.TryGet("Nope", out _), Is.False);
            Assert.Throws<UnitDataException>(() => catalog.Get("Nope"));
        }

        [TestCase("{ \"format\": 2, \"units\": [] }", "format")]
        [TestCase("{ \"units\": [] }", "format")]
        [TestCase("{ \"format\": 1 }", "units")]
        [TestCase("{ \"format\": 1, \"units\": [], \"extra\": 1 }", "extra")]
        [TestCase("{ \"format\": 1, \"units\": [ { \"id\": \"U1\", \"tier\": 1, \"hp\": 10, \"attack\": 2, \"size\": 3, \"initiative\": 5 } ] }", "size")]
        [TestCase("{ \"format\": 1, \"units\": [ { \"id\": \"U1\", \"tier\": 0, \"hp\": 10, \"attack\": 2, \"size\": 1, \"initiative\": 5 } ] }", "tier")]
        [TestCase("{ \"format\": 1, \"units\": [ { \"id\": \"U1\", \"tier\": 1, \"hp\": 0, \"attack\": 2, \"size\": 1, \"initiative\": 5 } ] }", "hp")]
        [TestCase("{ \"format\": 1, \"units\": [ { \"id\": \"U1\", \"tier\": 1, \"hp\": 10, \"attack\": -1, \"size\": 1, \"initiative\": 5 } ] }", "attack")]
        [TestCase("{ \"format\": 1, \"units\": [ { \"id\": \"U1\", \"tier\": 1, \"hp\": 10, \"attack\": 2, \"size\": 1, \"initiative\": 0 } ] }", "initiative")]
        [TestCase("{ \"format\": 1, \"units\": [ { \"id\": \"U1\", \"tier\": 1, \"hp\": 10.5, \"attack\": 2, \"size\": 1, \"initiative\": 5 } ] }", "hp")]
        [TestCase("{ \"format\": 1, \"units\": [ { \"id\": \"U1\", \"tier\": 1, \"hp\": 10, \"attack\": 2, \"size\": 1 } ] }", "initiative")]
        [TestCase("{ \"format\": 1, \"units\": [ { \"id\": \"U1\", \"tier\": 1, \"hp\": 10, \"attack\": 2, \"size\": 1, \"initiative\": 5, \"speed\": 3 } ] }", "speed")]
        [TestCase("{ \"format\": 1, \"units\": [ { \"id\": \"\", \"tier\": 1, \"hp\": 10, \"attack\": 2, \"size\": 1, \"initiative\": 5 } ] }", "id")]
        [TestCase("{ \"format\": 1, \"units\": [ { \"id\": \"bad id\", \"tier\": 1, \"hp\": 10, \"attack\": 2, \"size\": 1, \"initiative\": 5 } ] }", "id")]
        public void Parse_InvalidData_ThrowsWithFieldName(string json, string field)
        {
            var error = Assert.Throws<UnitDataException>(() => UnitCatalogParser.Parse(json));

            Assert.That(error.Message, Does.Contain(field));
        }

        [Test]
        public void Parse_DuplicateId_Throws()
        {
            var error = Assert.Throws<UnitDataException>(() => UnitCatalogParser.Parse(File(ValidUnit, ValidUnit)));

            Assert.That(error.Message, Does.Contain("U1"));
        }

        [Test]
        public void Parse_BrokenJson_ThrowsWithLine()
        {
            var error = Assert.Throws<UnitDataException>(() => UnitCatalogParser.Parse("{\n  \"format\": 1,\n  \"units\": [ {\n}"));

            Assert.That(error.Line, Is.GreaterThan(0));
        }

        [Test]
        public void Parse_ErrorInUnit_ReportsLineAndUnitIndex()
        {
            string json = "{\n\"format\": 1,\n\"units\": [\n" + ValidUnit + ",\n" + ValidUnit.Replace("\"U1\"", "\"U2\"").Replace("\"size\": 1", "\"size\": 5") + "\n] }";

            var error = Assert.Throws<UnitDataException>(() => UnitCatalogParser.Parse(json));

            Assert.That(error.Line, Is.EqualTo(5));
            Assert.That(error.Message, Does.Contain("units[1]"));
        }
    }
}

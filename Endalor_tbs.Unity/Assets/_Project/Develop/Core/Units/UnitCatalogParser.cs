using System.Collections.Generic;
using Endalor.Core.Common.Json;
using Newtonsoft.Json.Linq;

namespace Endalor.Core.Units
{
    /// <summary>
    /// Разбор JSON юнитов (Resources/Data/Units/*.json). Формат:
    /// { "format": 1, "units": [ { "id", "tier", "hp", "attack", "size", "initiative" }, ... ] }.
    /// Все поля обязательны, лишние — ошибка; числа только целые.
    /// </summary>
    public static class UnitCatalogParser
    {
        public const int SupportedFormat = 1;

        private static readonly StrictJson Json = new StrictJson((reason, line, column) => new UnitDataException(reason, line, column));

        public static UnitCatalog Parse(string text)
        {
            JObject root = Json.ParseObject(text);
            Json.AllowOnly(root, "файл", "format", "units");
            Json.RequireInt(root, "файл", "format", SupportedFormat, SupportedFormat);
            JArray array = Json.RequireArray(root, "файл", "units");

            var units = new List<UnitDefinition>(array.Count);
            var byId = new Dictionary<string, UnitDefinition>();

            for (int i = 0; i < array.Count; i++)
            {
                string path = $"units[{i}]";
                JObject item = Json.AsObject(array[i], path);
                UnitDefinition unit = ParseUnit(item, path);

                if (byId.ContainsKey(unit.Id))
                    throw Json.Fail($"{path}: повторный id \"{unit.Id}\"", item);

                units.Add(unit);
                byId.Add(unit.Id, unit);
            }

            return new UnitCatalog(units, byId);
        }

        private static UnitDefinition ParseUnit(JObject item, string path)
        {
            Json.AllowOnly(item, path, "id", "tier", "hp", "attack", "size", "initiative");

            string id = Json.RequireString(item, path, "id");

            if (!IsValidId(id))
                throw Json.Fail($"{path}.id: \"{id}\" — нужны латинские буквы, цифры и '_'", item["id"]);

            int tier = Json.RequireInt(item, path, "tier", 1);
            int hp = Json.RequireInt(item, path, "hp", 1);
            int attack = Json.RequireInt(item, path, "attack", 0);
            int size = Json.RequireInt(item, path, "size", 1, 4);

            if (size != (int)UnitSize.Small && size != (int)UnitSize.Medium && size != (int)UnitSize.Large)
                throw Json.Fail($"{path}.size: {size} — допустимо 1, 2 или 4", item["size"]);

            int initiative = Json.RequireInt(item, path, "initiative", 1);

            return new UnitDefinition(id, tier, hp, attack, (UnitSize)size, initiative);
        }

        private static bool IsValidId(string id)
        {
            if (id.Length == 0)
                return false;

            foreach (char c in id)
            {
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_';

                if (!ok)
                    return false;
            }

            return true;
        }
    }
}

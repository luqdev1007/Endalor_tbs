using System;
using System.Collections.Generic;

namespace Endalor.Core.Units
{
    /// <summary>Набор типов юнитов. Порядок Units — как в файле; поиск по id — через словарь (порядок не нужен).</summary>
    public sealed class UnitCatalog
    {
        private readonly List<UnitDefinition> _units;
        private readonly Dictionary<string, UnitDefinition> _byId;

        internal UnitCatalog(List<UnitDefinition> units, Dictionary<string, UnitDefinition> byId)
        {
            _units = units;
            _byId = byId;
        }

        public IReadOnlyList<UnitDefinition> Units => _units;

        public bool TryGet(string id, out UnitDefinition unit) => _byId.TryGetValue(id ?? string.Empty, out unit);

        public UnitDefinition Get(string id)
        {
            if (TryGet(id, out UnitDefinition unit))
                return unit;

            throw new UnitDataException($"юнит \"{id}\" не найден");
        }
    }
}

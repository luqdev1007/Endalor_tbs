using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace _Project.Develop.Runtime.Infrastructure.DataManagement.Serializer.Migrations
{
    public sealed class SaveMigrator : ISaveMigrator
    {
        private const int FIRST_VERSION = 1;

        private readonly IReadOnlyList<ISaveMigration> _migrations;
        private readonly Dictionary<Type, List<ISaveMigration>> _chains = new Dictionary<Type, List<ISaveMigration>>();

        public SaveMigrator(IReadOnlyList<ISaveMigration> migrations) => _migrations = migrations;

        public int CurrentVersion<TData>() where TData : ISaveData => FIRST_VERSION + ChainFor<TData>().Count;

        public void Migrate<TData>(JObject data, int version) where TData : ISaveData
        {
            List<ISaveMigration> chain = ChainFor<TData>();
            int currentVersion = CurrentVersion<TData>();

            if (version < FIRST_VERSION || version > currentVersion)
                throw new IncompatibleSaveException(
                    $"Save '{typeof(TData).Name}' has version {version}, this build supports {FIRST_VERSION}..{currentVersion}.");

            for (int i = version - FIRST_VERSION; i < chain.Count; i++)
                chain[i].Migrate(data);
        }

        private List<ISaveMigration> ChainFor<TData>() where TData : ISaveData
        {
            if (_chains.TryGetValue(typeof(TData), out List<ISaveMigration> chain))
                return chain;

            chain = BuildChain<TData>();
            _chains.Add(typeof(TData), chain);

            return chain;
        }

        private List<ISaveMigration> BuildChain<TData>() where TData : ISaveData
        {
            List<ISaveMigration> chain = _migrations
                .Where(migration => migration.DataType == typeof(TData))
                .OrderBy(migration => migration.FromVersion)
                .ToList();

            for (int i = 0; i < chain.Count; i++)
            {
                int expectedVersion = FIRST_VERSION + i;

                if (chain[i].FromVersion != expectedVersion)
                    throw new InvalidOperationException(
                        $"Migrations of '{typeof(TData).Name}' must go 1, 2, 3... without gaps: " +
                        $"expected {expectedVersion}, found {chain[i].FromVersion} in {chain[i].GetType().Name}.");
            }

            return chain;
        }
    }
}

using System;
using System.Collections.Generic;

namespace _Project.Develop.Runtime.Infrastructure.DataManagement.Keys
{
    public sealed class SaveKeyProvider : ISaveKeyProvider
    {
        private readonly IReadOnlyDictionary<Type, string> _keysByType;

        public SaveKeyProvider(IReadOnlyDictionary<Type, string> keysByType) => _keysByType = keysByType;

        public string KeyFor<TData>() where TData : ISaveData
        {
            if (_keysByType.TryGetValue(typeof(TData), out string key) == false)
                throw new InvalidOperationException($"Save key for '{typeof(TData).Name}' is not registered.");

            return key;
        }
    }
}

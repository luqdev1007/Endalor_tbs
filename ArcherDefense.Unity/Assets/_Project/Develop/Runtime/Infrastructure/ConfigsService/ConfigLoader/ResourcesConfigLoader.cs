using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Develop.Runtime.Infrastructure.ConfigsService.ConfigLoader
{
    public sealed class ResourcesConfigLoader : IConfigLoader
    {
        private readonly IReadOnlyDictionary<Type, string> _configPaths;

        public ResourcesConfigLoader(IReadOnlyDictionary<Type, string> configPaths)
        {
            _configPaths = configPaths;
        }

        public UniTask<int> CountConfigsAsync(CancellationToken cancellationToken)
        {
            return UniTask.FromResult(_configPaths.Count);
        }

        public async UniTask LoadAsync(Action<Type, object> addConfig, CancellationToken cancellationToken)
        {
            List<UniTask> tasks = new List<UniTask>();

            foreach (KeyValuePair<Type, string> configPath in _configPaths)
                tasks.Add(LoadConfigAsync(
                    configPath.Key,
                    configPath.Value,
                    addConfig,
                    cancellationToken));

            await UniTask.WhenAll(tasks);
        }

        private async UniTask LoadConfigAsync(
            Type type,
            string path,
            Action<Type, object> addConfig,
            CancellationToken cancellationToken)
        {
            UnityEngine.Object result = await Resources
                .LoadAsync<ScriptableObject>(path)
                .ToUniTask(cancellationToken: cancellationToken);

            if (result == null)
                throw new InvalidOperationException(
                    $"Config of type '{type.Name}' is not found in Resources at path '{path}'.");

            addConfig(type, result);
        }
    }
}

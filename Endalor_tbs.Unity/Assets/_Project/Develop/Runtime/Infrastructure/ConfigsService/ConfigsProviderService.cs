using System;
using System.Collections.Generic;
using System.Threading;
using _Project.Develop.Runtime.Infrastructure.ConfigsService.ConfigLoader;
using Cysharp.Threading.Tasks;

namespace _Project.Develop.Runtime.Infrastructure.ConfigsService
{
    public sealed class ConfigsProviderService
    {
        private readonly Dictionary<Type, object> _configs = new();
        private readonly IEnumerable<IConfigLoader> _loaders;

        public ConfigsProviderService(IEnumerable<IConfigLoader> loaders)
        {
            _loaders = loaders;
        }

        public async UniTask LoadAsync(
            IProgress<ConfigsLoadProgress> progress,
            CancellationToken cancellationToken)
        {
            _configs.Clear();

            int total = 0;

            foreach (IConfigLoader loader in _loaders)
                total += await loader.CountConfigsAsync(cancellationToken);

            int loaded = 0;
            progress?.Report(new ConfigsLoadProgress(loaded, total));

            Action<Type, object> addConfig = (type, config) =>
            {
                if (_configs.TryAdd(type, config) == false)
                    throw new InvalidOperationException(
                        $"Duplicate config type '{type.Name}': more than one source provides a config of this type.");

                loaded++;
                progress?.Report(new ConfigsLoadProgress(loaded, total));
            };

            List<UniTask> tasks = new List<UniTask>();

            foreach (IConfigLoader loader in _loaders)
                tasks.Add(loader.LoadAsync(addConfig, cancellationToken));

            await UniTask.WhenAll(tasks);
        }

        public T GetConfig<T>() where T : class
        {
            if (_configs.TryGetValue(typeof(T), out object config) == false)
                throw new InvalidOperationException(
                    $"Config of type '{typeof(T).Name}' is not loaded. " +
                    "Ensure LoadAsync has completed and one of the loaders provides this config.");

            return (T)config;
        }
    }
}

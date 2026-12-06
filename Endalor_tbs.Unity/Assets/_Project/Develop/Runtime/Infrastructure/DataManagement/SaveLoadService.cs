using System;
using System.Threading;
using _Project.Develop.Runtime.Infrastructure.DataManagement.Keys;
using _Project.Develop.Runtime.Infrastructure.DataManagement.Repository;
using _Project.Develop.Runtime.Infrastructure.DataManagement.Serializer;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Develop.Runtime.Infrastructure.DataManagement
{
    public sealed class SaveLoadService
    {
        private readonly IDataRepository _repository;
        private readonly ISaveSerializer _serializer;
        private readonly ISaveKeyProvider _keys;

        public SaveLoadService(IDataRepository repository, ISaveSerializer serializer, ISaveKeyProvider keys)
        {
            _repository = repository;
            _serializer = serializer;
            _keys = keys;
        }

        public async UniTask<(bool IsLoaded, TData Data)> TryLoadAsync<TData>(CancellationToken cancellationToken)
            where TData : ISaveData
        {
            string key = _keys.KeyFor<TData>();
            (bool isLoaded, TData data) = await TryReadAsync<TData>(key, cancellationToken);

            if (isLoaded)
                return (true, data);

            if (await _repository.RestoreBackupAsync(key) == false)
                return (false, default);

            Debug.LogWarning($"Save '{key}' restored from backup.");

            return await TryReadAsync<TData>(key, cancellationToken);
        }

        public UniTask SaveAsync<TData>(TData data) where TData : ISaveData
        {
            string content = _serializer.Serialize(data);

            return _repository.WriteAsync(_keys.KeyFor<TData>(), content);
        }

        public UniTask<bool> ExistsAsync<TData>(CancellationToken cancellationToken) where TData : ISaveData =>
            _repository.ExistsAsync(_keys.KeyFor<TData>(), cancellationToken);

        public UniTask RemoveAsync<TData>() where TData : ISaveData =>
            _repository.RemoveAsync(_keys.KeyFor<TData>());

        private async UniTask<(bool IsLoaded, TData Data)> TryReadAsync<TData>(string key, CancellationToken cancellationToken)
            where TData : ISaveData
        {
            string content = await _repository.ReadAsync(key, cancellationToken);

            if (content == null)
                return (false, default);

            try
            {
                return (true, _serializer.Deserialize<TData>(content));
            }
            catch (Exception exception) when (exception is not IncompatibleSaveException)
            {
                Debug.LogError($"Save '{key}' is corrupted. {exception}");
                return (false, default);
            }
        }
    }
}

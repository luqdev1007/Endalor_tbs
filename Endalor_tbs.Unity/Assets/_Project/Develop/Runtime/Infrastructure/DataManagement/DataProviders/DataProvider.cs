using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace _Project.Develop.Runtime.Infrastructure.DataManagement.DataProviders
{
    public sealed class DataProvider<TData> : IDataProvider where TData : ISaveData, new()
    {
        private readonly SaveLoadService _saveLoadService;
        private readonly IReadOnlyList<IDataHandler<TData>> _handlers;

        private TData _data;
        private bool _isLoaded;

        public DataProvider(SaveLoadService saveLoadService, IReadOnlyList<IDataHandler<TData>> handlers)
        {
            _saveLoadService = saveLoadService;
            _handlers = handlers;
        }

        public async UniTask LoadAsync(CancellationToken cancellationToken)
        {
            (bool isLoaded, TData loadedData) = await _saveLoadService.TryLoadAsync<TData>(cancellationToken);

            _data = isLoaded ? loadedData : new TData();
            PushToHandlers();
            _isLoaded = true;
        }

        public UniTask SaveAsync()
        {
            if (_isLoaded == false)
                return UniTask.CompletedTask;

            PullFromHandlers();

            return _saveLoadService.SaveAsync(_data);
        }

        public UniTask ResetAsync()
        {
            _data = new TData();
            PushToHandlers();
            _isLoaded = true;

            return SaveAsync();
        }

        public UniTask<bool> ExistsAsync(CancellationToken cancellationToken) =>
            _saveLoadService.ExistsAsync<TData>(cancellationToken);

        private void PushToHandlers()
        {
            foreach (IDataHandler<TData> handler in _handlers)
                handler.ReadFrom(_data);
        }

        private void PullFromHandlers()
        {
            foreach (IDataHandler<TData> handler in _handlers)
                handler.WriteTo(_data);
        }
    }
}

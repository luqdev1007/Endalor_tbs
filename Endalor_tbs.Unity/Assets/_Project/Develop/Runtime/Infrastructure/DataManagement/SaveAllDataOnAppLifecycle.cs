using System;
using System.Collections.Generic;
using _Project.Develop.Runtime.Infrastructure.ApplicationStatus;
using _Project.Develop.Runtime.Infrastructure.DataManagement.DataProviders;
using Cysharp.Threading.Tasks;
using VContainer.Unity;

namespace _Project.Develop.Runtime.Infrastructure.DataManagement
{
    public sealed class SaveAllDataOnAppLifecycle : IInitializable, IDisposable
    {
        private readonly IApplicationLifecycleNotifier _notifier;
        private readonly IReadOnlyList<IDataProvider> _dataProviders;

        public SaveAllDataOnAppLifecycle(IApplicationLifecycleNotifier notifier, IReadOnlyList<IDataProvider> dataProviders)
        {
            _notifier = notifier;
            _dataProviders = dataProviders;
        }

        public void Initialize()
        {
            _notifier.ApplicationPaused += OnApplicationPaused;
            _notifier.ApplicationQuit += OnApplicationQuit;
        }

        public void Dispose()
        {
            _notifier.ApplicationPaused -= OnApplicationPaused;
            _notifier.ApplicationQuit -= OnApplicationQuit;
        }

        private void OnApplicationPaused(bool isPaused)
        {
            if (isPaused)
                SaveAll();
        }

        private void OnApplicationQuit() => SaveAll();

        private void SaveAll()
        {
            foreach (IDataProvider dataProvider in _dataProviders)
                dataProvider.SaveAsync().Forget();
        }
    }
}

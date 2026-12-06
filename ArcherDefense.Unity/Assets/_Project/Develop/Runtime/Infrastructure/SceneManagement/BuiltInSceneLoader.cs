using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace _Project.Develop.Runtime.Infrastructure.SceneManagement
{
    public sealed class BuiltInSceneLoader : ISceneLoader, IDisposable
    {
        private IDisposable _registrationsWindow;

        public async UniTask<Scene> LoadAsync(
            string sceneKey,
            CancellationToken cancellationToken,
            Action<IContainerBuilder> extraRegistrations = null,
            IProgress<float> progress = null)
        {
            if (extraRegistrations == null)
            {
                await SceneManager
                    .LoadSceneAsync(sceneKey, LoadSceneMode.Additive)
                    .ToUniTask(progress, cancellationToken: cancellationToken);

                return SceneManager.GetSceneByName(sceneKey);
            }

            // Окно живёт, пока сцена активируется внутри await — её скоуп заберёт регистрации в своём Awake
            _registrationsWindow = LifetimeScope.Enqueue(extraRegistrations);

            try
            {
                await SceneManager
                    .LoadSceneAsync(sceneKey, LoadSceneMode.Additive)
                    .ToUniTask(progress, cancellationToken: cancellationToken);

                return SceneManager.GetSceneByName(sceneKey);
            }
            finally
            {
                CloseRegistrationsWindow();
            }
        }

        public UniTask UnloadAsync(string sceneKey) => SceneManager.UnloadSceneAsync(sceneKey).ToUniTask();

        // Выход из Play посреди загрузки: await не продолжится, а очередь Enqueue статическая
        public void Dispose() => CloseRegistrationsWindow();

        private void CloseRegistrationsWindow()
        {
            _registrationsWindow?.Dispose();
            _registrationsWindow = null;
        }
    }
}

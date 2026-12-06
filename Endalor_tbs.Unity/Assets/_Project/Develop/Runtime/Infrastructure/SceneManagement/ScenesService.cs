using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;

namespace _Project.Develop.Runtime.Infrastructure.SceneManagement
{
    public sealed class ScenesService
    {
        private readonly ISceneLoader _sceneLoader;
        private readonly string _bufferSceneKey;
        private readonly List<LoadedScene> _loadedScenes = new();
        private readonly List<Scene> _unmanagedScenes = new();
        private bool _unmanagedScenesCaptured;

        public ScenesService(ISceneLoader sceneLoader, string bufferSceneKey)
        {
            _sceneLoader = sceneLoader;
            _bufferSceneKey = bufferSceneKey;
        }

        public async UniTask<Scene> SwitchToAsync(
            string sceneKey,
            CancellationToken cancellationToken,
            IInputSceneArgs sceneArgs = null,
            IProgress<float> progress = null)
        {
            CaptureUnmanagedScenesOnce();

            await SwitchInternalAsync(_bufferSceneKey, cancellationToken, null, null);

            cancellationToken.ThrowIfCancellationRequested();

            return await SwitchInternalAsync(sceneKey, cancellationToken, sceneArgs, progress);
        }

        public async UniTask<Scene> LoadAdditiveAsync(
            string sceneKey,
            CancellationToken cancellationToken,
            IInputSceneArgs sceneArgs = null,
            IProgress<float> progress = null)
        {
            int index = IndexOf(sceneKey);

            if (index >= 0)
            {
                Debug.LogWarning($"Scene {sceneKey} is already loaded");
                return _loadedScenes[index].Scene;
            }

            Scene scene = await _sceneLoader.LoadAsync(
                sceneKey, cancellationToken, ToExtraRegistrations(sceneArgs), progress);

            _loadedScenes.Add(new LoadedScene(sceneKey, scene));

            return scene;
        }

        public async UniTask UnloadAsync(string sceneKey)
        {
            int index = IndexOf(sceneKey);

            if (index < 0)
                return;

            _loadedScenes.RemoveAt(index);
            await _sceneLoader.UnloadAsync(sceneKey);
        }

        private async UniTask<Scene> SwitchInternalAsync(
            string sceneKey,
            CancellationToken cancellationToken,
            IInputSceneArgs sceneArgs,
            IProgress<float> progress)
        {
            Scene scene = await _sceneLoader.LoadAsync(
                sceneKey, cancellationToken, ToExtraRegistrations(sceneArgs), progress);

            _loadedScenes.Add(new LoadedScene(sceneKey, scene));

            SceneManager.SetActiveScene(scene);

            for (int i = _loadedScenes.Count - 1; i >= 0; i--)
            {
                if (_loadedScenes[i].Key == sceneKey)
                    continue;

                string unloadKey = _loadedScenes[i].Key;
                _loadedScenes.RemoveAt(i);
                await _sceneLoader.UnloadAsync(unloadKey);
            }

            await UnloadUnmanagedScenesAsync();

            return scene;
        }

        private void CaptureUnmanagedScenesOnce()
        {
            if (_unmanagedScenesCaptured)
                return;

            _unmanagedScenesCaptured = true;

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);

                if (scene.isLoaded && IsTracked(scene) == false)
                    _unmanagedScenes.Add(scene);
            }
        }

        private async UniTask UnloadUnmanagedScenesAsync()
        {
            for (int i = _unmanagedScenes.Count - 1; i >= 0; i--)
            {
                Scene scene = _unmanagedScenes[i];
                _unmanagedScenes.RemoveAt(i);

                if (scene.isLoaded)
                    await SceneManager.UnloadSceneAsync(scene).ToUniTask();
            }
        }

        private bool IsTracked(Scene scene)
        {
            foreach (LoadedScene loadedScene in _loadedScenes)
                if (loadedScene.Scene == scene)
                    return true;

            return false;
        }

        private int IndexOf(string sceneKey)
        {
            for (int i = 0; i < _loadedScenes.Count; i++)
                if (_loadedScenes[i].Key == sceneKey)
                    return i;

            return -1;
        }

        private static Action<IContainerBuilder> ToExtraRegistrations(IInputSceneArgs sceneArgs)
        {
            if (sceneArgs == null)
                return null;

            return builder => builder.RegisterInstance(sceneArgs).As(sceneArgs.GetType());
        }

        private readonly struct LoadedScene
        {
            public readonly string Key;
            public readonly Scene Scene;

            public LoadedScene(string key, Scene scene)
            {
                Key = key;
                Scene = scene;
            }
        }
    }
}

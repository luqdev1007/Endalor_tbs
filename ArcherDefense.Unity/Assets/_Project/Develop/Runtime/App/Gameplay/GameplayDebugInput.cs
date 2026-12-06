using _Project.Develop.Runtime.App.Navigation;
using _Project.Develop.Runtime.Infrastructure.SceneManagement;
using _Project.Develop.Runtime.Meta.Features.Progress;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace _Project.Develop.Runtime.App.Gameplay
{
    public sealed class GameplayDebugInput : ITickable
    {
        // Временно: заглушка карты уровня, пока карта не приедет своей сценой
        private const string LEVEL_MAP_STUB_SCENE_KEY = "LevelMapStub";

        private readonly GameNavigation _gameNavigation;
        private readonly PlayerProgressService _playerProgress;
        private readonly GameplayInputSceneArgs _sceneArgs;
        private readonly ScenesService _scenesService;

        public GameplayDebugInput(
            GameNavigation gameNavigation,
            PlayerProgressService playerProgress,
            GameplayInputSceneArgs sceneArgs,
            ScenesService scenesService)
        {
            _gameNavigation = gameNavigation;
            _playerProgress = playerProgress;
            _sceneArgs = sceneArgs;
            _scenesService = scenesService;
        }

        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return;

            if (keyboard.spaceKey.wasPressedThisFrame)
                _gameNavigation.OpenMainMenu();

            if (keyboard.vKey.wasPressedThisFrame)
                CompleteLevel();

            if (keyboard.mKey.wasPressedThisFrame)
                _scenesService.LoadAdditiveAsync(LEVEL_MAP_STUB_SCENE_KEY, Application.exitCancellationToken).Forget();

            if (keyboard.nKey.wasPressedThisFrame)
                _scenesService.UnloadAsync(LEVEL_MAP_STUB_SCENE_KEY).Forget();
        }

        private void CompleteLevel()
        {
            _playerProgress.CompleteLevel(_sceneArgs.Level);

            Debug.Log($"Победа: уровень {_sceneArgs.Level} пройден, следующий {_playerProgress.CurrentLevel}");

            _gameNavigation.OpenMainMenu();
        }
    }
}

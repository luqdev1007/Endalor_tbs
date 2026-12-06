using _Project.Develop.Runtime.App.Common;
using _Project.Develop.Runtime.App.Navigation;
using UnityEngine;
using VContainer.Unity;

namespace _Project.Develop.Runtime.App.MainMenu
{
    /// <summary>
    /// Временно: кнопка входа в прототип стратегической карты, пока в меню нет настоящего UI (refactor_notes).
    /// </summary>
    public sealed class MainMenuMapPrototypeButton : IStartable
    {
        private readonly SceneViewRoot _viewRoot;
        private readonly GameNavigation _gameNavigation;

        public MainMenuMapPrototypeButton(SceneViewRoot viewRoot, GameNavigation gameNavigation)
        {
            _viewRoot = viewRoot;
            _gameNavigation = gameNavigation;
        }

        public void Start()
        {
            RuntimeUi.CreateEventSystem(_viewRoot.Root);
            Canvas canvas = RuntimeUi.CreateCanvas("MainMenuPrototypeUi", _viewRoot.Root);

            var button = RuntimeUi.CreateButton(canvas.transform, "OpenWorldMapButton", "Карта (прототип)",
                _gameNavigation.OpenWorldMap);
            RuntimeUi.Place((RectTransform)button.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 90f));
        }
    }
}

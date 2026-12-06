using _Project.Develop.Runtime.App.Common;
using _Project.Develop.Runtime.App.Navigation;
using UnityEngine;

namespace _Project.Develop.Runtime.App.WorldMap
{
    /// <summary>HUD карты. Сейчас — только выход в меню; день, очки и золото добавятся на этапе HUD.</summary>
    public sealed class WorldMapHud
    {
        private readonly SceneViewRoot _viewRoot;
        private readonly GameNavigation _gameNavigation;

        public WorldMapHud(SceneViewRoot viewRoot, GameNavigation gameNavigation)
        {
            _viewRoot = viewRoot;
            _gameNavigation = gameNavigation;
        }

        public Canvas Canvas { get; private set; }

        public void Build()
        {
            RuntimeUi.CreateEventSystem(_viewRoot.Root);
            Canvas canvas = RuntimeUi.CreateCanvas("WorldMapHud", _viewRoot.Root);
            Canvas = canvas;

            var menuButton = RuntimeUi.CreateButton(canvas.transform, "MenuButton", "В меню", _gameNavigation.OpenMainMenu);
            RuntimeUi.Place((RectTransform)menuButton.transform, new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(200f, 64f));
        }
    }
}

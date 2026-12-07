using _Project.Develop.Runtime.App.WorldMap.Hero;
using _Project.Develop.Runtime.App.WorldMap.Route;
using Endalor.Core.Common;
using Endalor.Core.Map;
using Endalor.Core.Map.Commands;
using Endalor.Core.Map.Pathfinding;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Develop.Runtime.App.WorldMap.Input
{
    /// <summary>
    /// Ввод по карте. ЛКМ по клетке: первый клик — показать путь, повторный по той же клетке — идти, по другой — новый путь;
    /// клик по герою — снова показать сохранённый маршрут. Во время движения ЛКМ или пробел — стоп (маршрут сохраняется).
    /// Пробел, когда герой стоит, — идти по показанному: сохранённый маршрут продолжается без пересчёта (ResumeHeroCommand),
    /// новый путь — MoveHeroCommand. Перетаскивание (камера) кликом не считается.
    /// </summary>
    public sealed class MapInputController
    {
        private readonly MapPointer _pointer;
        private readonly Camera _camera;
        private readonly MapGridLayout _layout;
        private readonly MapSession _session;
        private readonly HeroMovementDriver _driver;
        private readonly RoutePreviewView _preview;

        public MapInputController(MapPointer pointer, Camera camera, MapGridLayout layout, MapSession session,
            HeroMovementDriver driver, RoutePreviewView preview)
        {
            _pointer = pointer;
            _camera = camera;
            _layout = layout;
            _session = session;
            _driver = driver;
            _preview = preview;
        }

        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                OnSpace();

            if (_pointer.LeftClicked)
                OnLeftClick();
        }

        private void OnSpace()
        {
            if (_driver.IsBusy)
            {
                _driver.RequestStop();
                return;
            }

            if (_preview.HasRoute)
                GoAlongShownRoute();
        }

        private void OnLeftClick()
        {
            if (_driver.IsBusy)
            {
                _driver.RequestStop();
                return;
            }

            if (!_layout.TryRaycastCell(_camera.ScreenPointToRay(_pointer.Position), out GridPos cell))
                return;

            if (_preview.HasRoute && _preview.Target == cell)
            {
                GoAlongShownRoute();
                return;
            }

            if (cell == _session.State.HeroPosition)
            {
                _preview.ShowStoredRoute();
                return;
            }

            RoutePlan plan = _session.PlanRoute(cell);

            if (plan == null)
                _preview.ShowNoPath(cell);
            else
                _preview.Show(plan);
        }

        private void GoAlongShownRoute()
        {
            ICommand command = _preview.IsStoredRoute
                ? new ResumeHeroCommand()
                : (ICommand)new MoveHeroCommand(_preview.Target);

            CommandResult result = _session.Execute(command);

            if (!result.IsSuccess)
                Debug.LogWarning($"{command} отклонена: {result.Error}");
        }
    }
}

using _Project.Develop.Runtime.App.WorldMap.Hero;
using _Project.Develop.Runtime.App.WorldMap.Route;
using Endalor.Core.Common;
using Endalor.Core.Map;
using Endalor.Core.Map.Commands;
using Endalor.Core.Map.Pathfinding;
using UnityEngine;

namespace _Project.Develop.Runtime.App.WorldMap.Input
{
    /// <summary>
    /// ЛКМ по клетке: первый клик — показать путь, повторный по той же клетке — идти, по другой — новый путь.
    /// Клик во время движения — остановка. Перетаскивание (камера) кликом не считается.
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
            if (!_pointer.LeftClicked)
                return;

            if (_driver.IsBusy)
            {
                _driver.RequestStop();
                return;
            }

            if (!_layout.TryRaycastCell(_camera.ScreenPointToRay(_pointer.Position), out GridPos cell))
                return;

            if (_preview.HasRoute && _preview.Target == cell)
            {
                CommandResult result = _session.Execute(new MoveHeroCommand(cell));

                if (!result.IsSuccess)
                    Debug.LogWarning($"Движение отклонено: {result.Error}");

                return;
            }

            if (cell == _session.State.HeroPosition)
            {
                _preview.Clear();
                return;
            }

            RoutePlan plan = _session.PlanRoute(cell);

            if (plan == null)
                _preview.ShowNoPath(cell);
            else
                _preview.Show(plan);
        }
    }
}

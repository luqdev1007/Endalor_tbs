using System.Threading;
using _Project.Develop.Runtime.App.WorldMap.CameraControl;
using _Project.Develop.Runtime.App.WorldMap.Terrain;
using _Project.Develop.Runtime.Infrastructure.Flow;
using _Project.Develop.Runtime.Infrastructure.SceneTransitions;
using Cysharp.Threading.Tasks;
using Endalor.Core.Map;
using UnityEngine;

namespace _Project.Develop.Runtime.App.WorldMap
{
    /// <summary>Запуск сцены карты: строит вид после того, как сцена стала активной.</summary>
    public sealed class WorldMapBootstrap : ISceneBootstrap
    {
        private readonly MapSession _session;
        private readonly MapTerrainView _terrainView;
        private readonly WorldMapHud _hud;
        private readonly StrategyCameraController _camera;
        private readonly MapGridLayout _layout;
        private readonly WorldMapLoop _loop;

        public WorldMapBootstrap(
            MapSession session,
            MapTerrainView terrainView,
            WorldMapHud hud,
            StrategyCameraController camera,
            MapGridLayout layout,
            WorldMapLoop loop)
        {
            _session = session;
            _terrainView = terrainView;
            _hud = hud;
            _camera = camera;
            _layout = layout;
            _loop = loop;
        }

        public UniTask InitializeAsync(IFlowProgress progress, CancellationToken cancellationToken)
        {
            _terrainView.Build();
            _hud.Build();
            _camera.SnapTo(_layout.CellToWorld(_session.State.HeroPosition));
            progress.Report(1f);
            return UniTask.CompletedTask;
        }

        public void Run()
        {
            _loop.Begin();
            Debug.Log($"Карта {_session.Map.Width}x{_session.Map.Height} запущена, день {_session.State.Day}");
        }
    }
}

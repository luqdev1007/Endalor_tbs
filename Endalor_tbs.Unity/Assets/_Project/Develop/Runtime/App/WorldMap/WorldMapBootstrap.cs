using System.Threading;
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
        private readonly Camera _camera;
        private readonly MapGridLayout _layout;

        public WorldMapBootstrap(
            MapSession session,
            MapTerrainView terrainView,
            WorldMapHud hud,
            Camera camera,
            MapGridLayout layout)
        {
            _session = session;
            _terrainView = terrainView;
            _hud = hud;
            _camera = camera;
            _layout = layout;
        }

        public UniTask InitializeAsync(IFlowProgress progress, CancellationToken cancellationToken)
        {
            _terrainView.Build();
            _hud.Build();
            LookAtHero();
            progress.Report(1f);
            return UniTask.CompletedTask;
        }

        public void Run()
        {
            Debug.Log($"Карта {_session.Map.Width}x{_session.Map.Height} запущена, день {_session.State.Day}");
        }

        // Временно: до контроллера камеры (этап 3) — неподвижный вид на героя под 50°.
        private void LookAtHero()
        {
            Vector3 target = _layout.CellToWorld(_session.State.HeroPosition);
            Quaternion rotation = Quaternion.Euler(50f, 0f, 0f);
            _camera.transform.SetPositionAndRotation(target - rotation * Vector3.forward * 22f, rotation);
        }
    }
}

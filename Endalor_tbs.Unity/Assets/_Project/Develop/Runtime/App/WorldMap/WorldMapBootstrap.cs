using System.Threading;
using _Project.Develop.Runtime.App.WorldMap.CameraControl;
using _Project.Develop.Runtime.App.WorldMap.Fog;
using _Project.Develop.Runtime.App.WorldMap.Hero;
using _Project.Develop.Runtime.App.WorldMap.Landscape;
using _Project.Develop.Runtime.App.WorldMap.Objects;
using _Project.Develop.Runtime.App.WorldMap.Route;
using _Project.Develop.Runtime.App.WorldMap.Terrain;
using _Project.Develop.Runtime.App.WorldMap.Ui;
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
        private readonly WorldMapViewConfig _config;
        private readonly LandscapeTerrainView _landscape;
        private readonly LandscapeDecorView _decor;
        private readonly DrapedFogView _drapedFog;
        private readonly MapTerrainView _terrainView;
        private readonly FogView _fogView;
        private readonly MapObjectsView _objectsView;
        private readonly TileTooltipView _tooltip;
        private readonly WorldMapHud _hud;
        private readonly StrategyCameraController _camera;
        private readonly MapGridLayout _layout;
        private readonly WorldMapLoop _loop;
        private readonly HeroView _hero;
        private readonly HeroMovementDriver _driver;
        private readonly RoutePreviewView _routePreview;

        public WorldMapBootstrap(
            MapSession session,
            WorldMapViewConfig config,
            LandscapeTerrainView landscape,
            LandscapeDecorView decor,
            DrapedFogView drapedFog,
            MapTerrainView terrainView,
            FogView fogView,
            MapObjectsView objectsView,
            TileTooltipView tooltip,
            WorldMapHud hud,
            StrategyCameraController camera,
            MapGridLayout layout,
            WorldMapLoop loop,
            HeroView hero,
            HeroMovementDriver driver,
            RoutePreviewView routePreview)
        {
            _session = session;
            _config = config;
            _landscape = landscape;
            _decor = decor;
            _drapedFog = drapedFog;
            _terrainView = terrainView;
            _fogView = fogView;
            _objectsView = objectsView;
            _tooltip = tooltip;
            _hud = hud;
            _camera = camera;
            _layout = layout;
            _loop = loop;
            _hero = hero;
            _driver = driver;
            _routePreview = routePreview;
        }

        public UniTask InitializeAsync(IFlowProgress progress, CancellationToken cancellationToken)
        {
            if (_config.Style == WorldMapVisualStyle.Landscape)
            {
                _landscape.Build();
                _decor.Build();
                _drapedFog.Build();
            }
            else
            {
                _terrainView.Build();
                _fogView.Build();
            }

            _objectsView.Build();
            _hud.Build();
            _hero.Build(_session.State.HeroPosition);
            _driver.Initialize();
            _routePreview.Build(_hud.Canvas);
            _routePreview.ShowStoredRoute();
            _tooltip.Build(_hud.Canvas);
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

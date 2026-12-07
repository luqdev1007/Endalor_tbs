using _Project.Develop.Runtime.App.Common;
using _Project.Develop.Runtime.App.WorldMap.CameraControl;
using _Project.Develop.Runtime.App.WorldMap.Fog;
using _Project.Develop.Runtime.App.WorldMap.Hero;
using _Project.Develop.Runtime.App.WorldMap.Input;
using _Project.Develop.Runtime.App.WorldMap.Landscape;
using _Project.Develop.Runtime.App.WorldMap.Objects;
using _Project.Develop.Runtime.App.WorldMap.Route;
using _Project.Develop.Runtime.App.WorldMap.Terrain;
using _Project.Develop.Runtime.App.WorldMap.Ui;
using _Project.Develop.Runtime.Infrastructure.SceneTransitions;
using Endalor.Core.Common;
using Endalor.Core.Map;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace _Project.Develop.Runtime.App.WorldMap
{
    /// <summary>
    /// Скоуп сцены карты. Ядро (MapSession) регистрируется здесь же обычными типами —
    /// Core про VContainer не знает. Объекты вида создаются кодом как дочерние этого объекта.
    /// </summary>
    public sealed class WorldMapLifetimeScope : LifetimeScope
    {
        [SerializeField] private WorldMapViewConfig _config;
        [SerializeField] private Camera _camera;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance(_config);
            builder.RegisterInstance(_camera);
            builder.RegisterInstance(new SceneViewRoot(transform));

            InstallCore(builder);
            InstallView(builder);

            builder.Register<ISceneBootstrap, WorldMapBootstrap>(Lifetime.Singleton);
        }

        private void InstallCore(IContainerBuilder builder)
        {
            builder.Register<UnityEventBus>(Lifetime.Singleton).AsSelf().As<IEventBus>();
            builder.Register(_ => MapDefinitionLoader.Load(_config.MapResourcePath), Lifetime.Singleton);
            builder.Register<MapSession>(Lifetime.Singleton);
        }

        private static void InstallView(IContainerBuilder builder)
        {
            builder.Register<MapGridLayout>(Lifetime.Singleton);
            builder.Register<MapHeightField>(Lifetime.Singleton);
            builder.Register<MapSurface>(Lifetime.Singleton);
            builder.Register<LandscapeTerrainView>(Lifetime.Singleton);
            builder.Register<LandscapeDecorView>(Lifetime.Singleton);
            builder.Register<DrapedFogView>(Lifetime.Singleton);
            builder.Register<MapTerrainView>(Lifetime.Singleton);
            builder.Register<FogView>(Lifetime.Singleton);
            builder.Register<MapObjectsView>(Lifetime.Singleton);
            builder.Register<TileTooltipView>(Lifetime.Singleton);
            builder.Register<WorldMapHud>(Lifetime.Singleton);
            builder.Register<MapPointer>(Lifetime.Singleton);
            builder.Register<StrategyCameraController>(Lifetime.Singleton);
            builder.Register<HeroView>(Lifetime.Singleton);
            builder.Register<HeroMovementDriver>(Lifetime.Singleton);
            builder.Register<RoutePreviewView>(Lifetime.Singleton);
            builder.Register<MapInputController>(Lifetime.Singleton);
            builder.RegisterEntryPoint<WorldMapLoop>().AsSelf();
        }
    }
}

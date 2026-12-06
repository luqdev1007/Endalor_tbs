using _Project.Develop.Runtime.App.Common;
using _Project.Develop.Runtime.App.WorldMap.CameraControl;
using _Project.Develop.Runtime.App.WorldMap.Input;
using _Project.Develop.Runtime.App.WorldMap.Terrain;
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
            builder.Register<MapTerrainView>(Lifetime.Singleton);
            builder.Register<WorldMapHud>(Lifetime.Singleton);
            builder.Register<MapPointer>(Lifetime.Singleton);
            builder.Register<StrategyCameraController>(Lifetime.Singleton);
            builder.RegisterEntryPoint<WorldMapLoop>().AsSelf();
        }
    }
}

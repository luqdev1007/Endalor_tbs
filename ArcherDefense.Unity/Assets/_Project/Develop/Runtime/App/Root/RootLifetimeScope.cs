using System;
using System.Collections.Generic;
using _Project.Develop.Runtime.App.Navigation;
using _Project.Develop.Runtime.Infrastructure.ApplicationStatus;
using _Project.Develop.Runtime.Infrastructure.ConfigsService;
using _Project.Develop.Runtime.Infrastructure.ConfigsService.ConfigLoader;
using _Project.Develop.Runtime.Infrastructure.DataManagement;
using _Project.Develop.Runtime.Infrastructure.DataManagement.DataProviders;
using _Project.Develop.Runtime.Infrastructure.DataManagement.Keys;
using _Project.Develop.Runtime.Infrastructure.DataManagement.Repository;
using _Project.Develop.Runtime.Infrastructure.DataManagement.Serializer;
using _Project.Develop.Runtime.Infrastructure.DataManagement.Serializer.Migrations;
using _Project.Develop.Runtime.Infrastructure.Flow;
using _Project.Develop.Runtime.Infrastructure.SceneManagement;
using _Project.Develop.Runtime.Infrastructure.SceneTransitions;
using _Project.Develop.Runtime.Meta.Features.Economy;
using _Project.Develop.Runtime.Meta.Features.Progress;
using _Project.Develop.Runtime.Meta.SaveData;
using VContainer;
using VContainer.Unity;

namespace _Project.Develop.Runtime.App.Root
{
    public class RootLifetimeScope : LifetimeScope
    {
        private const string BUFFER_SCENE_KEY = "Empty";

        protected override void Configure(IContainerBuilder builder)
        {
            InstallSceneLoading(builder);
            InstallFlow(builder);
            InstallNavigation(builder);
            InstallConfigs(builder);
            InstallSaveLoad(builder);
            InstallMeta(builder);
            InstallApplicationStatus(builder);
        }

        private void InstallSceneLoading(IContainerBuilder builder)
        {
            builder.Register<ISceneLoader, BuiltInSceneLoader>(Lifetime.Singleton);
            builder.Register<ScenesService>(Lifetime.Singleton).WithParameter("bufferSceneKey", BUFFER_SCENE_KEY);
        }

        private void InstallFlow(IContainerBuilder builder)
        {
            builder.Register<FlowRunner>(Lifetime.Singleton);
            builder.Register<FlowProgressLog>(Lifetime.Singleton);
        }

        private void InstallNavigation(IContainerBuilder builder)
        {
            builder.Register<GameTransitionService>(Lifetime.Singleton);
            builder.Register<GameNavigation>(Lifetime.Singleton);
        }

        private void InstallApplicationStatus(IContainerBuilder builder)
        {
            builder.RegisterComponentOnNewGameObject<ApplicationLifecycleNotifier>(Lifetime.Singleton)
                .DontDestroyOnLoad()
                .As<IApplicationLifecycleNotifier>();
        }

        private void InstallMeta(IContainerBuilder builder)
        {
            builder.Register<WalletService>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<PlayerProgressService>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
        }

        private void InstallConfigs(IContainerBuilder builder)
        {
            builder.Register<ConfigsProviderService>(Lifetime.Singleton);

            builder.Register<IConfigLoader, ResourcesConfigLoader>(Lifetime.Singleton)
                .WithParameter<IReadOnlyDictionary<Type, string>>(new Dictionary<Type, string>
                {
                    [typeof(GameNavigationConfig)] = "Configs/GameNavigationConfig",
                });
        }

        private void InstallSaveLoad(IContainerBuilder builder)
        {
            builder.Register<ISaveKeyProvider, SaveKeyProvider>(Lifetime.Singleton)
                .WithParameter<IReadOnlyDictionary<Type, string>>(new Dictionary<Type, string>
                {
                    [typeof(PlayerData)] = "PlayerData",
                });
            builder.Register<ISaveMigrator, SaveMigrator>(Lifetime.Singleton);
            builder.Register<ISaveSerializer, JsonSaveSerializer>(Lifetime.Singleton);
            builder.Register<IDataRepository, LocalDataRepository>(Lifetime.Singleton);
            builder.Register<SaveLoadService>(Lifetime.Singleton);
            builder.Register<DataProvider<PlayerData>>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.RegisterEntryPoint<SaveAllDataOnAppLifecycle>();
        }
    }
}

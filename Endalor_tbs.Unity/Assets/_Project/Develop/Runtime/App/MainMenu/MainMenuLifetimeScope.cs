using _Project.Develop.Runtime.App.Common;
using _Project.Develop.Runtime.App.MainMenu.StartupSteps;
using _Project.Develop.Runtime.Infrastructure.Flow;
using _Project.Develop.Runtime.Infrastructure.SceneTransitions;
using VContainer;
using VContainer.Unity;

namespace _Project.Develop.Runtime.App.MainMenu
{
    public class MainMenuLifetimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            InstallStartupSteps(builder);
            InstallDebugInput(builder);
            InstallPrototypeUi(builder);
        }

        private void InstallStartupSteps(IContainerBuilder builder)
        {
            builder.Register<ISceneBootstrap, MainMenuBootstrap>(Lifetime.Singleton);
            builder.Register<MainMenuStartupSteps>(Lifetime.Singleton);
            builder.Register<FlowStepsFactory>(Lifetime.Singleton);

            builder.Register<MainMenuBuildImitationStep>(Lifetime.Transient);
        }

        private void InstallDebugInput(IContainerBuilder builder)
        {
            builder.RegisterEntryPoint<MainMenuDebugInput>();
        }

        // Временно: кнопка входа в прототип карты (refactor_notes)
        private void InstallPrototypeUi(IContainerBuilder builder)
        {
            builder.RegisterInstance(new SceneViewRoot(transform));
            builder.RegisterEntryPoint<MainMenuMapPrototypeButton>();
        }
    }
}

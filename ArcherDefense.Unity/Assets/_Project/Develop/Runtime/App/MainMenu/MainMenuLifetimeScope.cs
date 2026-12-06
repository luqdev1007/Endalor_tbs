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
    }
}

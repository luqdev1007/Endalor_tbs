using _Project.Develop.Runtime.App.Gameplay.StartupSteps;
using _Project.Develop.Runtime.Infrastructure.Flow;
using _Project.Develop.Runtime.Infrastructure.SceneTransitions;
using VContainer;
using VContainer.Unity;

namespace _Project.Develop.Runtime.App.Gameplay
{
    public class GameplayLifetimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            InstallStartupSteps(builder);
            InstallDebugInput(builder);
        }

        private void InstallStartupSteps(IContainerBuilder builder)
        {
            builder.Register<ISceneBootstrap, GameplayBootstrap>(Lifetime.Singleton);
            builder.Register<GameplayStartupSteps>(Lifetime.Singleton);
            builder.Register<FlowStepsFactory>(Lifetime.Singleton);

            builder.Register<GameplayBuildImitationStep>(Lifetime.Transient);
        }

        private void InstallDebugInput(IContainerBuilder builder)
        {
            builder.RegisterEntryPoint<GameplayDebugInput>();
        }
    }
}

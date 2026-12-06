using System.Threading;
using _Project.Develop.Runtime.Infrastructure.Flow;
using _Project.Develop.Runtime.Infrastructure.SceneTransitions;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Develop.Runtime.App.Gameplay
{
    public sealed class GameplayBootstrap : ISceneBootstrap
    {
        private const string FLOW_NAME = "Gameplay startup";

        private readonly FlowRunner _runner;
        private readonly GameplayStartupSteps _startupSteps;
        private readonly GameplayInputSceneArgs _sceneArgs;

        public GameplayBootstrap(
            FlowRunner runner,
            GameplayStartupSteps startupSteps,
            GameplayInputSceneArgs sceneArgs)
        {
            _runner = runner;
            _startupSteps = startupSteps;
            _sceneArgs = sceneArgs;
        }

        public UniTask InitializeAsync(IFlowProgress progress, CancellationToken cancellationToken) =>
            _runner.RunAsync(FLOW_NAME, _startupSteps.Build(), progress, cancellationToken);

        public void Run()
        {
            Debug.Log($"Уровень {_sceneArgs.Level} запущен");
        }
    }
}

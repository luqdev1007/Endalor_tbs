using System.Threading;
using _Project.Develop.Runtime.Infrastructure.Flow;
using _Project.Develop.Runtime.Infrastructure.SceneTransitions;
using _Project.Develop.Runtime.Meta.Features.Progress;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Develop.Runtime.App.MainMenu
{
    public sealed class MainMenuBootstrap : ISceneBootstrap
    {
        private const string FLOW_NAME = "Main menu startup";

        private readonly FlowRunner _runner;
        private readonly MainMenuStartupSteps _startupSteps;
        private readonly PlayerProgressService _playerProgress;

        public MainMenuBootstrap(
            FlowRunner runner,
            MainMenuStartupSteps startupSteps,
            PlayerProgressService playerProgress)
        {
            _runner = runner;
            _startupSteps = startupSteps;
            _playerProgress = playerProgress;
        }

        public UniTask InitializeAsync(IFlowProgress progress, CancellationToken cancellationToken) =>
            _runner.RunAsync(FLOW_NAME, _startupSteps.Build(), progress, cancellationToken);

        public void Run()
        {
            Debug.Log($"Главное меню запущено, текущий уровень {_playerProgress.CurrentLevel}");
        }
    }
}

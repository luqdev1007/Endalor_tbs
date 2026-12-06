using System;
using System.Threading;
using _Project.Develop.Runtime.Infrastructure.Flow;
using Cysharp.Threading.Tasks;

namespace _Project.Develop.Runtime.App.MainMenu.StartupSteps
{
    // Временно: имитация сборки сцены — до настоящих шагов стартапа (интерфейс меню)
    public sealed class MainMenuBuildImitationStep : IFlowStep
    {
        private const float DURATION_SECONDS = 1f;
        private const int PARTS = 5;

        public string Name => "Imitate main menu build";

        public async UniTask ExecuteAsync(IFlowProgress progress, CancellationToken cancellationToken)
        {
            TimeSpan partDuration = TimeSpan.FromSeconds(DURATION_SECONDS / PARTS);

            for (int part = 1; part <= PARTS; part++)
            {
                await UniTask.Delay(partDuration, cancellationToken: cancellationToken);
                progress.Report((float)part / PARTS);
            }
        }
    }
}

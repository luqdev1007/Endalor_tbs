using System.Threading;
using _Project.Develop.Runtime.Infrastructure.DataManagement.DataProviders;
using _Project.Develop.Runtime.Infrastructure.Flow;
using _Project.Develop.Runtime.Meta.SaveData;
using Cysharp.Threading.Tasks;

namespace _Project.Develop.Runtime.App.Bootstrap.StartupSteps
{
    public sealed class LoadPlayerDataStep : IFlowStep
    {
        // Временно: подпись без локализации — ключ придёт дальше
        private const string PLAYER_DATA_STAGE_TEXT = "Loading player data";

        private readonly DataProvider<PlayerData> _playerDataProvider;

        public LoadPlayerDataStep(DataProvider<PlayerData> playerDataProvider)
        {
            _playerDataProvider = playerDataProvider;
        }

        public string Name => "Load player data";

        public UniTask ExecuteAsync(IFlowProgress progress, CancellationToken cancellationToken)
        {
            progress.SetStage(PLAYER_DATA_STAGE_TEXT);

            return _playerDataProvider.LoadAsync(cancellationToken);
        }
    }
}

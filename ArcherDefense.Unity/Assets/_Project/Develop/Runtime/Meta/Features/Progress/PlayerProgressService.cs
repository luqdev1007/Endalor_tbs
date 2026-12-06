using _Project.Develop.Runtime.Infrastructure.DataManagement.DataProviders;
using _Project.Develop.Runtime.Meta.SaveData;

namespace _Project.Develop.Runtime.Meta.Features.Progress
{
    public sealed class PlayerProgressService : IDataHandler<PlayerData>
    {
        public int CurrentLevel { get; private set; } = 1;

        public void CompleteLevel(int completedLevel)
        {
            int nextLevel = completedLevel + 1;

            if (nextLevel > CurrentLevel)
                CurrentLevel = nextLevel;
        }

        public void ReadFrom(PlayerData data)
        {
            ProgressData progress = data.Progress ?? new ProgressData();

            CurrentLevel = progress.CurrentLevel;
        }

        public void WriteTo(PlayerData data) => data.Progress = new ProgressData { CurrentLevel = CurrentLevel };
    }
}

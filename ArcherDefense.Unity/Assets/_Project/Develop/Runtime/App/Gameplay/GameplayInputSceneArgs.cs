using _Project.Develop.Runtime.Infrastructure.SceneManagement;

namespace _Project.Develop.Runtime.App.Gameplay
{
    public sealed class GameplayInputSceneArgs : IInputSceneArgs
    {
        public GameplayInputSceneArgs(int level)
        {
            Level = level;
        }

        public int Level { get; }
    }
}

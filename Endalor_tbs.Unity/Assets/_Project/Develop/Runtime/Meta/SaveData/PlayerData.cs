using _Project.Develop.Runtime.Infrastructure.DataManagement;
using _Project.Develop.Runtime.Meta.Features.Economy;
using _Project.Develop.Runtime.Meta.Features.Progress;

namespace _Project.Develop.Runtime.Meta.SaveData
{
    public sealed class PlayerData : ISaveData
    {
        public ProgressData Progress;
        public WalletData Wallet;
    }
}

using System.Collections.Generic;

namespace _Project.Develop.Runtime.Meta.Features.Economy
{
    public sealed class WalletData
    {
        public Dictionary<CurrencyId, int> Amounts = new Dictionary<CurrencyId, int>();
    }
}

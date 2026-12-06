using System;
using System.Collections.Generic;
using _Project.Develop.Runtime.Infrastructure.DataManagement.DataProviders;
using _Project.Develop.Runtime.Meta.SaveData;
using UnityEngine;

namespace _Project.Develop.Runtime.Meta.Features.Economy
{
    public sealed class WalletService : IDataHandler<PlayerData>
    {
        private readonly Dictionary<CurrencyId, int> _amounts = new();

        public WalletService() => ResetAmounts();

        public int Get(CurrencyId currency) => _amounts[currency];

        public bool CanAfford(CurrencyId currency, int amount)
        {
            ValidateAmount(amount);

            return Get(currency) >= amount;
        }

        public void Add(CurrencyId currency, int amount)
        {
            ValidateAmount(amount);

            _amounts[currency] = Get(currency) + amount;
        }

        public void Spend(CurrencyId currency, int amount)
        {
            if (TrySpend(currency, amount) == false)
                throw new InvalidOperationException($"Not enough {currency}: {Get(currency)} < {amount}");
        }

        public bool TrySpend(CurrencyId currency, int amount)
        {
            if (CanAfford(currency, amount) == false)
                return false;

            _amounts[currency] = Get(currency) - amount;

            return true;
        }

        public void ReadFrom(PlayerData data)
        {
            ResetAmounts();

            WalletData wallet = data.Wallet ?? new WalletData();

            foreach (KeyValuePair<CurrencyId, int> saved in wallet.Amounts)
                _amounts[saved.Key] = Mathf.Max(0, saved.Value);
        }

        public void WriteTo(PlayerData data)
        {
            WalletData wallet = new WalletData();

            foreach (KeyValuePair<CurrencyId, int> amount in _amounts)
                wallet.Amounts[amount.Key] = amount.Value;

            data.Wallet = wallet;
        }

        private void ResetAmounts()
        {
            foreach (CurrencyId currency in Enum.GetValues(typeof(CurrencyId)))
                _amounts[currency] = 0;
        }

        private static void ValidateAmount(int amount)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be positive");
        }
    }
}

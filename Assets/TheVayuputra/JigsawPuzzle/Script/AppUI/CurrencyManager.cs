using System;
using UnityEngine;

namespace JigsawPuzzleGame
{
    public static class CurrencyManager
    {
        public static event Action<int> BalanceChanged;

        public static int Balance => GameData.Coins.Value;

        static CurrencyManager()
        {
            GameData.Coins.AddListener(OnCoinsChanged, false);
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0)
                return;
            GameData.Coins.Value = Balance + amount;
        }

        public static bool CanAfford(int amount)
        {
            return amount >= 0 && Balance >= amount;
        }

        public static bool SpendCoins(int amount)
        {
            if (amount <= 0)
                return true;
            if (!CanAfford(amount))
                return false;
            GameData.Coins.Value = Balance - amount;
            return true;
        }

        private static void OnCoinsChanged(int value)
        {
            BalanceChanged?.Invoke(value);
        }
    }
}

using UnityEngine;

namespace BottleBattle
{
    /// <summary>
    /// Small persistent coin wallet. New players start with <see cref="StartingBalance"/>.
    /// </summary>
    public static class CoinWallet
    {
        // New key so balances saved by the old 99,999 testing wallet are not carried over.
        private const string CoinBalanceKey = "BottleBattle.Coins.v2";
        private const string LegacyCoinBalanceKey = "BottleBattle.Coins";
        private const int StartingBalance = 100;

        public static int Balance => PlayerPrefs.GetInt(CoinBalanceKey, StartingBalance);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void DropLegacyTestingBalance()
        {
            if (PlayerPrefs.HasKey(LegacyCoinBalanceKey))
            {
                PlayerPrefs.DeleteKey(LegacyCoinBalanceKey);
                PlayerPrefs.Save();
            }
        }

        public static bool TrySpend(int amount)
        {
            int balance = Balance;
            if (amount < 0 || balance < amount)
            {
                return false;
            }

            PlayerPrefs.SetInt(CoinBalanceKey, balance - amount);
            PlayerPrefs.Save();
            return true;
        }

        public static void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            PlayerPrefs.SetInt(CoinBalanceKey, Balance + amount);
            PlayerPrefs.Save();
        }
    }
}

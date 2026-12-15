using UnityEngine;

namespace PocketArcade.Core
{
    /// <summary>
    /// Persists high scores, coins, play counts, and audio settings via PlayerPrefs.
    /// </summary>
    public static class SaveManager
    {
        private const string KeyPrefixScore = "PA_HS_";
        private const string KeyPrefixPlays = "PA_PLAYS_";
        private const string KeyTotalCoins = "PA_COINS";
        private const string KeyMuted = "PA_MUTED";

        public static int GetHighScore(string gameId)
        {
            return PlayerPrefs.GetInt(KeyPrefixScore + gameId, 0);
        }

        public static bool TrySetHighScore(string gameId, int score)
        {
            int current = GetHighScore(gameId);
            if (score > current)
            {
                PlayerPrefs.SetInt(KeyPrefixScore + gameId, score);
                PlayerPrefs.Save();
                return true;
            }
            return false;
        }

        public static int GetPlayCount(string gameId)
        {
            return PlayerPrefs.GetInt(KeyPrefixPlays + gameId, 0);
        }

        public static void IncrementPlayCount(string gameId)
        {
            int count = GetPlayCount(gameId) + 1;
            PlayerPrefs.SetInt(KeyPrefixPlays + gameId, count);
            PlayerPrefs.Save();
        }

        public static int TotalCoins
        {
            get => PlayerPrefs.GetInt(KeyTotalCoins, 0);
            private set
            {
                PlayerPrefs.SetInt(KeyTotalCoins, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            TotalCoins += amount;
        }

        public static bool IsMuted
        {
            get => PlayerPrefs.GetInt(KeyMuted, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyMuted, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}

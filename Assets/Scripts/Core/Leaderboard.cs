using System;
using System.Collections.Generic;
using UnityEngine;

namespace EndlessRunner.Core
{
    [Serializable]
    public sealed class LeaderboardEntry
    {
        public int score;
        public int coins;
        public float distance;
        public float duration;
        public string date;

        public LeaderboardEntry(int score, int coins, float distance, float duration, DateTime date)
        {
            this.score = score;
            this.coins = coins;
            this.distance = distance;
            this.duration = duration;
            this.date = date.ToString("yyyy-MM-dd HH:mm");
        }
    }

    /// <summary>Top scores persisted locally in PlayerPrefs as JSON.</summary>
    public sealed class Leaderboard
    {
        public const int Capacity = 10;
        private const string PrefsKey = "EndlessRunner.Leaderboard";

        [Serializable]
        private sealed class SaveData
        {
            public List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
        }

        private readonly List<LeaderboardEntry> entries;

        private Leaderboard(List<LeaderboardEntry> entries)
        {
            this.entries = entries;
        }

        public IReadOnlyList<LeaderboardEntry> Entries => entries;
        public int BestScore => entries.Count > 0 ? entries[0].score : 0;

        public static Leaderboard Load()
        {
            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            SaveData data = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<SaveData>(json);
            return new Leaderboard(data?.entries ?? new List<LeaderboardEntry>());
        }

        /// <returns>Zero-based rank of the entry, or -1 when it did not make the table.</returns>
        public int Submit(LeaderboardEntry entry)
        {
            int rank = entries.FindIndex(existing => entry.score > existing.score);
            if (rank < 0)
                rank = entries.Count;
            if (rank >= Capacity)
                return -1;

            entries.Insert(rank, entry);
            if (entries.Count > Capacity)
                entries.RemoveAt(entries.Count - 1);

            Save();
            return rank;
        }

        private void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(new SaveData { entries = entries }));
            PlayerPrefs.Save();
        }
    }
}

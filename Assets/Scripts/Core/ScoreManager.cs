using System;
using UnityEngine;

namespace EndlessRunner.Core
{
    /// <summary>
    /// Points come from distance and coins. Both are multiplied by the current difficulty,
    /// so surviving longer is worth more.
    /// </summary>
    public sealed class ScoreManager : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private DifficultyController difficulty;
        [SerializeField, Min(0f)] private float pointsPerMeter = 1f;
        [SerializeField, Min(1f)] private float maxMultiplier = 3f;

        private float distancePoints;
        private float coinPoints;
        private float lastPlayerZ;
        private bool isTracking;

        public int Score => Mathf.FloorToInt(distancePoints + coinPoints);
        public int Coins { get; private set; }
        public float Distance { get; private set; }
        public float Multiplier => Mathf.Lerp(1f, maxMultiplier, difficulty.Difficulty01);

        public void Begin()
        {
            distancePoints = 0f;
            coinPoints = 0f;
            Coins = 0;
            Distance = 0f;
            lastPlayerZ = player.position.z;
            isTracking = true;
        }

        public void Stop() => isTracking = false;

        public void AddCoin(int value)
        {
            if (!isTracking)
                return;

            Coins++;
            coinPoints += value * Multiplier;
        }

        public LeaderboardEntry CreateEntry(float duration) =>
            new LeaderboardEntry(Score, Coins, Distance, duration, DateTime.Now);

        private void Update()
        {
            if (!isTracking)
                return;

            float playerZ = player.position.z;
            float delta = Mathf.Max(0f, playerZ - lastPlayerZ);
            lastPlayerZ = playerZ;
            Distance += delta;
            distancePoints += delta * pointsPerMeter * Multiplier;
        }
    }
}

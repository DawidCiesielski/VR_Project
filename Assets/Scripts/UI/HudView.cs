using EndlessRunner.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner.UI
{
    public sealed class HudView : GameStateView
    {
        [SerializeField] private ScoreManager score;
        [SerializeField] private DifficultyController difficulty;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text distanceText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Button pauseButton;

        private int shownScore = -1;
        private int shownCoins = -1;
        private int shownDistance = -1;
        private int shownLevel = -1;

        private void Awake() => pauseButton.onClick.AddListener(gameManager.Pause);

        protected override bool IsVisibleIn(GameState state) =>
            state == GameState.Playing || state == GameState.Paused;

        private void Update()
        {
            if (!IsShown)
                return;

            Refresh(scoreText, score.Score, ref shownScore, "{0:N0}");
            Refresh(coinsText, score.Coins, ref shownCoins, "Monety: {0}");
            Refresh(distanceText, Mathf.FloorToInt(score.Distance), ref shownDistance, "{0} m");
            Refresh(levelText, difficulty.Level, ref shownLevel, "Poziom {0}");
        }

        private static void Refresh(TMP_Text label, int value, ref int shownValue, string format)
        {
            if (value == shownValue)
                return;

            shownValue = value;
            label.text = string.Format(format, value);
        }
    }
}

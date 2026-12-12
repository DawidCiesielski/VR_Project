using EndlessRunner.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner.UI
{
    public sealed class GameOverView : GameStateView
    {
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private TMP_Text leaderboardText;
        [SerializeField] private Button restartButton;

        private void Awake() => restartButton.onClick.AddListener(gameManager.Restart);

        protected override bool IsVisibleIn(GameState state) => state == GameState.GameOver;

        protected override void OnShown(GameState state)
        {
            LeaderboardEntry entry = gameManager.LastEntry;
            int rank = gameManager.LastRank;

            scoreText.text = $"{entry.score:N0} pkt";
            string placement = rank == 0 ? "Nowy rekord!"
                : rank > 0 ? $"Miejsce {rank + 1} w tabeli"
                : "Poza tabelą wyników";
            summaryText.text = $"{placement}\nMonety: {entry.coins}   Dystans: {entry.distance:0} m   Czas: {LeaderboardFormatter.FormatTime(entry.duration)}";
            leaderboardText.text = LeaderboardFormatter.Format(gameManager.Leaderboard.Entries, rank);
        }
    }
}

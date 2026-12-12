using EndlessRunner.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner.UI
{
    public sealed class StartScreenView : GameStateView
    {
        [SerializeField] private TMP_Text bestScoreText;
        [SerializeField] private TMP_Text leaderboardText;
        [SerializeField] private Button startButton;

        private void Awake() => startButton.onClick.AddListener(gameManager.StartRun);

        protected override bool IsVisibleIn(GameState state) => state == GameState.Ready;

        protected override void OnShown(GameState state)
        {
            Leaderboard leaderboard = gameManager.Leaderboard;
            bestScoreText.text = $"Najlepszy wynik: {leaderboard.BestScore:N0}";
            leaderboardText.text = LeaderboardFormatter.Format(leaderboard.Entries);
        }
    }
}

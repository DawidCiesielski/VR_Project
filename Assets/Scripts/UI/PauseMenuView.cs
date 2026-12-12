using EndlessRunner.Core;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner.UI
{
    public sealed class PauseMenuView : GameStateView
    {
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;

        private void Awake()
        {
            resumeButton.onClick.AddListener(gameManager.Resume);
            restartButton.onClick.AddListener(gameManager.Restart);
        }

        protected override bool IsVisibleIn(GameState state) => state == GameState.Paused;
    }
}

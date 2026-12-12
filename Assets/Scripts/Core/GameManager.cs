using System;
using EndlessRunner.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EndlessRunner.Core
{
    /// <summary>
    /// Game flow: Ready -> Playing <-> Paused -> GameOver -> (reload scene).
    /// The game can be paused at any moment, also automatically when the window loses focus.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private DifficultyController difficulty;
        [SerializeField] private ScoreManager score;
        [Tooltip("Ignores keyboard restart right after a crash so a held jump key does not skip the summary.")]
        [SerializeField, Min(0f)] private float restartInputDelay = 0.5f;

        private Leaderboard leaderboard;
        private float gameOverTime;

        public event Action<GameState> StateChanged;

        public GameState State { get; private set; } = GameState.Ready;
        public Leaderboard Leaderboard => leaderboard ??= Leaderboard.Load();
        public LeaderboardEntry LastEntry { get; private set; }
        public int LastRank { get; private set; } = -1;

        private void Awake()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        private void OnEnable()
        {
            player.Crashed += HandleCrash;
            player.CoinCollected += score.AddCoin;
        }

        private void OnDisable()
        {
            player.Crashed -= HandleCrash;
            player.CoinCollected -= score.AddCoin;
        }

        private void OnDestroy() => Time.timeScale = 1f;

        private void OnApplicationFocus(bool hasFocus)
        {
            // Skip in batch/playtest — focus loss there is not a real player action.
            if (!hasFocus && !Application.isBatchMode)
                Pause();
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused && !Application.isBatchMode)
                Pause();
        }

        private void Update()
        {
            switch (State)
            {
                case GameState.Ready when RunnerInput.Start:
                    StartRun();
                    break;
                case GameState.Playing when RunnerInput.Pause:
                    Pause();
                    break;
                case GameState.Paused when RunnerInput.Pause:
                    Resume();
                    break;
                case GameState.Paused when RunnerInput.Restart:
                    Restart();
                    break;
                case GameState.GameOver when Time.unscaledTime - gameOverTime >= restartInputDelay
                                             && (RunnerInput.Restart || RunnerInput.Start):
                    Restart();
                    break;
            }
        }

        public void StartRun()
        {
            if (State != GameState.Ready)
                return;

            difficulty.Begin();
            score.Begin();
            player.StartRunning();
            SetState(GameState.Playing);
        }

        public void Pause()
        {
            if (State != GameState.Playing)
                return;

            SetPaused(true);
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused)
                return;

            SetPaused(false);
            SetState(GameState.Playing);
        }

        public void Restart()
        {
            SetPaused(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void HandleCrash()
        {
            if (State != GameState.Playing)
                return;

            difficulty.Stop();
            score.Stop();
            player.Die();

            LastEntry = score.CreateEntry(difficulty.ElapsedTime);
            LastRank = Leaderboard.Submit(LastEntry);
            gameOverTime = Time.unscaledTime;
            SetState(GameState.GameOver);
        }

        private void SetPaused(bool paused)
        {
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            player.enabled = !paused;
        }

        private void SetState(GameState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}

using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using EndlessRunner.Core;
using EndlessRunner.Level;
using EndlessRunner.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;

namespace EndlessRunner.Playtest
{
    /// <summary>
    /// Short smoke test: start, walk, slide, jump, lane change, pause, one short run with obstacles.
    /// Exits the editor with code 0 on success.
    /// </summary>
    public sealed class PlaytestDriver : MonoBehaviour
    {
        private const string LeaderboardKey = "EndlessRunner.Leaderboard";

        private readonly StringBuilder log = new StringBuilder();
        private string savedLeaderboard;
        private string outputDir;
        private int failures;
        private Keyboard keyboard;
        private bool finished;

        private GameManager game;
        private PlayerController player;
        private CharacterController body;
        private Animator animator;
        private LevelSpawner spawner;
        private float groundY;

        private void OnEnable() => Application.logMessageReceived += OnLog;
        private void OnDisable() => Application.logMessageReceived -= OnLog;

        private void OnLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error)
                Check(false, $"{type}: {message}");
        }

        private void Update()
        {
            if (finished || Time.realtimeSinceStartup < 180f)
                return;
            Check(false, "Watchdog timeout (180s)");
            Finish();
        }

        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            outputDir = Path.Combine(Path.GetTempPath(), "RunnerPlaytest");
            Directory.CreateDirectory(outputDir);
            savedLeaderboard = PlayerPrefs.GetString(LeaderboardKey, string.Empty);
            PlayerPrefs.DeleteKey(LeaderboardKey);

            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>("PlaytestKeyboard");
            yield return null;

            Bind();
            // Skip scene reload — current scene is already SampleScene_Runner from the editor hook.
            Log($"Capsule {body.height:0.00}, ground {groundY:0.00}, humanoid {animator.avatar != null && animator.avatar.isHuman}");
            Check(animator.runtimeAnimatorController != null, "Animator controller assigned");
            Check(ClipWeight("Idle") > 0.4f || StateIs("Locomotion"), $"Idle/locomotion on start ({Weights()})");
            Shot("01_start");

            yield return Press(Key.Space);
            Check(game.State == GameState.Playing, "Space starts the run");
            yield return null;
            float startZ = player.transform.position.z;
            yield return new WaitForSeconds(0.45f);
            Check(player.ForwardSpeed > 7f, $"Running from the start ({player.ForwardSpeed:0.0} m/s)");
            Check(Mathf.Approximately(animator.speed, 1f), "Run clip playback stays at 1x");
            Check(player.transform.position.z > startZ + 2f, "Player moves forward");
            Shot("02_run");

            yield return Press(Key.Escape);
            Check(game.State == GameState.Paused && Mathf.Approximately(Time.timeScale, 0f), "Pause");
            Shot("05_pause");
            yield return Press(Key.Escape);
            Check(game.State == GameState.Playing && Mathf.Approximately(Time.timeScale, 1f), "Resume");

            yield return Press(Key.S);
            yield return new WaitForSeconds(0.2f);
            Check(player.IsSliding && body.height < 1f, $"Slide capsule {body.height:0.00}");
            Shot("03_slide");
            yield return new WaitForSeconds(1f);
            Check(!player.IsSliding, "Slide ends");

            yield return Press(Key.W);
            yield return new WaitForSeconds(0.15f);
            Check(player.transform.position.y > groundY + 0.3f, $"Jump height {player.transform.position.y - groundY:0.00}");
            Shot("04_jump");
            yield return new WaitForSeconds(0.9f);

            yield return Press(Key.D);
            yield return new WaitForSeconds(0.35f);
            Check(Mathf.Abs(player.transform.position.x - player.GetLaneX(2)) < 0.1f, "Lane right");
            yield return Press(Key.A);
            yield return new WaitForSeconds(0.35f);
            Check(Mathf.Abs(player.transform.position.x - player.GetLaneX(1)) < 0.1f, "Lane middle");

            // One short live stretch: run until obstacles appear or we crash / timeout.
            float until = Time.time + 25f;
            float dodgeCooldown = 0f;
            var types = new System.Collections.Generic.HashSet<string>();
            while (Time.time < until && game.State == GameState.Playing)
            {
                if (game.State == GameState.Paused)
                    game.Resume();

                foreach (Obstacle obstacle in spawner.GetComponentsInChildren<Obstacle>())
                    types.Add(obstacle.Type.ToString());

                dodgeCooldown -= Time.deltaTime;
                if (dodgeCooldown <= 0f)
                {
                    Key? dodge = PickDodge();
                    if (dodge.HasValue)
                    {
                        dodgeCooldown = 0.45f;
                        yield return Press(dodge.Value);
                        continue;
                    }
                }
                yield return null;
            }

            foreach (Obstacle obstacle in spawner.GetComponentsInChildren<Obstacle>(true))
                types.Add(obstacle.Type.ToString());

            Check(types.Contains("Fence") && types.Contains("RollingBall") && !types.Contains("Ramp"),
                $"Obstacles spawned [{string.Join(",", types)}]");
            Log($"Live stretch done. state={game.State}, types=[{string.Join(",", types)}], score={FindAnyObjectByType<ScoreManager>()?.Score}");
            Shot("06_run");

            if (game.State == GameState.Playing)
            {
                // Force a clean game-over path via crash is optional; pause is enough for smoke.
                game.Pause();
            }

            Finish();
        }

        private Key? PickDodge()
        {
            if (!player.IsGrounded || player.IsSliding || game.State != GameState.Playing)
                return null;

            Vector3 p = player.transform.position;
            float look = Mathf.Max(player.ForwardSpeed * 0.45f, 4f);
            if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.forward, out RaycastHit low, look,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return null;
            if (low.collider.GetComponentInParent<Obstacle>() == null)
                return null;

            bool highBlocked = Physics.Raycast(p + Vector3.up * 1.4f, Vector3.forward, look,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return highBlocked ? Key.S : Key.W;
        }

        private void Bind()
        {
            game = FindAnyObjectByType<GameManager>();
            player = FindAnyObjectByType<PlayerController>();
            spawner = FindAnyObjectByType<LevelSpawner>();
            body = player.GetComponent<CharacterController>();
            animator = player.GetComponentInChildren<Animator>();
            groundY = player.transform.position.y;
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private bool StateIs(string state) =>
            animator.GetCurrentAnimatorStateInfo(0).IsName(state) ||
            animator.GetNextAnimatorStateInfo(0).IsName(state);

        private float ClipWeight(string clip) =>
            animator.GetCurrentAnimatorClipInfo(0).Where(info => info.clip != null && info.clip.name == clip)
                .Sum(info => info.weight);

        private string Weights() => string.Join(", ",
            animator.GetCurrentAnimatorClipInfo(0)
                .Where(info => info.clip != null)
                .Select(info => $"{info.clip.name}:{info.weight:0.00}"));

        private void Check(bool condition, string message)
        {
            if (!condition)
                failures++;
            Log($"{(condition ? "PASS" : "FAIL")} {message}");
        }

        private void Log(string message) => log.AppendLine(message);

        private void Finish()
        {
            if (finished)
                return;
            finished = true;

            if (string.IsNullOrEmpty(savedLeaderboard))
                PlayerPrefs.DeleteKey(LeaderboardKey);
            else
                PlayerPrefs.SetString(LeaderboardKey, savedLeaderboard);
            PlayerPrefs.Save();

            Log(failures == 0 ? "PLAYTEST PASSED" : $"PLAYTEST FAILED ({failures})");
            File.WriteAllText(Path.Combine(outputDir, "report.txt"), log.ToString());
            Debug.Log("[Playtest]\n" + log);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(failures == 0 ? 0 : 1);
#endif
        }

        private void Shot(string name)
        {
            Camera camera = Camera.main;
            if (camera == null)
                return;

            var target = new RenderTexture(960, 540, 24);
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request))
                RenderPipeline.SubmitRenderRequest(camera, request);
            else
            {
                camera.targetTexture = target;
                camera.Render();
                camera.targetTexture = null;
            }

            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(outputDir, name + ".png"), texture.EncodeToPNG());
            Destroy(texture);
            target.Release();
        }
    }
}

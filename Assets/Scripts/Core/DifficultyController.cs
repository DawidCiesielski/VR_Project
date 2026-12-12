using UnityEngine;

namespace EndlessRunner.Core
{
    /// <summary>
    /// Speeds the runner up over time. The animation blend stays on the run clip;
    /// only <see cref="CurrentSpeed"/> (actual movement) changes.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public sealed class DifficultyController : MonoBehaviour
    {
        [Header("Movement (m/s)")]
        [SerializeField, Min(0f)] private float minSpeed = 8f;
        [SerializeField, Min(0f)] private float maxSpeed = 18f;
        [Tooltip("Speed value the animator keeps for the whole run, so the clip does not restart.")]
        [SerializeField, Min(0f)] private float animationSpeed = 8f;

        [Header("Progression")]
        [Tooltip("Seconds of running until the player reaches maximum speed.")]
        [SerializeField, Min(1f)] private float timeToMaxDifficulty = 120f;
        [SerializeField] private AnimationCurve difficultyCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField, Min(1)] private int maxLevel = 10;

        public float RunSpeed => animationSpeed;
        public float CurrentSpeed { get; private set; }
        public float ElapsedTime { get; private set; }
        public bool IsRunning { get; private set; }
        public float Difficulty01 => difficultyCurve.Evaluate(Mathf.Clamp01(ElapsedTime / timeToMaxDifficulty));
        public int Level => 1 + Mathf.FloorToInt(Difficulty01 * (maxLevel - 1));

        public void Begin()
        {
            ElapsedTime = 0f;
            CurrentSpeed = minSpeed;
            IsRunning = true;
        }

        public void Stop()
        {
            IsRunning = false;
            CurrentSpeed = 0f;
        }

        private void Update()
        {
            if (!IsRunning)
                return;

            ElapsedTime += Time.deltaTime;
            CurrentSpeed = Mathf.Lerp(minSpeed, maxSpeed, Difficulty01);
        }
    }
}

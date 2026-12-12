using EndlessRunner.Core;
using UnityEngine;

namespace EndlessRunner.Level
{
    /// <summary>
    /// A sphere that rolls along the ground toward the runner. The root stays upright;
    /// only the visual child spins, so the collider remains a ball.
    /// </summary>
    public sealed class RollingBall : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float rollSpeed = 5f;
        [SerializeField, Min(0.1f)] private float radius = 0.58f;

        private Transform visual;
        private DifficultyController difficulty;

        private void Awake()
        {
            if (transform.childCount > 0)
                visual = transform.GetChild(0);
            difficulty = FindAnyObjectByType<DifficultyController>();
        }

        private void Update()
        {
            if (difficulty == null || !difficulty.IsRunning)
                return;

            float step = rollSpeed * Time.deltaTime;
            transform.position += Vector3.back * step;
            if (visual == null)
                return;

            // Spin the mesh around the sphere center. Rotating the parent orbits the
            // offset sphere through the ground.
            float degrees = step / radius * Mathf.Rad2Deg;
            if (visual.childCount == 0)
            {
                visual.Rotate(Vector3.right, degrees, Space.Self);
                return;
            }

            for (int i = 0; i < visual.childCount; i++)
                visual.GetChild(i).Rotate(Vector3.right, degrees, Space.Self);
        }
    }
}

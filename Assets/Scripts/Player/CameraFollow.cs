using UnityEngine;

namespace EndlessRunner.Player
{
    /// <summary>Chase camera: locked on Z, smoothed on X (lane changes) and Y (jumps).</summary>
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 3.5f, -6.5f);
        [SerializeField, Range(0f, 60f)] private float pitch = 15f;
        [SerializeField, Min(0f)] private float lateralSmoothTime = 0.12f;
        [SerializeField, Min(0f)] private float verticalSmoothTime = 0.25f;
        [Tooltip("How much of the target's jump height the camera follows.")]
        [SerializeField, Range(0f, 1f)] private float verticalFollow = 0.5f;

        private float lateralVelocity;
        private float verticalVelocity;

        private void Start()
        {
            transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
            if (target != null)
                transform.position = target.position + offset;
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 position = transform.position;
            Vector3 targetPosition = target.position;

            position.x = Mathf.SmoothDamp(position.x, targetPosition.x + offset.x, ref lateralVelocity, lateralSmoothTime);
            position.y = Mathf.SmoothDamp(position.y, targetPosition.y * verticalFollow + offset.y, ref verticalVelocity, verticalSmoothTime);
            position.z = targetPosition.z + offset.z;

            transform.position = position;
        }
    }
}

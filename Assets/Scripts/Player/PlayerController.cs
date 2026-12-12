using System;
using EndlessRunner.Core;
using EndlessRunner.Level;
using UnityEngine;

namespace EndlessRunner.Player
{
    /// <summary>
    /// Three-lane runner. Forward speed comes from difficulty; the animator is given a
    /// constant run value so the clip does not restart as the player gets faster.
    /// Expects the transform pivot at the character's feet.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        public const int LaneCount = 3;

        [Header("References")]
        [SerializeField] private DifficultyController difficulty;
        [SerializeField] private PlayerAnimator playerAnimator;

        [Header("Lanes")]
        [SerializeField, Min(0.5f)] private float laneWidth = 2.5f;
        [SerializeField, Min(1f)] private float laneChangeSpeed = 14f;

        [Header("Jump")]
        [SerializeField, Min(0.1f)] private float jumpHeight = 1.6f;
        [SerializeField, Min(1f)] private float gravity = 30f;
        [Tooltip("Downward speed applied when slide is pressed in the air.")]
        [SerializeField, Min(0f)] private float fastFallSpeed = 25f;

        [Header("Slide")]
        [SerializeField, Min(0.1f)] private float slideDuration = 0.85f;
        [SerializeField, Min(0.2f)] private float slideHeight = 0.75f;

        [Header("Crash")]
        [Tooltip("Hits whose surface normal is mostly vertical (floor or ceiling) are ignored so landing and sliding under bars do not count as a crash.")]
        [SerializeField, Range(0f, 1f)] private float landingNormalThreshold = 0.5f;

        private const float GroundedVerticalSpeed = -2f;

        private readonly Collider[] contactBuffer = new Collider[24];
        private CharacterController characterController;
        private float standingHeight;
        private Vector3 standingCenter;
        private int currentLane = LaneCount / 2;
        private float verticalSpeed;
        private float slideTimer;
        private bool slideQueued;
        private bool isRunning;
        private bool isDead;

        public event Action Crashed;
        public event Action<int> CoinCollected;

        public float LaneWidth => laneWidth;
        public float ForwardSpeed { get; private set; }
        public bool IsGrounded { get; private set; } = true;
        public bool IsSliding { get; private set; }

        public float GetLaneX(int lane) => (lane - (LaneCount - 1) * 0.5f) * laneWidth;

        public void StartRunning()
        {
            if (!isDead)
                isRunning = true;
        }

        public void Die()
        {
            isRunning = false;
            isDead = true;
            ForwardSpeed = 0f;
            playerAnimator.PlayDeath();
        }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            standingHeight = characterController.height;
            standingCenter = characterController.center;
        }

        private void Update()
        {
            if (isDead)
                return;

            if (!isRunning)
            {
                playerAnimator.UpdateLocomotion(0f, 0f, true, false);
                return;
            }

            float deltaTime = Time.deltaTime;
            HandleInput();
            UpdateSlide(deltaTime);
            UpdateVerticalSpeed(deltaTime);

            ForwardSpeed = difficulty.CurrentSpeed;
            float currentX = transform.position.x;
            float maxLateralStep = laneChangeSpeed * deltaTime;
            float nextX = Mathf.MoveTowards(currentX, GetLaneX(currentLane), maxLateralStep);
            var motion = new Vector3(nextX - currentX, verticalSpeed * deltaTime, ForwardSpeed * deltaTime);

            characterController.Move(motion);
            if (isDead)
                return;

            ResolveContacts();
            if (isDead)
                return;

            IsGrounded = characterController.isGrounded;
            float strafe = maxLateralStep > 0f ? (nextX - currentX) / maxLateralStep : 0f;
            playerAnimator.UpdateLocomotion(difficulty.RunSpeed, strafe, IsGrounded, IsSliding);
        }

        private void HandleInput()
        {
            if (RunnerInput.Left)
                currentLane = Mathf.Max(0, currentLane - 1);
            if (RunnerInput.Right)
                currentLane = Mathf.Min(LaneCount - 1, currentLane + 1);
            if (RunnerInput.Jump)
                TryJump();
            if (RunnerInput.Slide)
                TrySlide();
        }

        private void TryJump()
        {
            if (!IsGrounded)
                return;
            if (IsSliding)
            {
                if (!HasHeadroom())
                    return;
                EndSlide();
            }

            slideQueued = false;
            verticalSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
            IsGrounded = false;
            playerAnimator.TriggerJump();
        }

        private void TrySlide()
        {
            if (IsGrounded)
            {
                BeginSlide();
                return;
            }

            verticalSpeed = -fastFallSpeed;
            slideQueued = true;
        }

        private void UpdateVerticalSpeed(float deltaTime)
        {
            if (IsGrounded && verticalSpeed <= 0f)
            {
                verticalSpeed = GroundedVerticalSpeed;
                if (slideQueued)
                {
                    slideQueued = false;
                    BeginSlide();
                }
                return;
            }

            verticalSpeed -= gravity * deltaTime;
        }

        private void BeginSlide()
        {
            IsSliding = true;
            slideTimer = slideDuration;
            SetCapsuleHeight(slideHeight);
        }

        private void UpdateSlide(float deltaTime)
        {
            if (!IsSliding)
                return;

            slideTimer -= deltaTime;
            // Stay low while something is overhead, so long low ceilings can be passed in one slide.
            if (slideTimer <= 0f && HasHeadroom())
                EndSlide();
        }

        private void EndSlide()
        {
            IsSliding = false;
            SetCapsuleHeight(standingHeight);
        }

        private void SetCapsuleHeight(float height)
        {
            float bottom = standingCenter.y - standingHeight * 0.5f;
            characterController.height = height;
            characterController.center = new Vector3(standingCenter.x, bottom + height * 0.5f, standingCenter.z);
        }

        private bool HasHeadroom()
        {
            float radius = characterController.radius * 0.95f;
            float bottom = standingCenter.y - standingHeight * 0.5f;
            Vector3 origin = transform.position + Vector3.up * (bottom + slideHeight - radius);
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, standingHeight - slideHeight,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            // Ignore floor and ceiling. Walls and obstacles still crash.
            if (!isRunning || Mathf.Abs(hit.normal.y) > landingNormalThreshold)
                return;

            if (hit.collider.GetComponentInParent<Obstacle>() == null)
                return;

            Crash();
        }

        /// <summary>
        /// Backup contact test so coins and obstacles are picked up even when the
        /// controller only brushes them between moves.
        /// </summary>
        private void ResolveContacts()
        {
            Vector3 center = transform.position + characterController.center;
            float half = Mathf.Max(0.01f, characterController.height * 0.5f - characterController.radius);
            int count = Physics.OverlapCapsuleNonAlloc(
                center - Vector3.up * half,
                center + Vector3.up * half,
                characterController.radius * 0.9f,
                contactBuffer,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                Collider hit = contactBuffer[i];
                if (hit == null)
                    continue;

                Coin coin = hit.GetComponentInParent<Coin>();
                if (coin != null && coin.TryCollect(out int value))
                {
                    CoinCollected?.Invoke(value);
                    continue;
                }

                if (hit.GetComponentInParent<Obstacle>() == null)
                    continue;

                Crash();
                return;
            }
        }

        private void Crash()
        {
            if (!isRunning)
                return;

            isRunning = false;
            Crashed?.Invoke();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isRunning)
                return;

            Coin coin = other.GetComponentInParent<Coin>();
            if (coin != null && coin.TryCollect(out int value))
                CoinCollected?.Invoke(value);
        }
    }
}

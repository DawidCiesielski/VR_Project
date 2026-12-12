using System.Collections.Generic;
using UnityEngine;

namespace EndlessRunner.Player
{
    /// <summary>
    /// Thin wrapper over the Animator. Parameters missing from the controller are skipped,
    /// so the game also runs with a partial animation set or a placeholder mesh without an Animator.
    /// </summary>
    public sealed class PlayerAnimator : MonoBehaviour
    {
        public const string SpeedParameter = "Speed";
        public const string StrafeParameter = "Strafe";
        public const string GroundedParameter = "IsGrounded";
        public const string SlidingParameter = "IsSliding";
        public const string JumpParameter = "Jump";
        public const string DieParameter = "Die";

        private static readonly int SpeedHash = Animator.StringToHash(SpeedParameter);
        private static readonly int StrafeHash = Animator.StringToHash(StrafeParameter);
        private static readonly int GroundedHash = Animator.StringToHash(GroundedParameter);
        private static readonly int SlidingHash = Animator.StringToHash(SlidingParameter);
        private static readonly int JumpHash = Animator.StringToHash(JumpParameter);
        private static readonly int DieHash = Animator.StringToHash(DieParameter);

        [SerializeField] private Animator animator;
        [Tooltip("Smoothing of the lane-change lean (RunLeft/RunRight blend).")]
        [SerializeField, Min(0f)] private float strafeDampTime = 0.08f;

        [Header("Placeholder (used only when there is no Animator)")]
        [SerializeField] private Transform placeholderVisual;
        [SerializeField, Range(0.1f, 1f)] private float placeholderSlideScale = 0.45f;

        private readonly HashSet<int> parameters = new HashSet<int>();
        private Vector3 placeholderScale;
        private Vector3 placeholderPosition;

        private bool HasAnimator => animator != null && animator.runtimeAnimatorController != null;

        private void Awake()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            if (HasAnimator)
            {
                animator.applyRootMotion = false;
                foreach (AnimatorControllerParameter parameter in animator.parameters)
                    parameters.Add(parameter.nameHash);
            }

            if (placeholderVisual != null)
            {
                placeholderScale = placeholderVisual.localScale;
                placeholderPosition = placeholderVisual.localPosition;
            }
        }

        /// <param name="strafe">Lane-change direction from -1 (left) to 1 (right).</param>
        public void UpdateLocomotion(float speed, float strafe, bool isGrounded, bool isSliding)
        {
            if (HasAnimator)
            {
                // Always the same blend value while running. Feeding the live speed
                // back into the tree restarts the run clip as the player accelerates.
                animator.speed = 1f;
                SetFloat(SpeedHash, speed > 0.1f ? speed : 0f);
                if (parameters.Contains(StrafeHash))
                    animator.SetFloat(StrafeHash, strafe, strafeDampTime, Time.deltaTime);
                SetBool(GroundedHash, isGrounded);
                SetBool(SlidingHash, isSliding);
                return;
            }

            UpdatePlaceholder(isSliding);
        }

        public void TriggerJump() => SetTrigger(JumpHash);

        public void PlayDeath()
        {
            if (HasAnimator)
                animator.speed = 1f;
            SetTrigger(DieHash);
        }

        private void UpdatePlaceholder(bool isSliding)
        {
            if (placeholderVisual == null)
                return;

            float factor = isSliding ? placeholderSlideScale : 1f;
            placeholderVisual.localScale = new Vector3(placeholderScale.x, placeholderScale.y * factor, placeholderScale.z);
            placeholderVisual.localPosition = new Vector3(placeholderPosition.x, placeholderPosition.y * factor, placeholderPosition.z);
        }

        private void SetFloat(int hash, float value)
        {
            if (parameters.Contains(hash))
                animator.SetFloat(hash, value);
        }

        private void SetBool(int hash, bool value)
        {
            if (parameters.Contains(hash))
                animator.SetBool(hash, value);
        }

        private void SetTrigger(int hash)
        {
            if (HasAnimator && parameters.Contains(hash))
                animator.SetTrigger(hash);
        }
    }
}

using EndlessRunner.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Creates the runner Animator Controller from the clips found by <see cref="AnimationAudit"/>:
    /// a Speed-driven Idle/Walk/Run blend tree (Run optionally leaning with RunLeft/RunRight)
    /// plus Jump, Slide and Death states. Parameter names match <see cref="PlayerAnimator"/>.
    /// </summary>
    public static class AnimatorControllerBuilder
    {
        private const float TransitionDuration = 0.1f;
        private const float DeathTransitionDuration = 0.3f;

        public static AnimatorController Build(AnimationAudit.Result audit, string assetPath, float walkSpeed, float runSpeed)
        {
            EditorAssetUtility.EnsureFolderFor(assetPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(assetPath);
            controller.AddParameter(PlayerAnimator.SpeedParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(PlayerAnimator.StrafeParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(PlayerAnimator.GroundedParameter, AnimatorControllerParameterType.Bool);
            controller.AddParameter(PlayerAnimator.SlidingParameter, AnimatorControllerParameterType.Bool);
            controller.AddParameter(PlayerAnimator.JumpParameter, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(PlayerAnimator.DieParameter, AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimatorState locomotion = CreateLocomotion(controller, audit, walkSpeed, runSpeed);
            stateMachine.defaultState = locomotion;

            AnimatorState jump = AddState(stateMachine, "Jump", audit.Best(AnimationRole.Jump));
            AnimatorState slide = AddState(stateMachine, "Slide", audit.Best(AnimationRole.Slide));
            AnimatorState death = AddState(stateMachine, "Death", audit.Best(AnimationRole.Death));

            if (jump != null)
            {
                Connect(locomotion, jump).AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimator.JumpParameter);
                Connect(jump, locomotion).AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimator.GroundedParameter);
            }

            if (slide != null)
            {
                Connect(locomotion, slide).AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimator.SlidingParameter);
                Connect(slide, locomotion).AddCondition(AnimatorConditionMode.IfNot, 0f, PlayerAnimator.SlidingParameter);
                if (jump != null)
                {
                    Connect(jump, slide).AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimator.SlidingParameter);
                    Connect(slide, jump).AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimator.JumpParameter);
                }
            }

            if (death != null)
            {
                AnimatorStateTransition toDeath = stateMachine.AddAnyStateTransition(death);
                toDeath.canTransitionToSelf = false;
                toDeath.duration = DeathTransitionDuration;
                toDeath.AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimator.DieParameter);
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimatorState CreateLocomotion(AnimatorController controller, AnimationAudit.Result audit, float walkSpeed, float runSpeed)
        {
            AnimatorState state = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = PlayerAnimator.SpeedParameter;
            tree.useAutomaticThresholds = false;

            AddChild(tree, audit.Best(AnimationRole.Idle), 0f);
            AddChild(tree, audit.Best(AnimationRole.Walk), walkSpeed);
            AddRun(tree, audit, runSpeed);
            return state;
        }

        /// <summary>With RunLeft/RunRight clips the run becomes a nested Strafe blend used while changing lanes.</summary>
        private static void AddRun(BlendTree locomotion, AnimationAudit.Result audit, float runSpeed)
        {
            AnimationClip run = audit.Best(AnimationRole.Run);
            AnimationClip left = audit.Best(AnimationRole.RunLeft);
            AnimationClip right = audit.Best(AnimationRole.RunRight);

            if (run == null || (left == null && right == null))
            {
                AddChild(locomotion, run, runSpeed);
                return;
            }

            BlendTree runTree = locomotion.CreateBlendTreeChild(runSpeed);
            runTree.name = "Run";
            runTree.blendType = BlendTreeType.Simple1D;
            runTree.blendParameter = PlayerAnimator.StrafeParameter;
            runTree.useAutomaticThresholds = false;
            AddChild(runTree, left, -1f);
            AddChild(runTree, run, 0f);
            AddChild(runTree, right, 1f);
        }

        private static void AddChild(BlendTree tree, Motion motion, float threshold)
        {
            if (motion != null)
                tree.AddChild(motion, threshold);
        }

        private static AnimatorState AddState(AnimatorStateMachine stateMachine, string name, Motion motion)
        {
            if (motion == null)
                return null;

            AnimatorState state = stateMachine.AddState(name);
            state.motion = motion;
            return state;
        }

        private static AnimatorStateTransition Connect(AnimatorState from, AnimatorState to)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = TransitionDuration;
            return transition;
        }
    }
}

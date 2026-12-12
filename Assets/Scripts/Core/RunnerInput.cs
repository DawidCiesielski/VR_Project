using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EndlessRunner.Core
{
    /// <summary>Game actions that a non-keyboard source (VR headset and controllers) can trigger.</summary>
    [Flags]
    public enum RunnerAction
    {
        None = 0,
        Left = 1 << 0,
        Right = 1 << 1,
        Jump = 1 << 2,
        Slide = 1 << 3,
        Pause = 1 << 4,
        Start = 1 << 5,
        Restart = 1 << 6
    }

    /// <summary>
    /// Single place that maps input to game actions: keyboard and gamepad (new Input System or legacy Input Manager)
    /// plus actions injected for the current frame by VR gestures and controllers (<see cref="Inject"/>).
    /// </summary>
    public static class RunnerInput
    {
        private static RunnerAction injected;
        private static int injectedFrame = -1;

        public static bool Left => Has(RunnerAction.Left) || KeyLeft;
        public static bool Right => Has(RunnerAction.Right) || KeyRight;
        public static bool Jump => Has(RunnerAction.Jump) || KeyJump;
        public static bool Slide => Has(RunnerAction.Slide) || KeySlide;
        public static bool Pause => Has(RunnerAction.Pause) || KeyPause;
        public static bool Start => Has(RunnerAction.Start) || KeyStart;
        public static bool Restart => Has(RunnerAction.Restart) || KeyRestart;

        /// <summary>V: switches VR mode on the start screen.</summary>
        public static bool ToggleVr => KeyToggleVr;

        /// <summary>F12: saves a screenshot of the game view (for the documentation).</summary>
        public static bool Screenshot => KeyScreenshot;

        /// <summary>Marks actions as pressed for the current frame only. Call before the game reads input.</summary>
        public static void Inject(RunnerAction actions)
        {
            if (injectedFrame != Time.frameCount)
            {
                injected = RunnerAction.None;
                injectedFrame = Time.frameCount;
            }
            injected |= actions;
        }

        private static bool Has(RunnerAction action) =>
            injectedFrame == Time.frameCount && (injected & action) != 0;

        // Static state survives play sessions when "Reload Domain" is off in Enter Play Mode Options.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            injected = RunnerAction.None;
            injectedFrame = -1;
        }

#if ENABLE_INPUT_SYSTEM
        // Input actions instead of Keyboard[key].wasPressedThisFrame: an action sees every event, so a quick tap
        // (pressed and released within one frame, common at low frame rates) is not lost.
        private static InputAction left, right, jump, slide, pause, start, restart, toggleVr, screenshot;

        private static bool KeyLeft => Pressed(left);
        private static bool KeyRight => Pressed(right);
        private static bool KeyJump => Pressed(jump);
        private static bool KeySlide => Pressed(slide);
        private static bool KeyPause => Pressed(pause);
        private static bool KeyStart => Pressed(start);
        private static bool KeyRestart => Pressed(restart);
        private static bool KeyToggleVr => Pressed(toggleVr);
        private static bool KeyScreenshot => Pressed(screenshot);

        /// <summary>Creates and enables every action at once, so no action starts listening mid-game.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureActions()
        {
            if (left != null)
                return;

            left = Create("<Keyboard>/a", "<Keyboard>/leftArrow", "<Gamepad>/dpad/left", "<Gamepad>/leftStick/left");
            right = Create("<Keyboard>/d", "<Keyboard>/rightArrow", "<Gamepad>/dpad/right", "<Gamepad>/leftStick/right");
            jump = Create("<Keyboard>/w", "<Keyboard>/upArrow", "<Keyboard>/space", "<Gamepad>/buttonSouth", "<Gamepad>/dpad/up");
            slide = Create("<Keyboard>/s", "<Keyboard>/downArrow", "<Keyboard>/leftCtrl", "<Gamepad>/buttonEast", "<Gamepad>/dpad/down");
            pause = Create("<Keyboard>/escape", "<Keyboard>/p", "<Gamepad>/start");
            start = Create("<Keyboard>/space", "<Keyboard>/enter", "<Keyboard>/numpadEnter", "<Gamepad>/buttonSouth");
            restart = Create("<Keyboard>/r", "<Gamepad>/select");
            toggleVr = Create("<Keyboard>/v");
            screenshot = Create("<Keyboard>/f12");
        }

        private static InputAction Create(params string[] bindings)
        {
            var action = new InputAction(type: InputActionType.Button);
            foreach (string binding in bindings)
                action.AddBinding(binding);
            action.Enable();
            return action;
        }

        private static bool Pressed(InputAction action)
        {
            if (action == null)
            {
                EnsureActions();
                return false;
            }
            if (!action.enabled)
                action.Enable();
            return action.WasPressedThisFrame();
        }
#else
        private static bool KeyLeft => Pressed(KeyCode.A, KeyCode.LeftArrow);
        private static bool KeyRight => Pressed(KeyCode.D, KeyCode.RightArrow);
        private static bool KeyJump => Pressed(KeyCode.W, KeyCode.UpArrow, KeyCode.Space);
        private static bool KeySlide => Pressed(KeyCode.S, KeyCode.DownArrow, KeyCode.LeftControl);
        private static bool KeyPause => Pressed(KeyCode.Escape, KeyCode.P);
        private static bool KeyStart => Pressed(KeyCode.Space, KeyCode.Return, KeyCode.KeypadEnter);
        private static bool KeyRestart => Pressed(KeyCode.R);
        private static bool KeyToggleVr => Pressed(KeyCode.V);
        private static bool KeyScreenshot => Pressed(KeyCode.F12);

        private static bool Pressed(params KeyCode[] keys)
        {
            foreach (KeyCode key in keys)
            {
                if (Input.GetKeyDown(key))
                    return true;
            }
            return false;
        }
#endif
    }
}

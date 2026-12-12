using EndlessRunner.Core;
using EndlessRunner.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EndlessRunner.VR
{
    /// <summary>
    /// VR mode of the runner. Created automatically in every scene that has a <see cref="GameManager"/>.
    /// On the start screen V switches VR mode on and off (the status is shown above the Play button):
    /// - with a headset (OpenXR runtime: Meta Quest Link, SteamVR, ...) the game runs in the headset;
    /// - without a headset a VR simulator runs on the monitor: hold the right mouse button and move the mouse
    ///   to move the "head" (left/right = lean, up = hop, down = crouch).
    ///
    /// In VR mode it:
    /// - shows the run in first person: the camera sits at the runner's eyes and is moved by the head; the body is
    ///   hidden (only its shadow stays), the view lowers smoothly when sliding and follows jumps only partly,
    ///   and the game never pitches or rolls the camera, to limit motion sickness;
    /// - turns body movement into game input: lean left/right changes lane, a small hop jumps, a crouch slides;
    /// - maps the controllers: stick left/right lane, stick up/A/X jump, stick down slide, trigger/A start,
    ///   B/Y restart, Menu pause, stick click recenter;
    /// - moves the UI into world space in front of the player and gives haptic feedback for coins and crashes;
    /// - pauses the game when the headset is taken off.
    /// </summary>
    [DefaultExecutionOrder(-200)] // Inject input before GameManager (-100) and PlayerController (0) read it.
    public sealed class VrRig : MonoBehaviour
    {
        public enum Mode { Off, Headset, Simulator }

        private static readonly XRNode[] Hands = { XRNode.LeftHand, XRNode.RightHand };

        /// <summary>Requested by the player with V; kept across scene reloads (restart).</summary>
        private static bool vrRequested;

        [Header("First-person view (comfort)")]
        [Tooltip("Eye height as a fraction of the runner's standing capsule height.")]
        [SerializeField, Range(0.5f, 1f)] private float eyeHeightFactor = 0.92f;
        [Tooltip("Eye height while sliding, in metres above the ground.")]
        [SerializeField, Min(0.2f)] private float slideEyeHeight = 0.55f;
        [Tooltip("How fast the view lowers and rises for a slide, in metres per second.")]
        [SerializeField, Min(0.1f)] private float eyeHeightSpeed = 5f;
        [Tooltip("Part of the jump height the view follows (0 = horizon fixed, 1 = full jump).")]
        [SerializeField, Range(0f, 1f)] private float jumpFollow = 0.6f;
        [Tooltip("Eye position in front of the capsule centre.")]
        [SerializeField] private float eyeForward = 0.15f;

        [Header("World-space UI")]
        [SerializeField] private Vector3 uiOffset = new Vector3(0f, -0.05f, 1.2f);
        [SerializeField, Min(0.0001f)] private float uiScale = 0.0008f;

        [Header("Head gestures (metres from the calibrated pose)")]
        [SerializeField] private bool headGestures = true;
        [SerializeField, Min(0.05f)] private float leanThreshold = 0.18f;
        [SerializeField, Min(0.05f)] private float jumpThreshold = 0.12f;
        [SerializeField, Min(0.05f)] private float crouchThreshold = 0.25f;

        [Header("Controllers")]
        [SerializeField, Range(0.3f, 1f)] private float stickThreshold = 0.7f;

        [Header("Haptics (amplitude, seconds)")]
        [SerializeField] private Vector2 coinHaptic = new Vector2(0.25f, 0.05f);
        [SerializeField] private Vector2 crashHaptic = new Vector2(0.9f, 0.35f);

        [Header("Simulator (no headset)")]
        [Tooltip("Metres of head movement per pixel of mouse movement while the right mouse button is held.")]
        [SerializeField, Min(0.0001f)] private float simulatorMetresPerPixel = 0.003f;
        [SerializeField, Min(0f)] private float simulatorReturnSpeed = 1.5f;

        private readonly HandState[] handStates = { new HandState(), new HandState() };

        private GameManager gameManager;
        private PlayerController player;
        private Camera viewCamera;
        private Canvas canvas;
        private TMP_Text statusText;

        private Mode mode = Mode.Off;
        private float baseY;
        private float standingEyeHeight;
        private float eyeHeight;
        private Vector3 neutralHeadPosition;
        private float neutralYaw;
        private bool leanLatched;
        private bool jumpLatched;
        private bool crouchLatched;
        private Vector3 simulatedHead;

        public Mode CurrentMode => mode;

        // ---------- Bootstrap ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Statics survive play sessions when "Reload Domain" is off.
            vrRequested = false;
            Application.quitting -= StopXr;
            Application.quitting += StopXr;
        }

        // AfterSceneLoad also runs when "Reload Scene" is off (sceneLoaded does not fire then).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateForFirstScene()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            CreateIfNeeded();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode loadMode) => CreateIfNeeded();

        private static void CreateIfNeeded()
        {
            if (Application.isBatchMode || FindAnyObjectByType<VrRig>() != null || FindAnyObjectByType<GameManager>() == null)
                return;
            new GameObject("VR Rig").AddComponent<VrRig>();
        }

        private void Awake()
        {
            gameManager = FindAnyObjectByType<GameManager>();
            player = FindAnyObjectByType<PlayerController>();
            viewCamera = Camera.main;
            canvas = FindAnyObjectByType<Canvas>();
        }

        private void Start()
        {
            CreateStatusText();
            if (vrRequested)
                Activate(XRSettings.isDeviceActive ? Mode.Headset : Mode.Simulator);
            UpdateStatusText();
        }

        private void OnDestroy()
        {
            if (mode == Mode.Off)
                return;

            Application.onBeforeRender -= ApplyHeadPose;
            player.CoinCollected -= HandleCoin;
            player.Crashed -= HandleCrash;
            gameManager.StateChanged -= HandleStateChanged;
        }

        // ---------- Switching VR on and off ----------

        private void ToggleVr()
        {
            vrRequested = !vrRequested;
            if (vrRequested)
                StartXr();
            else
                StopXr();

            // Rebuilding the scene is the simplest way to restore (or set up) camera and UI for the chosen mode.
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>Starts OpenXR. Logs errors and leaves the simulator when no OpenXR runtime / headset is available.</summary>
        private static void StartXr()
        {
            XRManagerSettings manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (manager == null)
                return;

            if (manager.activeLoader == null)
                manager.InitializeLoaderSync();
            if (manager.activeLoader != null)
                manager.StartSubsystems();
            else
                Debug.LogWarning("[Endless Runner] Nie wykryto gogli VR / środowiska OpenXR (Meta Quest Link, SteamVR). Włączono symulator VR.");
        }

        private static void StopXr()
        {
            XRManagerSettings manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (manager == null || manager.activeLoader == null)
                return;

            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }

        // ---------- Frame loop ----------

        private void Update()
        {
            if (gameManager == null || player == null || viewCamera == null)
                return;

            if (RunnerInput.Screenshot)
                SaveScreenshot();

            if (gameManager.State == GameState.Ready && RunnerInput.ToggleVr)
            {
                ToggleVr();
                return;
            }

            if (mode == Mode.Off)
                return;

            if (mode == Mode.Simulator)
                UpdateSimulatedHead();

            RunnerAction actions = mode == Mode.Headset ? ReadControllers() : RunnerAction.None;
            if (gameManager.State == GameState.Playing)
            {
                actions |= ReadHeadGestures();
                if (mode == Mode.Headset)
                    PauseIfHeadsetRemoved();
            }

            if (actions != RunnerAction.None)
                RunnerInput.Inject(actions);
        }

        private void LateUpdate()
        {
            if (mode == Mode.Off)
                return;

            FollowPlayer(Time.deltaTime);
            ApplyHeadPose();
        }

        private void Activate(Mode newMode)
        {
            mode = newMode;

            if (viewCamera.TryGetComponent(out CameraFollow follow))
                follow.enabled = false;
            // With OpenXR the camera is not tracked automatically: ApplyHeadPose sets its local pose every frame.
            viewCamera.transform.SetParent(transform, false);
            viewCamera.transform.localPosition = Vector3.zero;
            viewCamera.transform.localRotation = Quaternion.identity;
            viewCamera.nearClipPlane = Mathf.Min(viewCamera.nearClipPlane, 0.05f);

            baseY = player.transform.position.y;
            float capsuleHeight = player.TryGetComponent(out CharacterController capsule) ? capsule.height : 1.8f;
            standingEyeHeight = eyeHeight = capsuleHeight * eyeHeightFactor;
            transform.SetPositionAndRotation(TargetPosition(), Quaternion.identity);
            HideBody();

            MoveUiToWorldSpace();
            ShowVrHints();
            Calibrate();

            Application.onBeforeRender += ApplyHeadPose;
            player.CoinCollected += HandleCoin;
            player.Crashed += HandleCrash;
            gameManager.StateChanged += HandleStateChanged;
            Debug.Log($"[Endless Runner] Tryb VR: {(mode == Mode.Headset ? "gogle" : "symulator")}.");
        }

        // ---------- View ----------

        /// <summary>The runner's eyes: lane position from the player, height from standing/sliding, jumps followed only partly.</summary>
        private Vector3 TargetPosition()
        {
            Vector3 playerPosition = player.transform.position;
            float jump = Mathf.Max(0f, playerPosition.y - baseY) * jumpFollow;
            return new Vector3(playerPosition.x, baseY + jump + eyeHeight, playerPosition.z + eyeForward);
        }

        private void FollowPlayer(float deltaTime)
        {
            float targetEye = player.IsSliding ? slideEyeHeight : standingEyeHeight;
            eyeHeight = Mathf.MoveTowards(eyeHeight, targetEye, eyeHeightSpeed * deltaTime);
            transform.position = TargetPosition();
        }

        /// <summary>F12: game view to Docs/Screenshots next to the Assets folder (in a build: next to the game data).</summary>
        private void SaveScreenshot()
        {
            string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Docs", "Screenshots"));
            System.IO.Directory.CreateDirectory(folder);
            string label = mode == Mode.Off ? "monitor" : "vr";
            string path = System.IO.Path.Combine(folder, $"{label}_{System.DateTime.Now:HHmmss_fff}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log($"[Endless Runner] Zrzut ekranu: {path}");
        }

        /// <summary>The camera is inside the runner's head, so the body is not drawn; its shadow stays for a sense of presence.</summary>
        private void HideBody()
        {
            foreach (Renderer bodyRenderer in player.GetComponentsInChildren<Renderer>())
                bodyRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        private void ApplyHeadPose()
        {
            if (viewCamera == null || !TryGetHeadPose(out Vector3 position, out Quaternion rotation))
                return;

            Quaternion recenter = Quaternion.Euler(0f, -neutralYaw, 0f);
            viewCamera.transform.localPosition = recenter * (position - neutralHeadPosition);
            viewCamera.transform.localRotation = recenter * rotation;
        }

        private void Calibrate()
        {
            if (!TryGetHeadPose(out Vector3 position, out Quaternion rotation))
                return;

            neutralHeadPosition = position;
            neutralYaw = rotation.eulerAngles.y;
            leanLatched = jumpLatched = crouchLatched = false;
        }

        private bool TryGetHeadPose(out Vector3 position, out Quaternion rotation)
        {
            if (mode == Mode.Simulator)
            {
                position = simulatedHead;
                rotation = Quaternion.identity;
                return true;
            }

            position = Vector3.zero;
            rotation = Quaternion.identity;

            InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!head.isValid)
                head = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (!head.isValid)
                return false;

            bool hasPosition = head.TryGetFeatureValue(CommonUsages.centerEyePosition, out position)
                               || head.TryGetFeatureValue(CommonUsages.devicePosition, out position);
            bool hasRotation = head.TryGetFeatureValue(CommonUsages.centerEyeRotation, out rotation)
                               || head.TryGetFeatureValue(CommonUsages.deviceRotation, out rotation);
            return hasPosition && hasRotation;
        }

        /// <summary>Simulator: right mouse button + mouse movement moves the head; released, it drifts back to neutral.</summary>
        private void UpdateSimulatedHead()
        {
            bool held = false;
            Vector2 delta = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                held = mouse.rightButton.isPressed;
                delta = mouse.delta.ReadValue();
            }
#else
            held = Input.GetMouseButton(1);
            delta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
#endif
            if (held)
            {
                simulatedHead += new Vector3(delta.x, delta.y, 0f) * simulatorMetresPerPixel;
                simulatedHead.x = Mathf.Clamp(simulatedHead.x, -0.4f, 0.4f);
                simulatedHead.y = Mathf.Clamp(simulatedHead.y, -0.5f, 0.3f);
            }
            else
            {
                simulatedHead = Vector3.MoveTowards(simulatedHead, Vector3.zero, simulatorReturnSpeed * Time.unscaledDeltaTime);
            }
        }

        // ---------- Input ----------

        private RunnerAction ReadHeadGestures()
        {
            if (!headGestures || !TryGetHeadPose(out Vector3 position, out _))
                return RunnerAction.None;

            Vector3 offset = Quaternion.Euler(0f, -neutralYaw, 0f) * (position - neutralHeadPosition);
            var actions = RunnerAction.None;

            // Each gesture fires once and re-arms when the head comes back towards the neutral pose.
            if (!leanLatched && Mathf.Abs(offset.x) > leanThreshold)
            {
                actions |= offset.x < 0f ? RunnerAction.Left : RunnerAction.Right;
                leanLatched = true;
            }
            else if (leanLatched && Mathf.Abs(offset.x) < leanThreshold * 0.5f)
            {
                leanLatched = false;
            }

            if (!jumpLatched && offset.y > jumpThreshold)
            {
                actions |= RunnerAction.Jump;
                jumpLatched = true;
            }
            else if (jumpLatched && offset.y < jumpThreshold * 0.5f)
            {
                jumpLatched = false;
            }

            if (!crouchLatched && offset.y < -crouchThreshold)
            {
                actions |= RunnerAction.Slide;
                crouchLatched = true;
            }
            else if (crouchLatched && offset.y > -crouchThreshold * 0.5f)
            {
                crouchLatched = false;
            }

            return actions;
        }

        private RunnerAction ReadControllers()
        {
            var actions = RunnerAction.None;
            for (int i = 0; i < Hands.Length; i++)
            {
                InputDevice device = InputDevices.GetDeviceAtXRNode(Hands[i]);
                if (!device.isValid)
                    continue;

                HandState hand = handStates[i];
                if (hand.Primary.Pressed(device, CommonUsages.primaryButton))
                    actions |= RunnerAction.Jump | RunnerAction.Start;
                if (hand.Trigger.Pressed(device, CommonUsages.triggerButton))
                    actions |= RunnerAction.Start;
                if (hand.Secondary.Pressed(device, CommonUsages.secondaryButton))
                    actions |= RunnerAction.Restart;
                if (hand.Menu.Pressed(device, CommonUsages.menuButton))
                    actions |= RunnerAction.Pause;
                if (hand.StickClick.Pressed(device, CommonUsages.primary2DAxisClick))
                    Calibrate();

                actions |= hand.ReadStick(device, stickThreshold);
            }
            return actions;
        }

        private void PauseIfHeadsetRemoved()
        {
            InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (head.isValid && head.TryGetFeatureValue(CommonUsages.userPresence, out bool present) && !present)
                gameManager.Pause();
        }

        // ---------- Feedback ----------

        private void HandleCoin(int value) => Pulse(coinHaptic);

        private void HandleCrash() => Pulse(crashHaptic);

        private void HandleStateChanged(GameState state)
        {
            // The player stands in a neutral pose when starting or resuming, so take that as the new zero.
            if (state == GameState.Playing)
                Calibrate();
        }

        private static void Pulse(Vector2 haptic)
        {
            foreach (XRNode node in Hands)
            {
                InputDevice device = InputDevices.GetDeviceAtXRNode(node);
                if (device.isValid && device.TryGetHapticCapabilities(out HapticCapabilities capabilities) && capabilities.supportsImpulse)
                    device.SendHapticImpulse(0, haptic.x, haptic.y);
            }
        }

        // ---------- UI ----------

        /// <summary>A screen-space overlay is not drawn in the headset, so the canvas becomes a panel in front of the player.</summary>
        private void MoveUiToWorldSpace()
        {
            if (canvas == null)
                return;

            Vector2 size = canvas.TryGetComponent(out CanvasScaler scaler) ? scaler.referenceResolution : new Vector2(1920f, 1080f);
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = viewCamera;

            var rect = (RectTransform)canvas.transform;
            rect.SetParent(transform, false);
            rect.sizeDelta = size;
            rect.localPosition = uiOffset;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * uiScale;
        }

        private void ShowVrHints()
        {
            if (canvas == null)
                return;

            if (mode == Mode.Headset)
            {
                SetText("StartScreen/Prompt", "Wciśnij A lub spust, aby zacząć");
                SetText("StartScreen/Controls",
                    "Wychyl się – zmiana toru     Podskocz / A – skok     Kucnij / gałka w dół – ślizg     Menu – pauza     Wciśnij gałkę – kalibracja");
                SetText("PauseMenu/Hint", "Menu – wznów     B / Y – zagraj od nowa");
            }
            else
            {
                SetText("StartScreen/Controls",
                    "Przytrzymaj PPM i ruszaj myszą jak głową: w bok – zmiana toru, w górę – skok, w dół – ślizg (klawiatura też działa)");
            }
        }

        /// <summary>A copy of the start screen's controls line, placed above the Play button, showing the VR mode.</summary>
        private void CreateStatusText()
        {
            Transform template = canvas != null ? canvas.transform.Find("StartScreen/Controls") : null;
            if (template == null)
                return;

            GameObject status = Instantiate(template.gameObject, template.parent);
            status.name = "VrStatus";
            var rect = (RectTransform)status.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 165f);
            rect.sizeDelta = new Vector2(1700f, 50f);
            statusText = status.GetComponent<TMP_Text>();
            statusText.color = new Color(1f, 0.78f, 0.2f);
            statusText.fontSize = 32f;
        }

        private void UpdateStatusText()
        {
            if (statusText == null)
                return;

            statusText.text = mode switch
            {
                Mode.Headset => "Tryb VR: gogle aktywne     V – wyłącz VR",
                Mode.Simulator => "Tryb VR: symulator (nie wykryto gogli)     V – wyłącz VR",
                _ => "Tryb VR: wyłączony     V – włącz VR"
            };
        }

        private void SetText(string path, string content)
        {
            Transform target = canvas.transform.Find(path);
            if (target != null && target.TryGetComponent(out TMP_Text text))
                text.text = content;
        }

        // ---------- Helpers ----------

        private sealed class HandState
        {
            public readonly ButtonEdge Primary = new ButtonEdge();
            public readonly ButtonEdge Secondary = new ButtonEdge();
            public readonly ButtonEdge Trigger = new ButtonEdge();
            public readonly ButtonEdge Menu = new ButtonEdge();
            public readonly ButtonEdge StickClick = new ButtonEdge();
            private bool stickLatched;

            public RunnerAction ReadStick(InputDevice device, float threshold)
            {
                if (!device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 stick))
                    return RunnerAction.None;

                if (stickLatched)
                {
                    if (stick.magnitude < threshold * 0.5f)
                        stickLatched = false;
                    return RunnerAction.None;
                }

                RunnerAction action = RunnerAction.None;
                if (stick.x <= -threshold) action = RunnerAction.Left;
                else if (stick.x >= threshold) action = RunnerAction.Right;
                else if (stick.y >= threshold) action = RunnerAction.Jump;
                else if (stick.y <= -threshold) action = RunnerAction.Slide;

                stickLatched = action != RunnerAction.None;
                return action;
            }
        }

        private sealed class ButtonEdge
        {
            private bool wasDown;

            public bool Pressed(InputDevice device, InputFeatureUsage<bool> usage)
            {
                bool down = device.TryGetFeatureValue(usage, out bool value) && value;
                bool pressed = down && !wasDown;
                wasDown = down;
                return pressed;
            }
        }
    }
}

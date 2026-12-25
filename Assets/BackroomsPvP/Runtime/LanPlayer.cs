using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace BackroomsPvP
{
    [RequireComponent(typeof(NetworkObject), typeof(NetworkTransform), typeof(CharacterController))]
    public sealed partial class LanPlayer : NetworkBehaviour
    {
        public Camera LocalCamera;
        public Renderer BodyRenderer;
        [Min(0.1f)] public float WalkSpeed = 4f;
        [Min(0.01f)] public float MouseSensitivity = 0.12f;

        private const double InputInterval = 1.0 / 30.0;
        private const double InputTimeout = 0.25;
        private CharacterController controller;
        private NetworkTransform networkTransform;
        private AudioListener localListener;
        private Vector3 cameraOffset;
        private ShadowCastingMode bodyShadows;
        private Vector2 serverAxes;
        private float serverYaw;
        private float lookYaw;
        private float lookPitch;
        private float verticalVelocity;
        private double lastServerInput;
        private double nextInputSend;
        private uint outgoingInputSequence;
        private InputSequenceGate receivedInput;
        private bool localViewActive;
        private readonly FixedStepViewPosition hostView = new FixedStepViewPosition();
        public bool HostViewSmoothing { get; private set; } = true;

#if UNITY_EDITOR || DEBUG
        private Vector2 testAxes;
        private bool testSprint, testCrouch;
        private TestKey testInput;
        // Keys that a test holds down: for 0.15 seconds after its latest word, and at least until the next frame, however long that takes.
        private struct TestKey
        {
            private double until; private int frame;
            public bool Down => Time.realtimeSinceStartupAsDouble < until || Time.frameCount <= frame;
            public void Hold() { until = Time.realtimeSinceStartupAsDouble + 0.15; frame = Time.frameCount + 1; }
            public void Release() { until = 0; frame = 0; }
        }
#endif

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            networkTransform = GetComponent<NetworkTransform>();
            controller.enabled = false;
            if (LocalCamera != null)
            {
                cameraOffset = LocalCamera.transform.localPosition;
                localListener = LocalCamera.GetComponent<AudioListener>();
            }
            if (BodyRenderer != null) bodyShadows = BodyRenderer.shadowCastingMode;
            SetLocalView(false);
            CreateFlashlight();
            CreateLifePresentation();
            CreateBodyFrame();
        }

        public override void OnNetworkSpawn()
        {
            serverYaw = lookYaw = transform.eulerAngles.y;
            inputStamp = CurrentRunStamp;
            outgoingInputSequence = 0;
            receivedInput = default;
#if UNITY_EDITOR || DEBUG
            SuspendTestInputSending = false;
#endif
            hostView.Reset(transform.position);
            controller.enabled = IsServer;
            nextInteraction = 0;
            nextServerAttack = 0; ClearAttackFeedback();
            ResetCodeEntry();
            CodeReplyCount = 0;
            if (IsServer)
            {
                // Reject NetworkTransform.SetState requests: only validated input moves this player.
                networkTransform.OnClientRequestChange = RejectClientTransform;
            }
            SetLocalView(IsOwner);
            SpawnFlashlight();
            SpawnLife();
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer) RoomTestRun.Active?.DropCarriedItemsOnServer(OwnerClientId, GroundOnServer);
            ClearChaseOnServer();
            ClearHeldMap();
            RestoreCctvView();
            bool wasLocal = localViewActive;
            life.OnValueChanged -= LifeChanged;
            rejoinedSpectator.OnValueChanged -= SpectatorModeChanged;
            remoteHitCollider.enabled = false;
            CancelRescueOnServer();
            ClearAttackFeedback(); nextServerAttack = 0;
            ResetCodeEntry();
            SetLocalView(false);
            controller.enabled = false;
            networkTransform.OnClientRequestChange = null;
            serverAxes = Vector2.zero;
            receivedInput = default;
            outgoingInputSequence = 0;
#if UNITY_EDITOR || DEBUG
            SuspendTestInputSending = false;
#endif
            verticalVelocity = 0f;
            hostView.Reset(transform.position);
            if (flashlight != null) flashlight.enabled = false;
            if (wasLocal) SetCursorLocked(false);
        }

        private void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            SyncRunStamp();
            SyncLifeInput();
            StepUsePress();
            StepHand();
            StepGun();
            if (CodeWindowOpen)
            {
                UpdateCodeWindow(Keyboard.current);
                return;
            }
            if (CctvAllowed)
            {
                SetCursorLocked(false);
                var stationKeyboard = Keyboard.current;
                if (Application.isFocused && stationKeyboard != null &&
                    (stationKeyboard.eKey.wasPressedThisFrame || stationKeyboard.escapeKey.wasPressedThisFrame)) TryLeaveCctvStation();
                return;
            }
            if (!GameplayAllowed || Life.Condition == SurvivorCondition.Eliminated) { SetCursorLocked(false); return; }
            Vector2 axes = Vector2.zero;
            bool sprint = false, crouch = false;
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
#if UNITY_EDITOR || DEBUG
            if (IsHost && Application.isFocused && keyboard != null && keyboard.f8Key.wasPressedThisFrame)
                HostViewSmoothing = !HostViewSmoothing;
            // The host's test keys jump to the places a round uses. Not while a code is typed: the digits belong to it.
            if (IsHost && Application.isFocused && keyboard != null && !CodeWindowOpen && RoomTestRun.Active != null)
                RoomTestRun.Active.HostJumpKeys(keyboard);
            if (RoomTestRun.Active != null) RoomTestRun.Active.HostPipeView(this);
#endif
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) SetCursorLocked(false);
            bool alreadyLocked = Cursor.lockState == CursorLockMode.Locked;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Vector2 position = mouse.position.ReadValue();
                bool overSessionPanel = (position.x < 360f && position.y > Screen.height - 240f) ||
                                        OverVoicePanel(position) || RoomTestRun.IsOverPvpPanel(position);
                if (!overSessionPanel) SetCursorLocked(true);
            }
            if (Cursor.lockState == CursorLockMode.Locked && Application.isFocused)
            {
                if (keyboard != null)
                {
                    axes.x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                    axes.y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
                    sprint = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                    crouch = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed || keyboard.cKey.isPressed;
                    if (keyboard.spaceKey.wasPressedThisFrame) jumpPresses++;
                    if (keyboard.fKey.wasPressedThisFrame) TryToggleFlashlight();
                }
                if (mouse != null)
                {
                    Vector2 delta = LocalLookSettings.ScaleDelta(mouse.delta.ReadValue(), MouseSensitivity);
                    lookYaw = (lookYaw + delta.x) % 360f;
                    lookPitch = Mathf.Clamp(lookPitch - delta.y, -85f, 85f);
                    // A click that only captures the mouse must not also swing.
                    if (alreadyLocked && mouse.leftButton.wasPressedThisFrame) RequestAttack(lookYaw, lookPitch);
                    if (alreadyLocked && mouse.rightButton.wasPressedThisFrame) RequestLunge();
                }
            }
#if UNITY_EDITOR || DEBUG
            if (testInput.Down) { axes = testAxes; sprint = testSprint; crouch = testCrouch; }
#endif
            crouchWish = crouch;
#if UNITY_EDITOR || DEBUG
            if (SuspendTestInputSending) return;
#endif
            if (Time.realtimeSinceStartupAsDouble >= nextInputSend)
            {
                nextInputSend = Time.realtimeSinceStartupAsDouble + InputInterval;
                ReadRescueInput(out ulong rescue, out uint rescueEpoch);
                ushort stone = ReadStoneInput(rescue);
                byte gate = ReadGateInput(rescue);
                ReadUseInput(ref rescue, ref rescueEpoch, ref gate, ref stone);
                SubmitInput(axes, lookYaw, lookPitch, inputStamp, inputLifeEpoch, rescue, rescueEpoch, sprint, gate, stone, crouch);
            }
        }

        private void SubmitInput(Vector2 axes, float yaw, float pitch, uint stamp, uint epoch,
            ulong rescue = ulong.MaxValue, uint rescueEpoch = 0, bool sprint = false, byte gate = 0, ushort stone = 0, bool crouch = false)
        {
            SubmitInputRpc(axes, sprint, yaw, pitch, stamp, epoch, unchecked(++outgoingInputSequence), rescue, rescueEpoch, gate, stone, BodyByte(crouch), HandByte);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner, Delivery = RpcDelivery.Unreliable)]
        private void SubmitInputRpc(Vector2 axes, bool sprint, float yaw, float pitch, uint stamp, uint epoch, uint sequence,
            ulong rescue = ulong.MaxValue, uint rescueEpoch = 0, byte gate = 0, ushort stone = 0, byte body = 0, byte hand = 0, RpcParams rpcParams = default)
        {
            if (!IsServer || rpcParams.Receive.SenderClientId != OwnerClientId || !AcceptPlayerInput(stamp, epoch) ||
                UsingCctvStation || !IsFinite(axes.x) || !IsFinite(axes.y) || !IsFinite(yaw) || !IsFinite(pitch)) return;
            if (!receivedInput.TryAccept(sequence)) return;
            axes.x = Mathf.Clamp(axes.x, -1f, 1f);
            axes.y = Mathf.Clamp(axes.y, -1f, 1f);
            serverAxes = Life.IsFree ? Vector2.ClampMagnitude(axes, 1f) : Vector2.zero;
            serverSprint = sprint && Life.IsFree;
            SetBodyInput(body);
            serverHandInput = hand;
            serverYaw = yaw % 360f;
            flashlightPitch.Value = Mathf.Clamp(pitch, -85f, 85f);
            lastServerInput = Time.realtimeSinceStartupAsDouble;
            // Hands that use a find do nothing else.
            bool use = (gate & UseKey) != 0;
            byte wedged = use ? (byte)(gate & ~UseKey) : (byte)0;        // with a wedge the button is held at a gate
            SetUseInput(use && wedged == 0, rescue, rescueEpoch);
            SetRescueInput(use ? ulong.MaxValue : rescue, use ? 0 : rescueEpoch);
            SetGateInput(use ? wedged : gate, use);
            SetStoneInput(use ? (ushort)0 : stone);
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || !controller.enabled) return;
            RecordPastOnServer();
            StepBodyOnServer();
            StepStaminaOnServer(GameplayAllowed && !UsingCctvStation && Life.IsFree &&
                Time.realtimeSinceStartupAsDouble - lastServerInput <= InputTimeout);
            AdvanceLungeOnServer();
            if (!GameplayAllowed) { serverAxes = Vector2.zero; verticalVelocity = 0; hostView.Reset(transform.position); CancelRescueOnServer(); return; }
            if (UsingCctvStation) { serverAxes = Vector2.zero; verticalVelocity = 0; hostView.Reset(transform.position); CancelRescueOnServer(); return; }
            UpdateRescueOnServer();
            Vector3 before = transform.position;
            if (Time.realtimeSinceStartupAsDouble - lastServerInput > InputTimeout) { serverAxes = Vector2.zero; serverSprint = false; }
            transform.rotation = Quaternion.Euler(0f, serverYaw, 0f);
            if (!Life.IsFree) { serverAxes = Vector2.zero; verticalVelocity = 0; hostView.Reset(transform.position); return; }
            if (DashOnServer()) { hostView.RecordStep(before, transform.position); return; }
            Vector3 velocity = transform.TransformDirection(new Vector3(serverAxes.x, 0f, serverAxes.y)) * ServerMoveSpeed(serverAxes);
            if (RoomTestRun.Active != null) velocity *= RoomTestRun.Active.DefenseSpeed(this);
            if (BodyAllowed) { MoveBodyOnServer(velocity); hostView.RecordStep(before, transform.position); return; }
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += -20f * Time.fixedDeltaTime;
            velocity.y = verticalVelocity;
            controller.Move(velocity * Time.fixedDeltaTime);
            hostView.RecordStep(before, transform.position); // Host spectators also follow authoritative remote players.
        }

        private void LateUpdate()
        {
            if (!IsSpawned) return;
            UpdateBodyShown();
            UpdateFootsteps();
            if (IsOwner && LocalCamera != null && !UpdateCctvView())
            {
                // Host presentation interpolates one physics step behind. Client NGO already interpolates.
                // Local look remains immediate. Neither path predicts or changes authoritative movement.
                Vector3 position = transform.position;
                if (IsServer && HostViewSmoothing)
                    position = hostView.Sample(position,
                        (float)((Time.timeAsDouble - Time.fixedTimeAsDouble) / Time.fixedDeltaTime));
                // Down with a crouch, or down at the lower bar of a gate: the lower of the two.
                Vector3 eye = ShownEyeOffset;
                eye.y = Mathf.Min(eye.y, cameraOffset.y + StepGateDip());
                LocalCamera.transform.SetPositionAndRotation(position + transform.TransformVector(eye), Quaternion.Euler(lookPitch, lookYaw, 0f));
            }
            if (IsOwner) { UpdateHeldMap(); ShowStoneRooms(); }
            WarmFlashlightShaders();
            UpdateFlashlightPose();
            UpdateInteraction();
            UpdateStoneAim();
            UpdateGateAim();
        }

        private (Vector3, Quaternion, Vector3) RejectClientTransform(Vector3 position, Quaternion rotation, Vector3 scale)
        {
            return (transform.position, transform.rotation, transform.localScale);
        }

        private void SetLocalView(bool active)
        {
            localViewActive = active;
            if (LocalCamera != null) LocalCamera.enabled = active;
            if (localListener != null) localListener.enabled = active;
            if (stationListener != null) stationListener.enabled = false;
            if (BodyRenderer != null) BodyRenderer.shadowCastingMode = active ? ShadowCastingMode.ShadowsOnly : bodyShadows;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && localViewActive)
            {
                CloseCodeWindow(false);
                SetCursorLocked(false);
            }
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

#if UNITY_EDITOR || DEBUG
        public void SetTestViewSmoothing(bool enabled)
        {
            if (Debug.isDebugBuild && IsSpawned && IsOwner && IsHost) HostViewSmoothing = enabled;
        }

#if UNITY_EDITOR || DEBUG
        // A test jump turns its own player's view. The next input carries the direction to the host.
        internal void FaceForTest(float yaw, float pitch)
        {
            if (!Debug.isDebugBuild || !IsSpawned || !IsOwner || !IsFinite(yaw) || !IsFinite(pitch)) return;
            lookYaw = yaw % 360f; lookPitch = Mathf.Clamp(pitch, -85f, 85f);
        }
#endif

        // Test driver calls this each frame; ownership and server validation still apply.
        public void SubmitTestInput(Vector2 axes, float yaw, float pitch = 0, bool sprint = false, bool crouch = false)
        {
            if (!Debug.isDebugBuild) return;
            if (!IsSpawned || !IsOwner || !IsFinite(axes.x) || !IsFinite(axes.y) || !IsFinite(yaw) || !IsFinite(pitch)) return;
            testAxes = axes; testSprint = sprint; testCrouch = crouch;
            lookYaw = yaw % 360f;
            lookPitch = Mathf.Clamp(pitch, -85f, 85f);
            testInput.Hold();
        }
#endif
    }
}

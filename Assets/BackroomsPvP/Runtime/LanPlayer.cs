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
        private bool localViewActive;

#if UNITY_EDITOR || DEBUG
        private Vector2 testAxes;
        private double testInputExpiresAt;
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
        }

        public override void OnNetworkSpawn()
        {
            serverYaw = lookYaw = transform.eulerAngles.y;
            controller.enabled = IsServer;
            if (IsServer)
            {
                // Reject NetworkTransform.SetState requests: only validated input moves this player.
                networkTransform.OnClientRequestChange = RejectClientTransform;
            }
            SetLocalView(IsOwner);
            SpawnFlashlight();
        }

        public override void OnNetworkDespawn()
        {
            bool wasLocal = localViewActive;
            SetLocalView(false);
            controller.enabled = false;
            networkTransform.OnClientRequestChange = null;
            serverAxes = Vector2.zero;
            verticalVelocity = 0f;
            if (flashlight != null) flashlight.enabled = false;
            if (wasLocal) SetCursorLocked(false);
        }

        private void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            Vector2 axes = Vector2.zero;
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) SetCursorLocked(false);
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Vector2 position = mouse.position.ReadValue();
                bool overSessionPanel = (position.x < 360f && position.y > Screen.height - 240f) ||
                                        LanVoice.IsOverPanel(position);
                if (!overSessionPanel) SetCursorLocked(true);
            }
            if (Cursor.lockState == CursorLockMode.Locked && Application.isFocused)
            {
                if (keyboard != null)
                {
                    axes.x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                    axes.y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
                    if (keyboard.fKey.wasPressedThisFrame) TryToggleFlashlight();
                }
                if (mouse != null)
                {
                    Vector2 delta = mouse.delta.ReadValue() * MouseSensitivity;
                    lookYaw = (lookYaw + delta.x) % 360f;
                    lookPitch = Mathf.Clamp(lookPitch - delta.y, -85f, 85f);
                }
            }
#if UNITY_EDITOR || DEBUG
            if (Time.realtimeSinceStartupAsDouble < testInputExpiresAt) axes = testAxes;
#endif
            if (Time.realtimeSinceStartupAsDouble >= nextInputSend)
            {
                nextInputSend = Time.realtimeSinceStartupAsDouble + InputInterval;
                SubmitInputRpc(axes, lookYaw, lookPitch);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner, Delivery = RpcDelivery.Unreliable)]
        private void SubmitInputRpc(Vector2 axes, float yaw, float pitch, RpcParams rpcParams = default)
        {
            if (!IsServer || rpcParams.Receive.SenderClientId != OwnerClientId ||
                !IsFinite(axes.x) || !IsFinite(axes.y) || !IsFinite(yaw) || !IsFinite(pitch)) return;
            axes.x = Mathf.Clamp(axes.x, -1f, 1f);
            axes.y = Mathf.Clamp(axes.y, -1f, 1f);
            serverAxes = Vector2.ClampMagnitude(axes, 1f);
            serverYaw = yaw % 360f;
            flashlightPitch.Value = Mathf.Clamp(pitch, -85f, 85f);
            lastServerInput = Time.realtimeSinceStartupAsDouble;
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || !controller.enabled) return;
            if (Time.realtimeSinceStartupAsDouble - lastServerInput > InputTimeout) serverAxes = Vector2.zero;
            transform.rotation = Quaternion.Euler(0f, serverYaw, 0f);
            Vector3 velocity = transform.TransformDirection(new Vector3(serverAxes.x, 0f, serverAxes.y)) * WalkSpeed;
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += -20f * Time.fixedDeltaTime;
            velocity.y = verticalVelocity;
            controller.Move(velocity * Time.fixedDeltaTime);
        }

        private void LateUpdate()
        {
            if (!IsSpawned) return;
            if (IsOwner && LocalCamera != null)
            {
                // Local look is immediate; position waits for the server. No movement prediction yet.
                LocalCamera.transform.SetPositionAndRotation(transform.TransformPoint(cameraOffset),
                    Quaternion.Euler(lookPitch, lookYaw, 0f));
            }
            UpdateFlashlightPose();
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
            if (BodyRenderer != null) BodyRenderer.shadowCastingMode = active ? ShadowCastingMode.ShadowsOnly : bodyShadows;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && localViewActive) SetCursorLocked(false);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

#if UNITY_EDITOR || DEBUG
        // Test driver calls this each frame; ownership and server validation still apply.
        public void SubmitTestInput(Vector2 axes, float yaw, float pitch = 0)
        {
            if (!Debug.isDebugBuild) return;
            if (!IsSpawned || !IsOwner || !IsFinite(axes.x) || !IsFinite(axes.y) || !IsFinite(yaw) || !IsFinite(pitch)) return;
            testAxes = axes;
            lookYaw = yaw % 360f;
            lookPitch = Mathf.Clamp(pitch, -85f, 85f);
            testInputExpiresAt = Time.realtimeSinceStartupAsDouble + 0.15;
        }
#endif
    }
}

using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // Part of the existing player NetworkBehaviour, so no prefab component order changes are needed.
    public sealed partial class LanPlayer
    {
        [Header("Prototype flashlight")]
        [Min(1f)] public float FlashlightRange = 18f;
        [Min(0f)] public float FlashlightIntensity = 60f;
        [Range(10f, 90f)] public float FlashlightAngle = 50f;
        private readonly NetworkVariable<bool> flashlightOn = new NetworkVariable<bool>(false,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> flashlightPitch = new NetworkVariable<float>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private Light flashlight;
        private float displayedPitch;
        private bool flashlightWarmupPending;
        public int FlashlightWarmedMaterials { get; private set; }

        public bool FlashlightIsOn => IsSpawned && FlashlightRoleAllowed && flashlightOn.Value;
        public bool FlashlightRoleAllowed => RoomTestRun.Active == null ||
            RoomTestRun.Active.AssignedRole(OwnerClientId) != VoiceRole.Monster;
        public float FlashlightAimPitch => flashlightPitch.Value;

        private void CreateFlashlight()
        {
            var mount = new GameObject("Flashlight");
            mount.transform.SetParent(transform, false);
            flashlight = mount.AddComponent<Light>();
            flashlight.enabled = false;
            flashlight.type = LightType.Spot;
            flashlight.color = new Color(1f, 0.96f, 0.86f);
            flashlight.range = FlashlightRange;
            flashlight.intensity = FlashlightIntensity;
            flashlight.spotAngle = FlashlightAngle;
            flashlight.innerSpotAngle = FlashlightAngle * 0.6f;
            flashlight.shadows = LightShadows.Soft;
            flashlight.shadowStrength = 1;
            flashlight.renderMode = LightRenderMode.ForcePixel;
        }

        private void SpawnFlashlight()
        {
            // A new player starts off. Existing players keep their state when another client joins.
            if (IsServer) { flashlightOn.Value = false; flashlightPitch.Value = 0; }
            displayedPitch = flashlightPitch.Value;
            // Every local view, the monster's too, sees survivors' soft-shadowed beams. Warm once the scene objects exist.
            flashlightWarmupPending = IsOwner;
            FlashlightWarmedMaterials = 0;
            UpdateFlashlightPose();
        }

        private void WarmFlashlightShaders()
        {
            if (!flashlightWarmupPending) return;
            flashlightWarmupPending = false;
            FlashlightWarmedMaterials = FlashlightShaderWarmup.Warm(LocalCamera, flashlight);
        }

        public bool TryToggleFlashlight()
        {
            if (!IsSpawned || !IsOwner || !GameplayAllowed || !FlashlightRoleAllowed || Life.Condition == SurvivorCondition.Eliminated) return false;
            ToggleFlashlightRpc(inputStamp, inputLifeEpoch);
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ToggleFlashlightRpc(uint stamp, uint epoch, RpcParams rpcParams = default)
        {
            if (!IsServer || rpcParams.Receive.SenderClientId != OwnerClientId || !FlashlightRoleAllowed || !AcceptPlayerInput(stamp, epoch)) return;
            flashlightOn.Value = !flashlightOn.Value;
        }

        internal void TurnOffFlashlightOnServer()
        {
            if (IsServer && IsSpawned) flashlightOn.Value = false;
        }

        private void UpdateFlashlightPose()
        {
            if (flashlight == null) return;
            flashlight.enabled = FlashlightIsOn;
            bool directView = IsOwner && remoteViewMode == 0;
            displayedPitch = directView ? lookPitch :
                Mathf.LerpAngle(displayedPitch, flashlightPitch.Value, 1f - Mathf.Exp(-18f * Time.deltaTime));
            Quaternion aim = directView ? Quaternion.Euler(lookPitch, lookYaw, 0) :
                Quaternion.Euler(displayedPitch, transform.eulerAngles.y, 0);
            // Keep the local beam attached to the rendered eye when host movement is interpolated.
            Vector3 eye = directView && LocalCamera != null && LocalCamera.enabled
                ? LocalCamera.transform.position : transform.TransformPoint(ShownEyeOffset);
            // Keep the light in front of the capsule to avoid its own body blocking the beam.
            flashlight.transform.SetPositionAndRotation(eye + aim * new Vector3(0.18f, -0.12f, 0.5f), aim);
        }

#if UNITY_EDITOR || DEBUG
        public Light TestFlashlight => flashlight;

        public void SendTestPitch(float pitch)
        {
            if (Debug.isDebugBuild && IsSpawned && IsOwner)
                SubmitInput(Vector2.zero, lookYaw, pitch, inputStamp, inputLifeEpoch);
        }
#endif
    }
}

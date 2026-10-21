using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        public const float InteractionReach = 2.5f;
        private const double InteractionInterval = 0.35;
        private RoomSwitch lookedAtSwitch;
        private double nextInteraction;

        private void UpdateInteraction()
        {
            lookedAtSwitch = null;
            if (!IsOwner || LocalCamera == null || !LocalCamera.enabled ||
                Cursor.lockState != CursorLockMode.Locked || !Application.isFocused) return;
            if (Physics.Raycast(LocalCamera.transform.position, LocalCamera.transform.forward, out var hit,
                InteractionReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                lookedAtSwitch = hit.collider.GetComponentInParent<RoomSwitch>();
            if (lookedAtSwitch != null && lookedAtSwitch.IsSpawned && Keyboard.current != null &&
                Keyboard.current.eKey.wasPressedThisFrame)
                RequestInteraction(lookedAtSwitch.NetworkObject, lookYaw, lookPitch);
        }

        private bool RequestInteraction(NetworkObject target, float yaw, float pitch)
        {
            if (!IsSpawned || !IsOwner || target == null || !target.IsSpawned) return false;
            InteractRpc(new NetworkObjectReference(target), yaw, pitch);
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void InteractRpc(NetworkObjectReference target, float yaw, float pitch, RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || rpcParams.Receive.SenderClientId != OwnerClientId ||
                !IsFinite(yaw) || !IsFinite(pitch) || pitch < -85 || pitch > 85) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < nextInteraction) return;
            nextInteraction = now + InteractionInterval;
            if (!target.TryGet(out var networkObject, NetworkManager) || !networkObject.IsSpawned ||
                !networkObject.TryGetComponent<RoomSwitch>(out var panel)) return;
            // Origin comes only from the server's player, never a camera position supplied by the client.
            Vector3 origin = transform.TransformPoint(cameraOffset);
            Vector3 direction = Quaternion.Euler(pitch, yaw % 360, 0) * Vector3.forward;
            if (!Physics.Raycast(origin, direction, out var hit, InteractionReach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                hit.collider.GetComponentInParent<RoomSwitch>() != panel) return;
            panel.ToggleOnServer();
        }

        private void OnGUI()
        {
            if (!IsSpawned || !IsOwner || Cursor.lockState != CursorLockMode.Locked || !Application.isFocused) return;
            GUI.Label(new Rect(Screen.width * 0.5f - 5, Screen.height * 0.5f - 10, 20, 20), "+");
            if (lookedAtSwitch == null || !lookedAtSwitch.IsSpawned) return;
            GUI.Box(new Rect(Screen.width * 0.5f - 140, Screen.height * 0.5f + 28, 280, 30),
                "E: turn test panel " + (lookedAtSwitch.IsOn ? "OFF" : "ON"));
        }

#if UNITY_EDITOR || DEBUG
        public bool SendTestInteraction(NetworkObject target, float yaw, float pitch = 0)
        { return Debug.isDebugBuild && RequestInteraction(target, yaw, pitch); }
#endif
    }
}

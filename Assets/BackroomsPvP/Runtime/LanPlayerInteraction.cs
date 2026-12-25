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
        private string securityPrompt;
        private double nextInteraction;

        private void UpdateInteraction()
        {
            if (CodeWindowOpen) return;
            lookedAtSwitch = null;
            lookedAtTerminal = null;
            lookedAtPrisoner = null;
            lookedAtDefense = null;
            lookedAtStation = null;
            securityPrompt = null;
            if (!IsOwner || (!PuzzleInteractionAllowed && !CanAttack) || HandsAtFind || LocalCamera == null || !LocalCamera.enabled ||
                Cursor.lockState != CursorLockMode.Locked || !Application.isFocused)
                return;
            if (TryLookAtInteraction(out var hit))
            {
                lookedAtDefense = hit.collider.GetComponent<DefenseTarget>();
                if (PuzzleInteractionAllowed)
                {
                    lookedAtSwitch = hit.collider.GetComponentInParent<RoomSwitch>();
                    lookedAtTerminal = hit.collider.GetComponentInParent<RoomCodeTerminal>();
                    lookedAtPrisoner = hit.collider.GetComponentInParent<LanPlayer>();
                    lookedAtStation = hit.collider.GetComponent<CctvStationTarget>();
                    securityPrompt = RoomTestRun.Active?.SecurityPrompt(hit.collider as BoxCollider, OwnerClientId);
                    if (securityPrompt != null && Cursed && hit.collider == RoomTestRun.Active.MapPickup) securityPrompt = "Your hand is cursed.";
                }
            }
            if (lookedAtTerminal != null && lookedAtTerminal.IsSpawned && !lookedAtTerminal.IsSolved &&
                Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                OpenCodeWindow(lookedAtTerminal);
                return;
            }
            if (lookedAtStation != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                RequestInteraction(lookedAtStation.Run.NetworkObject, lookYaw, lookPitch);
            if (PuzzleInteractionAllowed && lookedAtDefense != null && lookedAtDefense.Kind == DefenseTargetKind.Switch &&
                Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                RequestInteraction(lookedAtDefense.Run.NetworkObject, lookYaw, lookPitch);
            if (lookedAtSwitch != null && lookedAtSwitch.IsSpawned && Keyboard.current != null &&
                Keyboard.current.eKey.wasPressedThisFrame)
                RequestInteraction(lookedAtSwitch.NetworkObject, lookYaw, lookPitch);
            if (securityPrompt != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                RequestInteraction(RoomTestRun.Active.NetworkObject, lookYaw, lookPitch);
        }

        private bool TryLookAtInteraction(out RaycastHit hit) =>
            Physics.Raycast(LocalCamera.transform.position, LocalCamera.transform.forward, out hit,
                InteractionReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private bool RequestInteraction(NetworkObject target, float yaw, float pitch)
        {
            if (!IsSpawned || !IsOwner || !PuzzleInteractionAllowed || target == null || !target.IsSpawned) return false;
            InteractRpc(new NetworkObjectReference(target), yaw, pitch, inputStamp, inputLifeEpoch);
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void InteractRpc(NetworkObjectReference target, float yaw, float pitch, uint stamp, uint epoch, RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || rpcParams.Receive.SenderClientId != OwnerClientId || !PuzzleInteractionAllowed || HandsAtFindOnServer || !AcceptPlayerInput(stamp, epoch) ||
                !IsFinite(yaw) || !IsFinite(pitch) || pitch < -85 || pitch > 85) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < nextInteraction) return;
            nextInteraction = now + InteractionInterval;
            if (!CanReachInteraction(target, yaw, pitch, out var networkObject, out var hit)) return;
            if (networkObject.TryGetComponent<RoomSwitch>(out var panel)) panel.ToggleOnServer();
            else if (networkObject == RoomTestRun.Active?.NetworkObject && CanReachCctvStation(yaw, pitch))
            {
                if (RoomTestRun.Active.TakeCctvStationOnServer(this))
                {
                    serverYaw = yaw % 360; flashlightPitch.Value = pitch;
                    transform.rotation = Quaternion.Euler(0, serverYaw, 0);
                    serverAxes = Vector2.zero; CancelRescueOnServer();
                }
            }
            else if (networkObject == RoomTestRun.Active?.NetworkObject && CanReachDefense(DefenseTargetKind.Switch, yaw, pitch))
                RoomTestRun.Active.ActivateDefenseOnServer();
            else if (networkObject == RoomTestRun.Active?.NetworkObject)
                RoomTestRun.Active.TryUseSecurityAccessOnServer(this, hit as BoxCollider);
        }

        private bool CanReachInteraction(NetworkObjectReference target, float yaw, float pitch, out NetworkObject networkObject, out Collider collider)
        {
            networkObject = null;
            collider = null;
            if (!IsFinite(yaw) || !IsFinite(pitch) || pitch < -85 || pitch > 85 ||
                !target.TryGet(out networkObject, NetworkManager) || !networkObject.IsSpawned) return false;
            // Origin comes only from the server's player, never a camera position supplied by the client.
            Vector3 origin = PhysicalEye;
            Vector3 direction = Quaternion.Euler(pitch, yaw % 360, 0) * Vector3.forward;
            if (!Physics.Raycast(origin, direction, out var hit, InteractionReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                hit.collider.GetComponentInParent<NetworkObject>() != networkObject) return false;
            collider = hit.collider;
            return true;
        }

        private void OnGUI()
        {
            if (!IsSpawned || !IsOwner) return;
            if (CodeWindowOpen)
            {
                DrawCodeWindow();
                return;
            }
            DrawGlassesTint();
            DrawStunned();
            DrawLifeStatus();
            DrawStamina();
            DrawBar();
            if (Cursor.lockState != CursorLockMode.Locked || !Application.isFocused) return;
            GUI.Label(new Rect(Screen.width * 0.5f - 5, Screen.height * 0.5f - 10, 20, 20), "+");
            DrawAttackFeedback();
            DrawBodyPrompt();
            DrawFindNote();
            if (DrawFindPrompt()) return;       // hands that use a find: E does nothing
            DrawCodePrompt();
            DrawRescuePrompt();
            DrawDefensePrompt();
            DrawCctvStationPrompt();
            DrawGatePrompt(); DrawStonePrompt();
            if (PuzzleInteractionAllowed && securityPrompt != null)
                GUI.Box(new Rect(Screen.width * 0.5f - 170, Screen.height * 0.5f + 28, 340, 40), securityPrompt);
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

using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        private readonly NetworkVariable<SurvivorState> life = new NetworkVariable<SurvivorState>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> rejoinedSpectator = new NetworkVariable<bool>(false,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private CapsuleCollider remoteHitCollider;
        private uint inputLifeEpoch;
        public SurvivorState Life => life.Value;
        public bool RejoinedSpectator => IsSpawned && rejoinedSpectator.Value;
        public bool IsProtected => IsSpawned && Life.IsFree && NetworkManager.ServerTime.Time < Life.ProtectedUntil;
        private bool AcceptPlayerInput(uint stamp, uint epoch) => AcceptRunInput(stamp) &&
            epoch == Life.Epoch && Life.Condition != SurvivorCondition.Eliminated;

        private void CreateLifePresentation()
        {
            // Clients have no enabled CharacterController. Supply a stationary query collider for E aiming.
            remoteHitCollider = gameObject.AddComponent<CapsuleCollider>();
            remoteHitCollider.center = new Vector3(0, 1, 0); remoteHitCollider.height = 2;
            remoteHitCollider.radius = 0.35f; remoteHitCollider.enabled = false;
        }

        private void SpawnLife()
        {
            if (IsServer)
                rejoinedSpectator.Value = RoomTestRun.Active != null &&
                    RoomTestRun.Active.IsRejoinedSpectatorConnection(OwnerClientId);
            rejoinedSpectator.OnValueChanged += SpectatorModeChanged;
            life.OnValueChanged += LifeChanged;
            if (IsServer) life.Value = Life.Reset();
            inputLifeEpoch = Life.Epoch;
            RefreshLifePresentation();
        }

        private void SpectatorModeChanged(bool previous, bool current) => RefreshLifePresentation();

        private void LifeChanged(SurvivorState before, SurvivorState after)
        {
            // A healed player goes on with what they do.
            if (IsServer && before.Epoch != after.Epoch)
            {
                serverAxes = Vector2.zero; verticalVelocity = 0; lastServerInput = 0;
                CancelRescueOnServer();
                if (after.Condition == SurvivorCondition.Eliminated) flashlightOn.Value = false;
            }
            RefreshLifePresentation();
        }

        private void RefreshLifePresentation()
        {
            bool visible = !RejoinedSpectator && Life.Condition != SurvivorCondition.Eliminated;
            if (BodyRenderer != null) BodyRenderer.enabled = visible;
            controller.enabled = IsSpawned && IsServer && visible;
            remoteHitCollider.enabled = IsSpawned && !IsServer && !IsOwner && visible;
        }

        private void SyncLifeInput()
        {
            if (inputLifeEpoch == Life.Epoch) return;
            inputLifeEpoch = Life.Epoch;
            ResetCodeEntry();
            lookedAtSwitch = null; lookedAtPrisoner = null;
            lookedAtDefense = null;
            nextInputSend = 0;
            hostView.Reset(transform.position);
#if UNITY_EDITOR || DEBUG
            testAxes = Vector2.zero; testInput.Release(); testRescueKey.Release();
            testRepairExpires = 0;
#endif
        }

        internal void ResetLifeOnServer()
        {
            if (!IsSpawned || !IsServer) return;
            rejoinedSpectator.Value = false;
            life.Value = Life.Reset();
        }

        internal bool ReceiveHitOnServer(bool seen)
        {
            var run = RoomTestRun.Active;
            if (!IsServer || run == null || !run.PvpRunning || run.AssignedRole(OwnerClientId) != VoiceRole.Survivor) return false;
            var next = Life;
            if (!next.Hit(seen, NetworkManager.ServerTime.Time)) return false;
            Vector3 destination=default;
            if(!next.IsFree && !run.TryGetHoldingPosition(OwnerClientId,out destination))return false;
            run.ReleaseCctvStationOnServer(OwnerClientId);
            if (!next.IsFree) run.DropCarriedItemsOnServer(OwnerClientId, GroundOnServer);
            life.Value = next;
            if (!next.IsFree)
            {
                ResetForRunOnServer(destination);
                RefreshLifePresentation();
                run.CheckPvpOutcome(); // A capture can leave only the teammates already waiting at the exit.
            }
            NetworkManager.GetComponent<LanVoice>()?.PvpStateChanged();
            Debug.Log("[BPVP-LIFE] Player=" + OwnerClientId + " state=" + Life.Condition + " captures=" + Life.Captures);
            return true;
        }

        internal void RescueOnServer()
        {
            var next = Life;
            if (!IsServer || !next.Rescue(NetworkManager.ServerTime.Time)) return;
            life.Value = next; // Stay at the holding spot and walk out, with three seconds of immunity.
            NetworkManager.GetComponent<LanVoice>()?.PvpStateChanged();
            Debug.Log("[BPVP-LIFE] Rescued player=" + OwnerClientId + " captures=" + Life.Captures);
        }

        // Host: a bandage is around this survivor's arm.
        private void HealOnServer()
        {
            var next = Life;
            if (!IsServer || !next.Heal()) return;
            life.Value = next;
            Debug.Log("[BPVP-LIFE] Healed player=" + OwnerClientId + " captures=" + Life.Captures);
        }

        public const float LifeBoxWidth = 380;
        private void DrawLifeStatus()
        {
            if (RoomTestRun.Active == null || !RoomTestRun.Active.PvpRunning ||
                RoomTestRun.Active.AssignedRole(OwnerClientId) != VoiceRole.Survivor) return;
            if (CctvAllowed || SpectatingAllowed) return;
            string text = Life.Condition + " | Captures " + Life.Captures + "/2";
            if (Life.Condition == SurvivorCondition.Injured) text += TreatedLine() ?? (RoomTestRun.Active.FindSetShown != null ? "\nAnother hit captures you. A bandage heals it." : "\nAnother hit captures you.");
            if (Life.Condition == SurvivorCondition.Imprisoned) text += "\n" + VoicePanelText.Prisoner(NetworkManager.GetComponent<LanVoice>().HasRadio);
            if (Life.Condition == SurvivorCondition.Eliminated) text += "\nOut for this round. Left/right: spectate.\nNormal voice/audio unavailable.";
            if (IsProtected) text += "\nRescue protection: " + (Life.ProtectedUntil - NetworkManager.ServerTime.Time).ToString("0.0") + " s";
            GUI.Box(new Rect(10, Screen.height - 170, LifeBoxWidth, 78), text);
        }
    }
}

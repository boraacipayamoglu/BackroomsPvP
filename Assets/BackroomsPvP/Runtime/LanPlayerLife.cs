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
            if (IsServer)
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
            codeDraft = ""; lookedAtTerminal = null; lookedAtSwitch = null; lookedAtPrisoner = null;
            lookedAtDefense = null;
            codeFeedbackUntil = 0; LastCodeResult = CodeSubmitResult.None;
            nextInputSend = 0;
            hostView.Reset(transform.position);
#if UNITY_EDITOR || DEBUG
            testAxes = Vector2.zero; testInputExpiresAt = 0; testRescueExpires = 0;
            testRepairExpires = 0;
#endif
        }

        internal void ResetLifeOnServer()
        {
            if (!IsSpawned || !IsServer) return;
            rejoinedSpectator.Value = false;
            life.Value = Life.Reset();
        }

        private bool ReceiveHitOnServer(bool seen)
        {
            var run = RoomTestRun.Active;
            if (!IsServer || run == null || !run.PvpRunning || run.AssignedRole(OwnerClientId) != VoiceRole.Survivor) return false;
            var next = Life;
            if (!next.Hit(seen, NetworkManager.ServerTime.Time)) return false;
            Vector3 destination=default;
            if(!next.IsFree && !run.TryGetHoldingPosition(OwnerClientId,out destination))return false;
            run.ReleaseCctvStationOnServer(OwnerClientId);
            if (!next.IsFree) run.DropSecurityCardOnServer(OwnerClientId, transform.position);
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

        private void RescueOnServer()
        {
            var next = Life;
            if (!IsServer || !next.Rescue(NetworkManager.ServerTime.Time)) return;
            life.Value = next; // Stay at the holding spot and walk out, with three seconds of immunity.
            NetworkManager.GetComponent<LanVoice>()?.PvpStateChanged();
            Debug.Log("[BPVP-LIFE] Rescued player=" + OwnerClientId + " captures=" + Life.Captures);
        }

        private void DrawLifeStatus()
        {
            if (RoomTestRun.Active == null || !RoomTestRun.Active.PvpRunning ||
                RoomTestRun.Active.AssignedRole(OwnerClientId) != VoiceRole.Survivor) return;
            if (CctvAllowed || SpectatingAllowed) return;
            string text = Life.Condition + " | Captures " + Life.Captures + "/2";
            if (Life.Condition == SurvivorCondition.Injured) text += "\nAnother hit captures you. Injury does not heal yet.";
            if (Life.Condition == SurvivorCondition.Imprisoned) text += "\nCall a teammate. They must aim at you and hold E for 2 s.";
            if (Life.Condition == SurvivorCondition.Eliminated) text += "\nOut for this round. Left/right: spectate.\nNormal voice/audio unavailable.";
            if (IsProtected) text += "\nRescue protection: " + (Life.ProtectedUntil - NetworkManager.ServerTime.Time).ToString("0.0") + " s";
            GUI.Box(new Rect(10, Screen.height - 170, 380, 78), text);
        }
    }
}

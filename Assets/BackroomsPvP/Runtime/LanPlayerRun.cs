using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        private uint inputStamp;
        internal uint RepositionEpoch { get; private set; }
        public uint InputStamp => inputStamp;
        private uint CurrentRunStamp => RoomTestRun.Active != null ? RoomTestRun.Active.Stamp : 0;
        private bool GameplayAllowed
        {
            get
            {
                if (RejoinedSpectator) return false;
                var run = RoomTestRun.Active;
                return run == null || run.GameplayOpen &&
                    (!run.PvpRunning || run.AssignedRole(OwnerClientId) != VoiceRole.Unknown);
            }
        }
        private bool PuzzleInteractionAllowed => GameplayAllowed && Life.IsFree && !UsingCctvStation && (RoomTestRun.Active == null ||
            !RoomTestRun.Active.PvpEnabled || RoomTestRun.Active.AssignedRole(OwnerClientId) == VoiceRole.Survivor);
        private bool AcceptRunInput(uint requestStamp) => GameplayAllowed && requestStamp == CurrentRunStamp;

        private void SyncRunStamp()
        {
            uint current = CurrentRunStamp;
            if (inputStamp == current) return;
            ClearAttackFeedback();
            lookedAtPrisoner = null;
            lookedAtDefense = null;
            ResetCodeEntry();
            lookedAtSwitch = null;
            CodeReplyCount = 0;
            nextInputSend = 0;
#if UNITY_EDITOR || DEBUG
            testAxes = Vector2.zero; testInput.Release();
            testRescueKey.Release(); testGateKey.Release(); testStoneKey.Release(); testUseKey.Release();
            testRepairExpires = 0;
#endif
            if ((current & 1) == 0)
            {
                lookYaw = 90; lookPitch = 0;
                hostView.Reset(transform.position);
            }
            SetCursorLocked(false);
            // Adopt the new stamp only after clearing inputs and local feedback.
            inputStamp = current;
        }

        internal void ResetForRunOnServer(Vector3 position)
        {
            if (!IsSpawned || !IsServer) return;
            RepositionEpoch++;
            serverAxes = Vector2.zero; serverYaw = 90; verticalVelocity = 0; ForgetPastOnServer();
            lastServerInput = 0; nextInteraction = 0; flashlightPitch.Value = 0;
            nextServerAttack = 0; ClearChaseOnServer(); StandOnServer();
            CancelRescueOnServer(); ClearGateOnServer(); ClearStoneHoldOnServer(); ClearFindUseOnServer();
            controller.enabled = false;
            networkTransform.Teleport(position, Quaternion.Euler(0, 90, 0), transform.localScale);
            RefreshLifePresentation();
            hostView.Reset(position);
            Physics.SyncTransforms();
        }

#if UNITY_EDITOR || DEBUG
        public void SendTestStaleMovement(uint stamp, Vector2 axes, float yaw)
        { if (Debug.isDebugBuild && IsSpawned && IsOwner) SubmitInput(axes, yaw, 0, stamp, Life.Epoch); }
        public void SendTestStaleInteraction(uint stamp, NetworkObject target, float yaw)
        { if (Debug.isDebugBuild && IsSpawned && IsOwner) InteractRpc(new NetworkObjectReference(target), yaw, 0, stamp, Life.Epoch); }
        public void SendTestStaleCode(uint stamp, NetworkObject target, string code, float yaw)
        { if (Debug.isDebugBuild && IsSpawned && IsOwner) SubmitCodeRpc(new NetworkObjectReference(target), new FixedString32Bytes(code), yaw, 0, stamp, Life.Epoch); }
        public void SendTestStaleFlashlight(uint stamp)
        { if (Debug.isDebugBuild && IsSpawned && IsOwner) ToggleFlashlightRpc(stamp, Life.Epoch); }
        public void SendTestStaleCodeFeedback(uint stamp)
        { if (Debug.isDebugBuild && IsSpawned && IsServer) CodeResultRpc(CodeSubmitResult.Wrong, stamp, Life.Epoch); }
#endif
    }
}

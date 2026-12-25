using System;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // A player at the pipes of the stone puzzle (decision 135).
    public sealed partial class LanPlayer
    {
        // The end that this survivor stands at: their nearby voice goes into it. The host decides it, and only the survivor's own
        // computer is told, because the screen says when the pipe takes the voice.
        private readonly NetworkVariable<PipeMouth> atPipe = new NetworkVariable<PipeMouth>(PipeMouth.None,
            NetworkVariableReadPermission.Owner, NetworkVariableWritePermission.Server);
        internal PipeMouth AtPipe => IsSpawned && (IsOwner || IsServer) ? atPipe.Value : PipeMouth.None;

        internal void SetAtPipeOnServer(PipeMouth end)
        {
            if (IsServer && IsSpawned && atPipe.Value != end) atPipe.Value = end;
        }

        private double knocksUntil;      // host: until then this player's knocks are still going on
        private double fistUntil;        // owner: until then the own fist is still on its way

        // Owner: E was pressed with a look at this end. The fist goes there at once; the host says who hears it.
        private void KnockOn(PipeMouth end)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < fistUntil || gateHold.Value.Gate != 0 || Stunned) return;
            fistUntil = now + StoneRules.KnockSeconds;
            RoomTestRun.Active.ShowKnock(end);
            KnockRpc((byte)end, lookYaw, lookPitch, inputStamp, inputLifeEpoch);
        }

        // The monster may knock too, to fool or to frighten whoever listens at the other end. Hands at a gate or at the stone
        // puzzle and a cursed hand cannot.
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void KnockRpc(byte end, float yaw, float pitch, uint stamp, uint epoch, RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || rpcParams.Receive.SenderClientId != OwnerClientId || !GateAllowed || !AcceptPlayerInput(stamp, epoch) ||
                serverGate >= 0 || UsingFindOnServer || Stunned || serverStoneAct != StoneAct.None || CursedOnServer || !IsFinite(yaw) || !IsFinite(pitch) || pitch < -85 || pitch > 85 ||
                end < (byte)PipeMouth.Fire || end > (byte)PipeMouth.Stone) return;
            // One fist. Two knocks may still arrive together: the network does not keep the time between them.
            double now = Time.realtimeSinceStartupAsDouble;
            if (knocksUntil - now > StoneRules.KnockSeconds + 0.01) return;
            knocksUntil = Math.Max(now, knocksUntil) + StoneRules.KnockSeconds;
            if (RoomTestRun.Active != null)
                RoomTestRun.Active.KnockOnServer(this, (PipeMouth)end, new Ray(PhysicalEye, Quaternion.Euler(pitch, yaw, 0) * Vector3.forward));
        }

        // Host: this player hears this end ring.
        internal void RingOnServer(PipeMouth end)
        {
            if (IsServer && IsSpawned) RingRpc((byte)end, CurrentRunStamp);
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void RingRpc(byte end, uint stamp)
        {
            if (IsOwner && AcceptRunInput(stamp)) RoomTestRun.Active.RingPipe((PipeMouth)end);
        }

#if UNITY_EDITOR || DEBUG
        internal Vector2 TestLook => new Vector2(lookPitch, lookYaw);

        private bool testPress;
        // Test driver: one press of E on what the view offers, a thing or a pipe.
        public void PressTestKnock() { if (Debug.isDebugBuild && IsOwner && IsSpawned) testPress = true; }
        // Test driver: a knock that a changed client sends.
        public void SendTestKnock(PipeMouth end, float yaw, float pitch)
        {
            if (Debug.isDebugBuild && IsOwner && IsSpawned) KnockRpc((byte)end, yaw, pitch, inputStamp, inputLifeEpoch);
        }
#endif
    }
}

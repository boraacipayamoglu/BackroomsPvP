using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // A survivor's gate keys (decision 136). A press of E takes one that lies there; it hangs at the belt, beside the one thing in
    // the hands, until it is turned in a lock or its carrier is caught or leaves. Everyone sees it there.
    public sealed partial class LanPlayer
    {
        // Owner: a gate key under the look. A survivor who is caught drops several things around one place: the one whose middle the
        // look passes nearest is meant, not the one that it meets first.
        private void AimAtKeys(RoomTestRun run, Ray view)
        {
            var keys = run.GateKeys; int found = -1;
            float nearest = stoneAim.Thing != StoneThing.None ? StoneSet.Off(run.Stones, stoneAim.Thing, stoneAim.Paper, view) : float.MaxValue;
            for (int key = 0; key < GateRules.Keys; key++)
            {
                float distance = keys.Lies(key) ? FloorGateSet.SeesKey(keys[key].At, view, transform.position, 0) : -1;
                if (distance < 0 || stoneAim.Knock != PipeMouth.None && distance >= stoneAim.Distance) continue;
                float off = StoneSet.Off(view, keys[key].At + Vector3.up * FloorGateSet.KeyLift);
                if (off < nearest) { nearest = off; found = key; }
            }
            if (found >= 0) stoneAim = new StoneAim { Key = found + 1, Line = "Press E to take the gate key" };
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void TakeKeyRpc(byte key, float yaw, float pitch, uint stamp, uint epoch, RpcParams rpcParams = default)
        {
            if (key >= GateRules.Keys || !MayTakeOnServer(yaw, pitch, stamp, epoch, rpcParams, out var view)) return;
            // The press that takes a key starts nothing else until E has been let go.
            if (RoomTestRun.Active != null && RoomTestRun.Active.TakeGateKeyOnServer(this, key, view)) stoneFinished = true;
        }

        // Host: this player hears a gate.
        internal void HearGateOnServer(int gate, GateSound sound)
        {
            if (IsServer && IsSpawned) GateSoundRpc((byte)gate, (byte)sound, CurrentRunStamp);
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void GateSoundRpc(byte gate, byte sound, uint stamp)
        {
            if (IsOwner && AcceptRunInput(stamp)) RoomTestRun.Active.PlayGate(gate, (GateSound)sound);
        }

#if UNITY_EDITOR || DEBUG
        // Test driver: a press of E on a gate key that a changed client sends.
        public void SendTestKeyTake(int key, float yaw, float pitch)
        {
            if (Debug.isDebugBuild && IsOwner && IsSpawned) TakeKeyRpc((byte)key, yaw, pitch, inputStamp, inputLifeEpoch);
        }
#endif
    }
}

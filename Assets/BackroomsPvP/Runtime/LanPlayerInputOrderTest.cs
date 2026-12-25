using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
#if UNITY_EDITOR || DEBUG
        internal bool SuspendTestInputSending { get; set; }
        internal (uint Sequence, Vector2 Axes, float Yaw, float Pitch, double AcceptedAt,
            ulong HeldTarget, double HoldBegan) TestReceivedInput =>
            (receivedInput.Latest, serverAxes, serverYaw, flashlightPitch.Value,
                lastServerInput, rescueTarget, rescueBegan.Value);

        internal uint ReserveTestInputSequences(uint count = 1)
        {
            if (!Debug.isDebugBuild || !IsSpawned || !IsOwner || !SuspendTestInputSending) return 0;
            uint first = unchecked(outgoingInputSequence + 1);
            outgoingInputSequence = unchecked(outgoingInputSequence + count);
            return first;
        }

        // Inject arrival order through the real owner RPC. No validation bypass or life assignment.
        internal void SendTestSequencedInput(uint sequence, Vector2 axes, float yaw, float pitch,
            uint stamp, uint epoch, ulong target = ulong.MaxValue, uint targetEpoch = 0, bool sprint = false, byte gate = 0, byte body = 0, byte hand = 0)
        {
            if (Debug.isDebugBuild && IsSpawned && IsOwner && SuspendTestInputSending)
                SubmitInputRpc(axes, sprint, yaw, pitch, stamp, epoch, sequence, target, targetEpoch, gate, 0, body, hand);
        }
#endif
    }
}

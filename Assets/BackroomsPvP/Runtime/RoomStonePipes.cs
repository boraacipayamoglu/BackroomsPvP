using UnityEngine;

namespace BackroomsPvP
{
    // The pipes between the stone puzzle's rooms (decision 135).
    public sealed partial class RoomTestRun
    {
        // The opening of a pipe's end in this round. False on a floor without the puzzle, and for the end at the stone wall until
        // it is out of the wall: nothing may tell where it will come out.
        internal bool TryGetPipeMouth(PipeMouth end, out Vector3 at)
        {
            at = default;
            var set = StoneSetShown;
            return IsSpawned && PvpRunning && set != null && set.MouthAt(stones.Value, end, out at);
        }

        private readonly int[] pipeRings = new int[5];      // this computer's, by PipeMouth
        private StonePipesView stonePipes;

        // Host: a fist on an end of a pipe. It rings there and at the other end, for everybody alive near one of them, whoever
        // knocked. Nothing says who that was. After the test key L the host's own window says who heard it (NoteHostKnock).
        internal void KnockOnServer(LanPlayer player, PipeMouth end, Ray view)
        {
            var set = StoneSetShown;
            if (!IsServer || set == null || !PvpRunning || !GameplayOpen ||
                set.Knocks(stones.Value, end, view, player.transform.position, StoneSet.Slack) < 0) return;
            RingOnServer(end); RingOnServer(StoneSet.OtherEnd(end));
#if UNITY_EDITOR || DEBUG
            NoteHostKnock(end);
#endif
        }

        private void RingOnServer(PipeMouth end)
        {
            if (!TryGetPipeMouth(end, out var mouth) || !NetworkManager.TryGetComponent<LanVoice>(out var voice)) return;
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (voice.HearsAtPipe(client.ClientId, mouth) && client.PlayerObject.TryGetComponent<LanPlayer>(out var listener)) listener.RingOnServer(end);
        }

        // This computer's player hears an end ring. The message can come before the board that shows the pipe out of its wall: then
        // nothing rings.
        internal void RingPipe(PipeMouth end)
        {
            if (!TryGetPipeMouth(end, out _)) return;
            pipeRings[(int)end]++;
            if (stonePipes != null) stonePipes.Ring(end);
        }

        // How often this computer heard an end ring.
        internal int PipeRings(PipeMouth end) => pipeRings[(int)end];

        internal void ShowKnock(PipeMouth end) { if (stonePipes != null) stonePipes.Knock(end); }
        // A voice comes out of this end on this computer.
        internal void ShowPipeVoice(PipeMouth end) { if (stonePipes != null) stonePipes.Speak(end); }
    }
}

using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    // A nearby voice through the stone puzzle's pipes (decision 135).
    public sealed partial class LanVoice
    {
        // A frame out of a pipe also names the end where it sounds.
        private const int PipeEndBytes = sizeof(byte);

        // Host: the nearby voice of a survivor at a pipe also comes out of its other end. Whoever may hear it there gets a copy of
        // its own. True when somebody did.
        private bool RoutePipe(ulong from, VoiceParticipant sender, uint sequence, byte[] pcm)
        {
            var body = manager.ConnectedClients.TryGetValue(from, out var client) ? client.PlayerObject : null;
            var speaker = body != null ? body.GetComponent<LanPlayer>() : null;
            var end = speaker != null ? StoneSet.ComesOut(speaker.AtPipe) : PipeMouth.None;
            if (!TryGetPipeMouth(end, out var mouth)) return false;
            using var writer = new FastBufferWriter(DownBytes + PipeEndBytes, Allocator.Temp);
            VoiceWire.WriteFrameHeader(writer, revision, communicationContext, VoiceChannel.Pipe, sequence);
            writer.WriteValueSafe(from); writer.WriteValueSafe((byte)end); writer.WriteBytesSafe(pcm);
            bool heard = false;
            foreach (ulong id in manager.ConnectedClientsIds)
            {
                if (!Snapshot(id, out var recipient) || !VoiceRoutingPolicy.HearsPipe(sender, recipient, mouth)) continue;
                messaging.SendNamedMessage(Down, id, writer, NetworkDelivery.Unreliable);
                ForwardedPackets++; heard = true;
            }
            return heard;
        }

        // Host: this player hears what sounds at this opening, by the same rule as a voice out of it.
        internal bool HearsAtPipe(ulong client, Vector3 mouth) =>
            manager.IsServer && Snapshot(client, out var listener) && VoiceRoutingPolicy.HearsAtPipe(listener, mouth);

        // Host: this player hears a sound at that place.
        internal bool HearsAt(ulong client, Vector3 at, float metres) =>
            manager.IsServer && Snapshot(client, out var listener) && VoiceRoutingPolicy.HearsAt(listener, at, metres);

        private bool TryGetPipeMouth(PipeMouth end, out Vector3 at)
        {
            at = default;
            var run = RoomTestRun.Active;
            return run != null && roomLayout != null && run.Session != null && run.Session.Rooms == roomLayout && run.TryGetPipeMouth(end, out at);
        }

        // The end beside this computer's survivor. open: it takes a voice, and its other end is out of the wall.
        private PipeMouth TalksAt(LanPlayer player, out bool open)
        {
            var run = RoomTestRun.Active; var set = run != null ? run.StoneSetShown : null;
            var at = player.AtPipe != PipeMouth.None || set == null ? player.AtPipe : set.ListensAt(run.Stones, player.transform.position);
            open = TryGetPipeMouth(StoneSet.ComesOut(at), out _);
            return at;
        }

        private string TalkLineNow()
        {
            var player = LocalVoicePlayer;
            if (HasRadio || PartyVoice || !CanSpeak()) return null;
            var keyboard = Application.isFocused && KeysTalk(player) ? Keyboard.current : null;
            return VoicePanelText.TalkLine(TalksAt(player, out bool open), open, microphone != null, keyboard != null && keyboard.vKey.isPressed,
                keyboard != null && keyboard.bKey.isPressed, player.Life.IsFree && !player.CctvAllowed);
        }

        // Under the lines for E, between the two panels: a small window leaves little room there.
        private void DrawTalkLine()
        {
            string line = Application.isFocused && KeysTalk(LocalVoicePlayer) ? TalkLineNow() : null;
            if (line == null) return;
            talkStyle ??= new GUIStyle(GUI.skin.box) { wordWrap = true };
            float left = Mathf.Max(355, Screen.width * 0.5f - 190), wide = Mathf.Max(120, Mathf.Min(Screen.width * 0.5f + 190, Panel.x - 5) - left);
            GUI.Box(new Rect(left, TalkLineTop, wide, talkStyle.CalcHeight(new GUIContent(line), wide)), line, talkStyle);
        }
        private float TalkLineTop => LocalVoicePlayer.NoRoomToStand ? LanPlayer.BodyPrompt.yMax + 4 : LanPlayer.BodyPrompt.y;
        private GUIStyle talkStyle;

#if UNITY_EDITOR || DEBUG
        internal string TestTalkLine => TalkLineNow();
        internal float TestTalkLineTop => TalkLineTop;
        // Host only: a copy out of a pipe's end, made by hand, with this state of the voice.
        public void SendTestPipeDown(ulong recipient, ulong speaker, uint packetRevision, PipeMouth end, byte[] pcm)
        {
            if (!Debug.isDebugBuild || !manager.IsServer) return;
            using var writer = new FastBufferWriter(DownBytes + PipeEndBytes, Allocator.Temp);
            VoiceWire.WriteFrameHeader(writer, packetRevision, communicationContext, VoiceChannel.Pipe, ++testPipeSequence);
            writer.WriteValueSafe(speaker); writer.WriteValueSafe((byte)end); writer.WriteBytesSafe(pcm);
            messaging.SendNamedMessage(Down, recipient, writer, NetworkDelivery.Unreliable);
        }
        private uint testPipeSequence;
#endif
    }
}

using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class LanVoice
    {
        private const string SymbolUp = "BPVP.Symbol.Up.1", SymbolDown = "BPVP.Symbol.Down.1";
        private readonly Dictionary<ulong, RateState> symbolRates = new Dictionary<ulong, RateState>();
        private readonly Dictionary<ulong, uint> symbolSequences = new Dictionary<ulong, uint>();
        private readonly List<(string Text, double Until)> symbolHistory = new List<(string, double)>();
        private uint symbolSequence, symbolStamp, symbolRevision;
        private string symbolDraft = "", symbolStatus = "Choose up to 4 characters. No microphone needed.";
        private int symbolChannel;
        public long SymbolsReceived { get; private set; }
        public long SymbolsDisplayed { get; private set; }
        public long SymbolEchoes { get; private set; }
        public long SymbolsDropped { get; private set; }
        public int SymbolHistoryCount => symbolHistory.Count;
        public string LastSymbolText { get; private set; } = "";
        private uint CurrentSymbolStamp => RoomTestRun.Active != null ? RoomTestRun.Active.Stamp : 0;
        private bool SymbolsRunning => AutomaticRooms && manager.IsConnectedClient &&
            RoomTestRun.Active != null && RoomTestRun.Active.IsSpawned && RoomTestRun.Active.GameplayOpen;

        private void StartSymbols()
        {
            if (!AutomaticRooms) return;
            messaging.RegisterNamedMessageHandler(SymbolUp, ReceiveSymbolsUp);
            messaging.RegisterNamedMessageHandler(SymbolDown, ReceiveSymbolsDown);
            SymbolsReceived = SymbolsDisplayed = SymbolEchoes = SymbolsDropped = 0;
            symbolSequence = symbolStamp = symbolRevision = 0;
            ClearSymbolContent(); symbolRates.Clear(); symbolSequences.Clear();
        }

        private void StopSymbols()
        {
            if (AutomaticRooms && messaging != null)
            {
                messaging.UnregisterNamedMessageHandler(SymbolUp);
                messaging.UnregisterNamedMessageHandler(SymbolDown);
            }
            ClearSymbolContent(); symbolRates.Clear(); symbolSequences.Clear();
        }

        private void ClearSymbolContent()
        {
            symbolHistory.Clear(); LastSymbolText = ""; symbolDraft = "";
            symbolStatus = "Choose up to 4 characters. No microphone needed.";
        }

        private void UpdateSymbols()
        {
            if (!AutomaticRooms) return;
            uint stamp = CurrentSymbolStamp;
            if (stamp != symbolStamp || revision != symbolRevision)
            {
                ClearSymbolContent();
                symbolSequences.Clear();
                if (stamp != symbolStamp) symbolRates.Clear();
                symbolStamp = stamp; symbolRevision = revision;
            }
            symbolHistory.RemoveAll(entry => entry.Until <= Time.realtimeSinceStartupAsDouble);
            if (symbolHistory.Count == 0) LastSymbolText = "";
        }

        public bool TrySendSymbols(string text, VoiceChannel channel)
        {
            UpdateSymbols();
            if (!SymbolsRunning || !CanSpeak() || revision == 0 || !SymbolMessage.ValidText(text) ||
                (channel != VoiceChannel.Proximity && channel != VoiceChannel.Radio)) return false;
            var message = new SymbolMessage { Stamp = CurrentSymbolStamp, Revision = revision,
                Sequence = ++symbolSequence, Channel = channel, Text = text };
            symbolStatus = "Requested. Wait one second between messages.";
            SendSymbols(message);
            return true;
        }

        private void SendSymbols(SymbolMessage message)
        {
            if (messaging == null) return;
            if (manager.IsServer) RouteSymbols(manager.LocalClientId, message);
            else
            {
                using var writer = new FastBufferWriter(SymbolMessage.Bytes, Allocator.Temp);
                message.Write(writer);
                messaging.SendNamedMessage(SymbolUp, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        private void ReceiveSymbolsUp(ulong from, FastBufferReader reader)
        {
            if (!manager.IsServer) return;
            if (!SymbolMessage.Read(reader, out var message)) { SymbolsDropped++; return; }
            RouteSymbols(from, message);
        }

        private void RouteSymbols(ulong from, SymbolMessage message)
        {
            RefreshSpatialProfiles(); UpdateSymbols();
            if (!SymbolsRunning || message.Stamp != CurrentSymbolStamp || message.Revision != revision ||
                !SymbolMessage.ValidText(message.Text) ||
                (message.Channel != VoiceChannel.Proximity && message.Channel != VoiceChannel.Radio) ||
                !Snapshot(from, out var sender) || sender.Role != VoiceRole.Survivor ||
                (sender.LifeState != VoiceLifeState.Free && sender.LifeState != VoiceLifeState.Imprisoned) ||
                sender.AcousticArea < 0 || !(SpatialCommunication?.ContainsRegion(sender.Room, sender.AcousticArea) ?? false))
            { SymbolsDropped++; return; }
            double now = Time.realtimeSinceStartupAsDouble;
            if (!symbolRates.TryGetValue(from, out var rate)) symbolRates[from] = rate = new RateState();
            if ((rate.HasSequence && unchecked((int)(message.Sequence - rate.Sequence)) <= 0) || now < rate.Time)
            { SymbolsDropped++; return; }
            rate.Sequence = message.Sequence; rate.HasSequence = true; rate.Time = now + 1;
            using var writer = new FastBufferWriter(SymbolMessage.Bytes + 8, Allocator.Temp);
            writer.WriteValueSafe(from); message.Write(writer);
            foreach (ulong id in manager.ConnectedClientsIds)
            {
                // Self echo confirms server acceptance only; it never reveals whether anyone received it.
                if (id != from && (!Snapshot(id, out var recipient) ||
                    !VoiceRoutingPolicy.CanReceive(sender,recipient,message.Channel,SpatialCommunication))) continue;
                messaging.SendNamedMessage(SymbolDown, id, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        private void ReceiveSymbolsDown(ulong from, FastBufferReader reader)
        {
            if (from != NetworkManager.ServerClientId || reader.Length - reader.Position != SymbolMessage.Bytes + 8) return;
            reader.ReadValueSafe(out ulong speaker);
            if (!SymbolMessage.Read(reader, out var message)) return;
            UpdateSymbols();
            if (!SymbolsRunning || message.Stamp != CurrentSymbolStamp || message.Revision != revision ||
                !profiles.ContainsKey(speaker) || (symbolSequences.TryGetValue(speaker, out uint previous) &&
                unchecked((int)(message.Sequence - previous)) <= 0)) return;
            symbolSequences[speaker] = message.Sequence;
            bool own = speaker == manager.LocalClientId;
            if (own) { SymbolEchoes++; symbolStatus = "Sent. Only permitted listeners can receive it."; }
            else
            {
                SymbolsReceived++;
                if (muteAll || muted.Contains(speaker)) return;
                SymbolsDisplayed++;
            }
            LastSymbolText = message.Text;
            string line = (own ? "You" : "Player " + speaker) + " [" +
                (message.Channel == VoiceChannel.Radio ? "Radio" : "Nearby") + "]: " + message.Text;
            if (symbolHistory.Count == 4) symbolHistory.RemoveAt(0);
            symbolHistory.Add((line, Time.realtimeSinceStartupAsDouble + 12));
        }

        private void DrawSymbolPad()
        {
            if (!SymbolUiAvailable) return;
            GUILayout.Space(5);
            GUILayout.Label("SYMBOL MESSAGES | Esc to use the buttons");
            GUILayout.Label("Compose: " + symbolDraft.PadRight(4, '_'));
            bool prior = GUI.enabled;
            GUI.enabled = prior && SymbolsRunning && CanSpeak() && Application.isFocused && Cursor.lockState != CursorLockMode.Locked;
            foreach (string row in new[] { "01234", "56789", "+X=?" })
            {
                GUILayout.BeginHorizontal();
                foreach (char symbol in row)
                    if (GUILayout.Button(symbol.ToString()) && symbolDraft.Length < 4) symbolDraft += symbol;
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Erase") && symbolDraft.Length > 0) symbolDraft = symbolDraft.Substring(0, symbolDraft.Length - 1);
            if (GUILayout.Button("Clear")) symbolDraft = "";
            GUILayout.EndHorizontal();
            symbolChannel = GUILayout.Toolbar(symbolChannel, new[] { "Nearby", "Radio" });
            if (GUILayout.Button("Send symbols") && TrySendSymbols(symbolDraft,
                symbolChannel == 0 ? VoiceChannel.Proximity : VoiceChannel.Radio)) symbolDraft = "";
            GUI.enabled = prior;
            GUILayout.Label(!SymbolsRunning ? "Available during a running test." : !CanSpeak() ?
                "This profile cannot transmit." : symbolStatus);
            GUILayout.Space(5);
        }

        private void DrawSymbolHistory()
        {
            if (!SymbolUiAvailable || symbolHistory.Count == 0) return;
            GUILayout.BeginArea(new Rect(10, 250, 340, 132), GUI.skin.box);
            GUILayout.Label("RECENT SYMBOL MESSAGES");
            foreach (var entry in symbolHistory) GUILayout.Label(entry.Text);
            GUILayout.EndArea();
        }

        public bool SymbolUiAvailable => AutomaticRooms && (RoomTestRun.Active == null || !RoomTestRun.Active.PvpEnabled);

#if UNITY_EDITOR || DEBUG
        public void SendTestSymbols(string text, VoiceChannel channel, uint stamp, uint stateRevision,
            bool replay = false, bool forge = false)
        {
            if (!Debug.isDebugBuild || messaging == null) return;
            var message = new SymbolMessage { Text = text, Channel = channel, Stamp = stamp,
                Revision = stateRevision, Sequence = replay ? symbolSequence : ++symbolSequence };
            if (!forge) { SendSymbols(message); return; }
            using var writer = new FastBufferWriter(SymbolMessage.Bytes + 8, Allocator.Temp);
            writer.WriteValueSafe(manager.LocalClientId); message.Write(writer);
            messaging.SendNamedMessage(SymbolDown, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
        }
        public void SetTestSymbolMute(ulong id, bool value)
        { if (Debug.isDebugBuild) { if (value) muted.Add(id); else muted.Remove(id); ClearSymbolContent(); } }
#endif
    }
}

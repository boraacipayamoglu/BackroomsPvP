using UnityEngine;

namespace BackroomsPvP
{
    // What one hears of a gate (decision 136): it clunks into its latch, it bangs shut, its lock box falls to the floor, and the
    // monster punches at a locked one until it gives. A fist knocks a wedge into its rail (Blow), and the monster breaks it (Splinter; decision 137).
    public enum GateSound : byte { None, Latch, Shut, Lock, Punch, Break, Blow, Splinter }

    // The host says who hears a gate, by the rule of the pipes: everybody alive within so many metres, in whatever sector they
    // stand. A sound never comes from the board, so nobody who joins late hears an old one.
    public sealed partial class RoomTestRun
    {
        private readonly int[] gateSounds = new int[System.Enum.GetValues(typeof(GateSound)).Length];      // this computer's, by GateSound

        private void SoundGateOnServer(FloorGateSet set, int gate, GateSound sound)
        {
            if (!NetworkManager.TryGetComponent<LanVoice>(out var voice)) return;
            var at = set.Opening(gate).center;
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (client.PlayerObject != null && voice.HearsAt(client.ClientId, at, GateView.Heard(sound)) && client.PlayerObject.TryGetComponent<LanPlayer>(out var listener))
                    listener.HearGateOnServer(gate, sound);
        }

        // This computer's player hears a gate.
        internal void PlayGate(int gate, GateSound sound)
        {
            var set = GateSet;
            if (!PvpRunning || set == null || gate < 0 || gate >= set.Count) return;
            gateSounds[(int)sound]++;
            if (gateView != null) gateView.Sound(gate, sound);
        }

        // How often this computer heard a gate do that.
        internal int GateSounds(GateSound sound) => gateSounds[(int)sound];
    }
}

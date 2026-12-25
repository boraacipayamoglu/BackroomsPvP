using UnityEngine;

namespace BackroomsPvP
{
    // What one hears of a find (decision 137): a can that opens, somebody who drinks, a bandage and the stun gun.
    public enum FindSound : byte { None, Open, Gulp, Wind, Shot }

    // The host says who hears it, by the rule of the pipes and the gates. A sound never comes from the board, so nobody who joins
    // late hears an old one.
    public sealed partial class RoomTestRun
    {
        private readonly int[] findSounds = new int[System.Enum.GetValues(typeof(FindSound)).Length];      // this computer's, by FindSound

        internal void SoundFindOnServer(FindSound sound, Vector3 at)
        {
            if (!IsServer || !NetworkManager.TryGetComponent<LanVoice>(out var voice)) return;
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (client.PlayerObject != null && voice.HearsAt(client.ClientId, at, FindView.Heard(sound)) && client.PlayerObject.TryGetComponent<LanPlayer>(out var listener))
                    listener.HearFindOnServer(sound, at);
        }

        // This computer's player hears it.
        internal void PlayFind(FindSound sound, Vector3 at)
        {
            if (!PvpRunning || findView == null || sound == FindSound.None || (int)sound >= findSounds.Length) return;
            findSounds[(int)sound]++;
            findView.Sound(sound, at);
        }

        // How often this computer heard that.
        internal int FindSounds(FindSound sound) => findSounds[(int)sound];
    }
}

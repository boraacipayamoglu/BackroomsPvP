using System;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class LanSession
    {
        private readonly LanParticipantRegistry lanParticipants = new LanParticipantRegistry();
        private int lanProfile;
        public string LanProfileDirectory { get; private set; }
        internal bool TryGetParticipantId(ulong connection, out ulong participant)
        {
            participant = 0;
            return Rooms != null && manager != null && manager.IsServer && lanParticipants.TryGetParticipant(connection, out participant);
        }
        internal bool SelectLanProfile(int profile)
        {
            if (profile < 0 || profile > 3 || manager == null || manager.IsListening || manager.ShutdownInProgress) return false;
            lanProfile = profile; return true;
        }
        private void ConfigureLanIdentity()
        {
            string[] args = Environment.GetCommandLineArgs();
            lanProfile = LanLocalIdentity.ProfileFor(args);
            try { LanProfileDirectory = LanLocalIdentity.DirectoryFor(args); }
            catch (Exception exception)
            {
                LanProfileDirectory = null;
                Debug.LogWarning("[BPVP-IDENTITY] Invalid profile directory: " + exception.GetType().Name);
            }
        }
        private bool PrepareLanPayload(bool host)
        {
            try
            {
                if (!LanLocalIdentity.TryLoad(LanProfileDirectory, lanProfile, host, out var profile) ||
                    !LanJoinPayload.TryEncode(Protocol, profile, out var payload))
                { status = "LAN profile is invalid. Select another profile or repair its saved data."; return false; }
                manager.NetworkConfig.ConnectionData = payload; return true;
            }
            catch (Exception exception)
            {
                status = "LAN profile could not be loaded. Retry when its file is available.";
                Debug.LogWarning("[BPVP-IDENTITY] Profile load failed: " + exception.GetType().Name); return false;
            }
        }
        private void DrawLanProfile()
        {
            GUILayout.BeginHorizontal(); GUILayout.Label("LAN profile");
            if (lanProfile < 0) GUILayout.Label("Invalid launch profile");
            if (GUILayout.Button(lanProfile == 0 ? "Default" : "Local " + lanProfile, GUILayout.Width(90))) SelectLanProfile((lanProfile + 1) % 4);
            GUILayout.EndHorizontal();
        }
    }
}

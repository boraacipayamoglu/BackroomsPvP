using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    public sealed partial class LanVoice
    {
        private AudioClip microphone;
        private string device, microphoneStatus = "Microphone off. Enable it when ready to test.";
        private string[] devices = Array.Empty<string>();
        private int deviceIndex, readPosition, inputFrameSamples;
        private float[] inputSamples;
        private readonly float[] mono = new float[VoiceAudioBuffer.FrameSamples];
        private readonly byte[] encoded = new byte[VoiceAudioBuffer.FrameBytes];
        private VoiceChannel previousChannel;
        private float level;
        private double captureStarted;
        private bool captureHasSamples;
        private Vector2 scroll;
        private static Rect Panel => new Rect(Mathf.Max(365, Screen.width - 445), 10, 435, Mathf.Min(650, Screen.height - 20));
        public static bool IsOverPanel(Vector2 position)
        { return Panel.Contains(new Vector2(position.x, Screen.height - position.y)); }

        private bool CanSpeak()
        {
            var run = RoomTestRun.Active;
            if (run != null && run.PvpEnabled && run.AssignedRole(manager.LocalClientId) != VoiceRole.Survivor) return false;
            return manager.IsConnectedClient && profiles.TryGetValue(manager.LocalClientId, out var p) &&
                   p.Role == VoiceRole.Survivor &&
                   (p.Life == VoiceLifeState.Free || p.Life == VoiceLifeState.Imprisoned);
        }

        private void StartCapture()
        {
            StopCapture();
            if (!CanSpeak()) { microphoneStatus = "Your current test profile cannot transmit."; return; }
            try
            {
                devices = Microphone.devices;
                if (devices.Length == 0) { microphoneStatus = "No microphone found. Check OS microphone access and connect a device."; return; }
                deviceIndex = Mathf.Clamp(deviceIndex, 0, devices.Length - 1);
                device = devices[deviceIndex];
                Microphone.GetDeviceCaps(device, out int min, out int max);
                int rate = max == 0 ? VoiceAudioBuffer.SampleRate : Mathf.Clamp(VoiceAudioBuffer.SampleRate, min, max);
                // macOS prompts through its capture API; the built app includes NSMicrophoneUsageDescription.
                microphone = Microphone.Start(device, true, 1, rate);
                if (microphone == null) { microphoneStatus = "Microphone did not start. Check OS permission."; return; }
                inputFrameSamples = Math.Max(1, microphone.frequency / 50);
                inputSamples = new float[inputFrameSamples * microphone.channels];
                readPosition = 0; previousChannel = VoiceChannel.Unknown;
                captureStarted = Time.realtimeSinceStartupAsDouble;
                captureHasSamples = false;
                microphoneStatus = "Mic enabled. Hold V nearby or B radio while the mouse is captured.";
            }
            catch (Exception exception)
            { StopCapture(); microphoneStatus = "Microphone error: " + exception.Message; }
        }

        private void StopCapture()
        {
            if (microphone != null)
            {
                Microphone.End(device);
                Destroy(microphone); microphone = null;
            }
            if (inputSamples != null) Array.Clear(inputSamples, 0, inputSamples.Length);
            Array.Clear(mono, 0, mono.Length); Array.Clear(encoded, 0, encoded.Length);
            level = 0; previousChannel = VoiceChannel.Unknown;
            microphoneStatus = "Microphone off. Enable it when ready to test.";
        }

        private void OnApplicationFocus(bool focused) { if (!focused) StopCapture(); }

        private void UpdateCapture()
        {
            if (microphone == null) return;
            if (!CanSpeak()) { StopCapture(); return; }
            int position = Microphone.GetPosition(device);
            if (position > 0) captureHasSamples = true;
            if (!captureHasSamples && Time.realtimeSinceStartupAsDouble - captureStarted > 10)
            { StopCapture(); microphoneStatus = "No capture samples. Check OS microphone permission, then enable again."; return; }
            var keyboard = Keyboard.current;
            VoiceChannel channel = VoiceChannel.Unknown;
            if (Application.isFocused && Cursor.lockState == CursorLockMode.Locked && keyboard != null)
                channel = keyboard.bKey.isPressed ? VoiceChannel.Radio :
                    keyboard.vKey.isPressed ? VoiceChannel.Proximity : VoiceChannel.Unknown;
            if (position < 0) return;
            if (channel == VoiceChannel.Unknown || channel != previousChannel)
            { readPosition = position; previousChannel = channel; level = 0; return; }
            int available = (position - readPosition + microphone.samples) % microphone.samples;
            if (available > inputFrameSamples * 5)
            { readPosition = position; level = 0; return; } // Drop stale capture after a frame hitch.
            int channels = microphone.channels;
            for (int frame = 0; available >= inputFrameSamples && frame < 5; frame++)
            {
                if (!microphone.GetData(inputSamples, readPosition)) return;
                level = 0;
                for (int i = 0; i < mono.Length; i++)
                {
                    float source = i * (inputFrameSamples / (float)mono.Length);
                    int a = Math.Min((int)source, inputFrameSamples - 1), b = Math.Min(a + 1, inputFrameSamples - 1);
                    float value = 0;
                    for (int c = 0; c < channels; c++)
                        value += Mathf.Lerp(inputSamples[a * channels + c], inputSamples[b * channels + c], source - a);
                    mono[i] = value / channels;
                    level = Mathf.Max(level, Mathf.Abs(mono[i]));
                }
                VoiceAudioBuffer.Encode(mono, encoded);
                SendFrame(channel, encoded);
                readPosition = (readPosition + inputFrameSamples) % microphone.samples;
                available -= inputFrameSamples;
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(Panel, GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("VOICE TEST | V nearby / B radio | Esc releases mouse");
            if (!manager.IsConnectedClient)
                GUILayout.Label(AutomaticRooms ? "Host or join first. Use matching ATTACK-v12 builds." :
                    "Host or join first. Use matching LIGHT-v5 builds for this test.");
            else
            {
                GUILayout.Label("Local player " + manager.LocalClientId + " | default range 8 units");
                if (profiles.TryGetValue(manager.LocalClientId, out var local))
                    GUILayout.Label(local.Role + " / " + local.Life + " | Room " + local.Room + " | Area " + local.Area);
                if (AutomaticRooms) GUILayout.Label("Rooms follow your position. V: same room, within 8 units. B: adjacent rooms.");
                DrawSymbolPad();
                if (GUILayout.Button(microphone == null ? "Enable microphone" : "Disable microphone"))
                { if (microphone == null) StartCapture(); else StopCapture(); }
                if (devices.Length > 0 && GUILayout.Button("Input: " + devices[deviceIndex] + " (click to change)"))
                { StopCapture(); deviceIndex = (deviceIndex + 1) % devices.Length; }
                GUILayout.Label(microphoneStatus);
                GUILayout.Label("Mic level (while talking): " + level.ToString("0.00") +
                    " | Sent " + SentPackets + " | Received " + ReceivedPackets);
                bool listeningMuted = GUILayout.Toggle(muteAll, AutomaticRooms ? "Mute received voice and symbols" : "Mute all received voice");
                if (listeningMuted != muteAll) SetListeningMuted(listeningMuted);
                bool assigned = RoomTestRun.Active != null && RoomTestRun.Active.PvpEnabled;
                GUILayout.Label(assigned ? "Roles come from the lobby. Life states are not gameplay yet." :
                    manager.IsServer ? "Host-only diagnostic profiles (not gameplay roles):" : "Host controls the diagnostic profiles below.");
                // Changing profiles sends a new authoritative revision and clears queued audio.
                foreach (var p in profiles.Values)
                {
                    GUILayout.Space(5);
                    GUILayout.Label("Player " + p.Id + (p.Id == manager.LocalClientId ? " (you)" : "") +
                        ": " + p.Role + " / " + p.Life + " / Room " + p.Room + " / Area " + p.Area);
                    if (manager.IsServer && !assigned)
                    {
                        GUILayout.BeginHorizontal();
                        if (GUILayout.Button("Profile"))
                        {
                            if (p.Role == VoiceRole.Monster) SetTestProfile(p.Id, VoiceRole.Survivor, VoiceLifeState.Free, p.Room, p.Area);
                            else if (p.Life == VoiceLifeState.Free) SetTestProfile(p.Id, p.Role, VoiceLifeState.Imprisoned, p.Room, p.Area);
                            else if (p.Life == VoiceLifeState.Imprisoned) SetTestProfile(p.Id, p.Role, VoiceLifeState.Eliminated, p.Room, p.Area);
                            else SetTestProfile(p.Id, VoiceRole.Monster, VoiceLifeState.Free, p.Room, p.Area);
                        }
                        if (!AutomaticRooms)
                        {
                            if (GUILayout.Button("Room " + p.Room)) SetTestProfile(p.Id, p.Role, p.Life, p.Room % 3 + 1, p.Area);
                            if (GUILayout.Button("Area " + p.Area)) SetTestProfile(p.Id, p.Role, p.Life, p.Room, 1 - p.Area);
                        }
                        GUILayout.EndHorizontal();
                    }
                    if (p.Id != manager.LocalClientId)
                    {
                        bool wasMuted = muted.Contains(p.Id);
                        bool nowMuted = GUILayout.Toggle(wasMuted, "Mute player " + p.Id);
                        if (nowMuted != wasMuted)
                        {
                            if (nowMuted) muted.Add(p.Id); else muted.Remove(p.Id);
                            ClearStreams();
                            ClearSymbolContent();
                        }
                    }
                }
                GUILayout.Space(5);
                GUILayout.Label("Use headphones. Microphone stops on disconnect or focus loss. Re-enable after returning.");
            }
            GUILayout.EndScrollView(); GUILayout.EndArea();
            DrawSymbolHistory();
        }
    }
}

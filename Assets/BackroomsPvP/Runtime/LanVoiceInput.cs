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
        private readonly LocalLookSettingsPanel lookSettingsPanel = new LocalLookSettingsPanel();
        private LanPlayer LocalVoicePlayer => manager.IsConnectedClient && manager.LocalClient.PlayerObject != null
            ? manager.LocalClient.PlayerObject.GetComponent<LanPlayer>() : null;
        public bool CctvUiRestricted => LocalVoicePlayer != null && (LocalVoicePlayer.CctvAllowed || LocalVoicePlayer.SpectatingAllowed);
        private const float SmallPanel = 100;
        // The survivor's bar stands at the bottom, and the thing in the hand shows to the right of the middle (decision 138). Where the
        // window is so small that the panel would cover them, it ends above the bar, and with a captured mouse it keeps a few lines only.
        public static Rect PanelFor(int width, int height, bool bar, bool captured, int loops = HandRules.Loops)
        {
            var panel = new Rect(Mathf.Max(365, width - 445), 10, 435, Mathf.Min(650, height - 20));
            if (!bar) return panel;
            if (captured && panel.Overlaps(ItemBar.HandArea(width, height))) panel.height = SmallPanel;
            var items = ItemBar.Lay(width, height, loops).All;
            if (panel.Overlaps(items)) panel.yMax = items.yMin - 6;
            return panel;
        }
        // A spectator has a free mouse all the time and needs only two lines.
        private Rect Panel => PanelFor(Screen.width, Screen.height, BarShown, Cursor.lockState == CursorLockMode.Locked || Spectates);
        private bool Spectates => LocalVoicePlayer != null && LocalVoicePlayer.SpectatingAllowed;
        private bool BarShown => LocalVoicePlayer != null && LocalVoicePlayer.HasBar;
        public bool IsOverPanel(Vector2 position)
        { return Panel.Contains(new Vector2(position.x, Screen.height - position.y)); }

        private bool CanSpeak()
        {
            if(!HasCurrentVoiceContext || !profiles.ContainsKey(manager.LocalClientId) || LocalVoicePlayer==null)return false;
            if(PartyVoice)return true;
            var run = RoomTestRun.Active;
            if (run != null && run.PvpEnabled && (!run.PvpRunning ||
                run.AssignedRole(manager.LocalClientId) != VoiceRole.Survivor)) return false;
            return manager.IsConnectedClient && profiles.TryGetValue(manager.LocalClientId, out var p) &&
                   p.Role == VoiceRole.Survivor &&
                   (p.Life == VoiceLifeState.Free || p.Life == VoiceLifeState.Imprisoned);
        }

        private bool CanCapture()
        {
            if (!manager.IsConnectedClient) return false;
            var run = RoomTestRun.Active;
            if (run == null || !run.PvpEnabled) return CanSpeak();
            if (!run.PvpRunning) return LiveVoiceContext.Scope==VoiceScope.Party && LocalVoicePlayer!=null;
            if (run.AssignedRole(manager.LocalClientId) != VoiceRole.Survivor) return false;
            var player = manager.LocalClient.PlayerObject != null ? manager.LocalClient.PlayerObject.GetComponent<LanPlayer>() : null;
            return player != null && player.Life.Condition != SurvivorCondition.Eliminated;
        }

        private void StartCapture()
        {
            StopCapture();
            if (!CanCapture()) { microphoneStatus = "Microphone unavailable for this role/life state."; return; }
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
                microphoneStatus = "Microphone enabled. Input level is local; only push-to-talk sends voice.";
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

        // Unity ends every recording when the computer gets another sound device, such as a headset, and says nothing.
        private void SoundDeviceChanged(bool device)
        {
            if (microphone == null) return;
            StopCapture(); microphoneStatus = "The sound device changed. Click Enable microphone again.";
        }

        private void DiscardCaptureBacklog()
        {
            if(microphone!=null)
            {
                int position=Microphone.GetPosition(device);
                if(position>=0)readPosition=position;
            }
            if(inputSamples!=null)Array.Clear(inputSamples,0,inputSamples.Length);
            Array.Clear(mono,0,mono.Length);Array.Clear(encoded,0,encoded.Length);
            previousChannel=VoiceChannel.Unknown;level=0;
        }

        private void UpdateCapture()
        {
            if (microphone == null) return;
            if (!CanCapture()) { StopCapture(); return; }
            int position = Microphone.GetPosition(device);
            if (position > 0) captureHasSamples = true;
            if (!captureHasSamples && Time.realtimeSinceStartupAsDouble - captureStarted > 10)
            { StopCapture(); microphoneStatus = "No capture samples. Check OS microphone permission, then enable again."; return; }
            var keyboard = Keyboard.current;
            var local = LocalVoicePlayer;
            bool canSpeak = CanSpeak();
            VoiceChannel channel = VoiceInputPolicy.Channel(communicationContext.Scope,microphone!=null,canSpeak,
                Application.isFocused && keyboard!=null,KeysTalk(local),
                keyboard!=null && keyboard.vKey.isPressed,keyboard!=null && keyboard.bKey.isPressed,HasRadio);
            var run = RoomTestRun.Active;
            if (communicationContext.Scope == VoiceScope.Round && canSpeak && Application.isFocused && keyboard != null &&
                keyboard.tKey.isPressed && local != null && local.CctvAllowed && run != null && run.HasSecurityCard(local.OwnerClientId))
                channel = VoiceChannel.Camera;
            if (position < 0) return;
            if (channel != previousChannel)
            { readPosition = position; previousChannel = channel; level = 0; return; }
            int available = (position - readPosition + microphone.samples) % microphone.samples;
            if (available > inputFrameSamples * 5)
            { readPosition = position; level = 0; return; } // Drop stale capture after a frame hitch.
            for (int frame = 0; available >= inputFrameSamples && frame < 5; frame++)
            {
                if (!microphone.GetData(inputSamples, readPosition)) return;
                ProcessCaptureFrame(inputSamples, microphone.channels, inputFrameSamples, channel);
                readPosition = (readPosition + inputFrameSamples) % microphone.samples;
                available -= inputFrameSamples;
            }
        }

        // In a round V and B are for the voice only while the mouse is the player's, or at a screen that takes no steps.
        private static bool KeysTalk(LanPlayer local) => Cursor.lockState==CursorLockMode.Locked || local!=null && (local.CctvAllowed || local.CodeWindowOpen);

        private void ProcessCaptureFrame(float[] samples, int channels, int frames, VoiceChannel channel)
        {
            level = 0;
            if (!CanCapture()) return;
            for (int i = 0; i < mono.Length; i++)
            {
                float source = i * (frames / (float)mono.Length);
                int a = Math.Min((int)source, frames - 1), b = Math.Min(a + 1, frames - 1);
                float value = 0;
                for (int c = 0; c < channels; c++)
                    value += Mathf.Lerp(samples[a * channels + c], samples[b * channels + c], source - a);
                mono[i] = value / channels;
                level = Mathf.Max(level, Mathf.Abs(mono[i]));
            }
            if (CanSpeak() && VoiceCommunicationPolicy.AllowsChannel(communicationContext,channel))
            {
                VoiceAudioBuffer.Encode(mono, encoded);
                SendFrame(channel, encoded);
            }
        }

        private void RefreshInputs()
        {
            string selected = devices.Length > 0 ? devices[Mathf.Clamp(deviceIndex, 0, devices.Length - 1)] : null;
            StopCapture();
            try
            {
                devices = Microphone.devices;
                deviceIndex = Math.Max(0, Array.IndexOf(devices, selected));
                microphoneStatus = devices.Length == 0 ? "No microphone found. Check OS access and reconnect your device." :
                    "Select an input, then enable the microphone.";
            }
            catch (Exception exception) { microphoneStatus = "Microphone error: " + exception.Message; }
        }

#if UNITY_EDITOR || DEBUG
        public bool TestCanSetupMicrophone() => Debug.isDebugBuild && CanCapture();
        public float TestMicrophoneLevel => level;
        public string TestMicrophoneStatus => microphoneStatus;
        // As if a microphone were on. The test windows never open a real one.
        public void OpenTestMicrophone()
        {
            if (!Debug.isDebugBuild || microphone != null) return;
            microphone = AudioClip.Create("Test microphone", VoiceAudioBuffer.SampleRate, 1, VoiceAudioBuffer.SampleRate, false);
            inputFrameSamples = VoiceAudioBuffer.SampleRate / 50; inputSamples = new float[inputFrameSamples];
            readPosition = 0; previousChannel = VoiceChannel.Unknown; captureStarted = Time.realtimeSinceStartupAsDouble; captureHasSamples = false;
        }
        public void ProcessTestMicrophoneFrame(float[] samples, VoiceChannel channel)
        { if (Debug.isDebugBuild) ProcessCaptureFrame(samples, 1, samples.Length, channel); }
#endif

        private string TalkStatus() => previousChannel == VoiceChannel.Unknown ? VoicePanelText.Idle(CctvUiRestricted,HasRadio) :
            "Push-to-talk: " + (previousChannel == VoiceChannel.Camera ? "Camera speaker" : previousChannel == VoiceChannel.Radio ? "Radio" :
                LocalVoicePlayer != null && TalksAt(LocalVoicePlayer, out bool open) != PipeMouth.None && open ? "Nearby and into the pipe" : "Nearby");

        private static void SpectatorLines()
        {
            GUILayout.Label("Spectating: normal microphone, radio and game audio are unavailable.");
            GUILayout.Label("Left/right: switch players. Puzzle displays and location diagnostics stay hidden.");
        }

        private void OnGUI()
        {
            if (LocalVoicePlayer != null && LocalVoicePlayer.CodeWindowOpen) return;
            var panel = Panel;
            GUILayout.BeginArea(panel, GUI.skin.box);
            if (panel.height == SmallPanel && Spectates)
            {
                SpectatorLines(); GUILayout.EndArea();
                return;
            }
            if (panel.height == SmallPanel)
            {
                GUILayout.Label(VoicePanelText.Title(PartyVoice,HasRadio));
                GUILayout.Label(microphone == null ? "Microphone off. Press Esc and click Enable microphone." : TalkStatus());
                if (microphone != null) GUILayout.Label("Local input level: " + level.ToString("0.00"));
                GUILayout.EndArea(); DrawSymbolHistory(); DrawTalkLine();
                return;
            }
            scroll = GUILayout.BeginScrollView(scroll);
            lookSettingsPanel.Draw();
            GUILayout.Label(VoicePanelText.Title(PartyVoice,HasRadio));
            if (!manager.IsConnectedClient)
                GUILayout.Label(AutomaticRooms ? "Host or join first. Use matching current room builds." :
                    "Host or join first. Use matching current arena builds for this test.");
            else
            {
                bool assigned=RoomTestRun.Active!=null && RoomTestRun.Active.PvpEnabled;
                if (LocalVoicePlayer != null && LocalVoicePlayer.SpectatingAllowed)
                {
                    SpectatorLines();
                    GUILayout.EndScrollView(); GUILayout.EndArea(); return;
                }
                GUILayout.Label("Local player " + manager.LocalClientId + (PartyVoice?" | group voice":" | default range 8 units"));
                if (!CctvUiRestricted && profiles.TryGetValue(manager.LocalClientId, out var local))
                    GUILayout.Label(VoicePanelText.LocalStatus(local.Role,local.Life,local.Room,local.Area,assigned));
                if (PartyVoice) GUILayout.Label("Group voice: V talks to everyone. B radio is available during play, but not on the new Floor 1.");
                else if (CctvUiRestricted)
                {
                    GUILayout.Label(VoicePanelText.Keys(true,HasRadio));
                    if (RoomTestRun.Active != null && RoomTestRun.Active.HasSecurityCard(manager.LocalClientId))
                        GUILayout.Label("Hold T to broadcast from the selected camera.");
                }
                else if (AutomaticRooms) GUILayout.Label(VoicePanelText.Keys(false,HasRadio));
                DrawSymbolPad();
                if (GUILayout.Button(microphone == null ? "Enable microphone" : "Disable microphone"))
                { if (microphone == null) StartCapture(); else StopCapture(); }
                if (GUILayout.Button("Refresh microphone inputs")) RefreshInputs();
                if (devices.Length > 0 && GUILayout.Button("Input: " + devices[deviceIndex] + " (click to change)"))
                { StopCapture(); deviceIndex = (deviceIndex + 1) % devices.Length; }
                GUILayout.Label(microphoneStatus);
                var run = RoomTestRun.Active;
                if (PartyVoice)
                    GUILayout.Label(previousChannel==VoiceChannel.Party?"Push-to-talk: everyone":"Hold V to talk, including while this menu is open.");
                else if (run != null && run.PvpEnabled && !run.PvpRunning)
                    GUILayout.Label("Lobby voice connecting...");
                else if (!CanCapture()) GUILayout.Label("Listening only: this role/life state cannot use the microphone.");
                else GUILayout.Label(TalkStatus());
                GUILayout.Label("Local input level: " + level.ToString("0.00") +
                    " | Sent " + SentPackets + " | Received " + ReceivedPackets);
                bool listeningMuted = GUILayout.Toggle(muteAll, AutomaticRooms ? "Mute received voice and symbols" : "Mute all received voice");
                if (listeningMuted != muteAll) SetListeningMuted(listeningMuted);
                GUILayout.Label(assigned ? "Players | local mute controls" :
                    manager.IsServer ? "Host-only diagnostic profiles (not gameplay roles):" : "Host controls the diagnostic profiles below.");
                // Changing profiles invalidates queued audio only for affected permission contexts.
                foreach (var p in profiles.Values)
                {
                    GUILayout.Space(5);
                    GUILayout.Label(VoicePanelText.Participant(p.Id,manager.LocalClientId,p.Role,p.Life,p.Room,p.Area,assigned,CctvUiRestricted));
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
                            SetSpeakerMuted(p.Id,nowMuted);
                        }
                    }
                }
                GUILayout.Space(5);
                GUILayout.Label("Use headphones. Microphone stops on disconnect or focus loss. Re-enable after returning.");
            }
            GUILayout.EndScrollView(); GUILayout.EndArea();
            DrawSymbolHistory();
            DrawTalkLine();
        }
    }
}

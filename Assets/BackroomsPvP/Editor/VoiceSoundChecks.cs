using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // How loud a voice is in each ear, measured on the game's own sound source (VoicePlayback.Create). Play mode in an empty
    // scene; Unity renders the sound into memory, so nothing can be heard. Batch: -executeMethod ...VoiceSoundChecks.Run,
    // with graphics and without -quit.
    public static class VoiceSoundChecks
    {
        private enum Feed { Voice, NothingQueued, NoBuffer, Knock, Footstep, Gate, Find }

        // A sine this high has this loudness (root mean square) in an ear when nothing is taken away from it.
        private const float Height = 0.5f, Full = 0.3535f;
        private const int Changes = 4;       // the frame in which a source comes nearer, or the sound device changes
        private const int Strikes = 12;      // the frame in which a knock or a footstep sounds: all of it is measured
        private const int WarmFrames = 10, Frames = 24, QueuedFirst = 5;     // of 20 ms, one voice frame each
        private const double RealLimit = 120;

        private sealed class Case
        {
            public string Name; public VoiceChannel Channel; public Vector3 At; public float Hertz = 440; public Feed Feed;
            public GateSound Gate; public FindSound Find;
            public Vector3? From;            // where the voice begins
            public bool NewDevice;           // the computer gets another sound device while it plays
            public Vector2 Left, Right;      // the least and the most
        }

        private static readonly Vector2 Whole = new Vector2(0.34f, 0.37f), Half = new Vector2(0.158f, 0.195f), Gone = new Vector2(0, 0.0001f);
        private static List<Case> cases;
        private static int index, frame, lastFrame, passed, code;
        private static double began, squaresLeft, squaresRight, phase;
        private static long samples;
        private static bool leaving;
        private static VoicePlayback playback;
        private static AudioSource strike;
        private static VoiceAudioBuffer buffer;
        private static readonly float[] mono = new float[VoiceAudioBuffer.FrameSamples];
        private static readonly byte[] pcm = new byte[VoiceAudioBuffer.FrameBytes];

        private static List<Case> AllCases()
        {
            var all = new List<Case>();
            void Add(string name, VoiceChannel channel, Vector3 at, Vector2 left, Vector2 right, float hertz = 440, Feed feed = Feed.Voice) =>
                all.Add(new Case { Name = name, Channel = channel, At = at, Left = left, Right = right, Hertz = hertz, Feed = feed });
            Vector3 Ahead(float metres) => new Vector3(0, 0, metres);
            // These two are the same everywhere.
            Add("group voice, 40 m away", VoiceChannel.Party, Ahead(40), Whole, Whole);
            Add("radio, 40 m away", VoiceChannel.Radio, Ahead(40), Whole, Whole);
            foreach (var channel in new[] { VoiceChannel.Proximity, VoiceChannel.Camera })
            {
                string who = channel == VoiceChannel.Proximity ? "nearby voice" : "camera voice";
                Add(who + ", 1 m ahead", channel, Ahead(1), Whole, Whole);
                Add(who + ", 2 m ahead", channel, Ahead(2), Whole, Whole);
                Add(who + ", 5 m ahead", channel, Ahead(5), Half, Half);
                Add(who + ", 7.9 m ahead", channel, Ahead(7.9f), new Vector2(0, 0.01f), new Vector2(0, 0.01f));
                Add(who + ", 9 m ahead", channel, Ahead(9), Gone, Gone);
                Add(who + ", 4 m to the right", channel, new Vector3(4, 0, 0), new Vector2(0, 0.02f), new Vector2(0.3f, 0.4f));
                Add(who + ", 4 m to the left", channel, new Vector3(-4, 0, 0), new Vector2(0.3f, 0.4f), new Vector2(0, 0.02f));
            }
            // Out of a pipe: full to 4 m, silent at 8 m, and only the middle of the voice.
            var pipe = new Vector2(Full, 0.42f); var pipeHalf = new Vector2(0.17f, 0.215f); var pipeSide = new Vector2(0.5f, 0.6f);     // all of it in one ear
            var thin = new Vector2(0, Full / 6); var none = new Vector2(0, 0.02f);
            Add("voice out of a pipe, 1 m ahead", VoiceChannel.Pipe, Ahead(1), pipe, pipe, 1000);
            Add("voice out of a pipe, 4 m ahead", VoiceChannel.Pipe, Ahead(4), pipe, pipe, 1000);
            Add("voice out of a pipe, 6 m ahead", VoiceChannel.Pipe, Ahead(6), pipeHalf, pipeHalf, 1000);
            Add("voice out of a pipe, 7.9 m ahead", VoiceChannel.Pipe, Ahead(7.9f), none, none, 1000);
            Add("voice out of a pipe, 9 m ahead", VoiceChannel.Pipe, Ahead(9), Gone, Gone, 1000);
            Add("voice out of a pipe, 3 m to the right", VoiceChannel.Pipe, new Vector3(3, 0, 0), none, pipeSide, 1000);
            Add("voice out of a pipe, 3 m to the left", VoiceChannel.Pipe, new Vector3(-3, 0, 0), pipeSide, none, 1000);
            Add("a hum out of a pipe", VoiceChannel.Pipe, Ahead(4), thin, thin, 100);
            Add("a hiss out of a pipe", VoiceChannel.Pipe, Ahead(4), thin, thin, 6000);
            Add("nobody speaks into a pipe", VoiceChannel.Pipe, Ahead(1), Gone, Gone, 1000, Feed.NothingQueued);
            Add("nobody speaks", VoiceChannel.Proximity, Ahead(1), Gone, Gone, 440, Feed.NothingQueued);
            Add("a source without a buffer", VoiceChannel.Proximity, Ahead(1), Gone, Gone, 440, Feed.NoBuffer);
            // Unity stops nothing that is too far away to be heard: a voice that comes nearer is there again.
            Add("nearby voice that comes from 9 m to 2 m", VoiceChannel.Proximity, Ahead(2), Whole, Whole); all[all.Count - 1].From = Ahead(9);
            // Somebody puts a headset in: Unity starts its sound again and forgets every clip that was made in code.
            Add("nearby voice while the sound device changes", VoiceChannel.Proximity, Ahead(1), Whole, Whole); all[all.Count - 1].NewDevice = true;
            Add("nearby voice after the sound device has changed", VoiceChannel.Proximity, Ahead(1), Whole, Whole);
            Add("voice out of a pipe while the sound device changes", VoiceChannel.Pipe, Ahead(4), pipe, pipe, 1000); all[all.Count - 1].NewDevice = true;
            // A knock on a pipe, as a part of the loudness of its clip: full to 3 m, silent at 8 m, and from its side.
            Vector2 all_ = new Vector2(0.62f, 0.8f), part = new Vector2(0.31f, 0.4f), little = new Vector2(0, 0.03f);
            Add("a knock, 1 m ahead", VoiceChannel.Unknown, Ahead(1), all_, all_, 0, Feed.Knock);
            Add("a knock, 3 m ahead", VoiceChannel.Unknown, Ahead(3), all_, all_, 0, Feed.Knock);
            Add("a knock, 5.5 m ahead", VoiceChannel.Unknown, Ahead(5.5f), part, part, 0, Feed.Knock);
            Add("a knock, 7.9 m ahead", VoiceChannel.Unknown, Ahead(7.9f), little, little, 0, Feed.Knock);
            Add("a knock, 9 m ahead", VoiceChannel.Unknown, Ahead(9), Gone, Gone, 0, Feed.Knock);
            Add("a knock, 2 m to the right", VoiceChannel.Unknown, new Vector3(2, 0, 0), little, new Vector2(0.88f, 1.12f), 0, Feed.Knock);
            // The sounds that the game makes in code must come back after a headset was put in.
            Add("a knock after the sound device has changed", VoiceChannel.Unknown, Ahead(1), all_, all_, 0, Feed.Knock); all[all.Count - 1].NewDevice = true;
            Add("a footstep after the sound device has changed", VoiceChannel.Unknown, Ahead(1), all_, all_, 0, Feed.Footstep); all[all.Count - 1].NewDevice = true;
            // A gate (decision 136): full to 3 m, silent where nobody hears it any more, and from its side.
            void Gate(string name, GateSound sound, Vector3 at, Vector2 left, Vector2 right)
            { Add("a gate's " + sound + ", " + name, VoiceChannel.Unknown, at, left, right, 0, Feed.Gate); all[all.Count - 1].Gate = sound; }
            foreach (GateSound sound in Enum.GetValues(typeof(GateSound)))
            {
                if (sound == GateSound.None) continue;
                float range = sound == GateSound.Punch || sound == GateSound.Break || sound == GateSound.Splinter ? GateRules.BreakHeardMetres : GateRules.HeardMetres;
                Gate("1 m ahead", sound, Ahead(1), all_, all_);
                Gate("half way", sound, Ahead((3 + range) / 2), part, part);
                Gate("almost out of range", sound, Ahead(range - 0.1f), little, little);
                Gate("out of range", sound, Ahead(range + 0.5f), Gone, Gone);
                Gate("2 m to the right", sound, new Vector3(2, 0, 0), little, new Vector2(0.88f, 1.12f));
            }
            Gate("after the sound device has changed", GateSound.Punch, Ahead(1), all_, all_); all[all.Count - 1].NewDevice = true;
            void Find(string name, FindSound sound, Vector3 at, Vector2 left, Vector2 right)
            { Add("a find's " + sound + ", " + name, VoiceChannel.Unknown, at, left, right, 0, Feed.Find); all[all.Count - 1].Find = sound; }
            foreach (FindSound sound in Enum.GetValues(typeof(FindSound)))
            {
                if (sound == FindSound.None) continue;
                float range = sound == FindSound.Shot ? FindRules.ShotHeardMetres : FindRules.QuietMetres;
                Find("1 m ahead", sound, Ahead(1), all_, all_);
                Find("half way", sound, Ahead((3 + range) / 2), part, part);
                Find("almost out of range", sound, Ahead(range - 0.1f), little, little);
                Find("out of range", sound, Ahead(range + 0.5f), Gone, Gone);
                Find("2 m to the right", sound, new Vector3(2, 0, 0), little, new Vector2(0.88f, 1.12f));
            }
            return all;
        }

        public static void Run()
        {
            cases = AllCases(); index = -1; passed = 0; code = 2; leaving = false; lastFrame = -1; playback = null;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Ears").AddComponent<AudioListener>();
            began = EditorApplication.timeSinceStartup;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        private static void Tick()
        {
            try
            {
                if (leaving)
                {
                    if (EditorApplication.isPlaying) return;
                    EditorApplication.update -= Tick;
                    EditorApplication.Exit(code);
                    return;
                }
                if (EditorApplication.timeSinceStartup - began > RealLimit) throw new InvalidOperationException("the measurement took more than " + RealLimit + " s");
                if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;
                lastFrame = Time.frameCount;
                if (index < 0)
                {
                    Time.captureFramerate = 50;
                    if (!AudioRenderer.Start()) throw new InvalidOperationException("Unity renders no sound into memory here");
                    Next();
                    return;
                }
                Measure();
            }
            catch (Exception exception)
            {
                Debug.LogError("[BPVP-VOICE-SOUND] FAIL " + exception.Message);
                End(3);
            }
        }

        private static void Next()
        {
            if (playback != null) Object.Destroy(playback.gameObject);
            if (strike != null) Object.Destroy(strike.gameObject);
            playback = null; strike = null;
            if (++index >= cases.Count)
            {
                bool all = passed == cases.Count;
                Debug.Log("[BPVP-VOICE-SOUND] " + (all ? "PASS checks=" + passed : "FAIL " + (cases.Count - passed) + " of " + cases.Count + " voices sound wrong"));
                End(all ? 0 : 1);
                return;
            }
            var now = cases[index];
            frame = 0; samples = 0; squaresLeft = squaresRight = phase = 0;
            if (now.Feed == Feed.Knock || now.Feed == Feed.Footstep || now.Feed == Feed.Gate || now.Feed == Feed.Find)
            {
                strike = now.Feed == Feed.Gate ? GateView.Source(null, now.At, now.Gate) : now.Feed == Feed.Find ? GateView.Source(null, now.At, FindView.Heard(now.Find)) : StonePipesView.RingSource(null, now.At);
                if (Clip(now) == null) throw new InvalidOperationException("no clip for " + now.Name);     // made before the device changes
                return;
            }
            buffer = now.Feed == Feed.NoBuffer ? null : new VoiceAudioBuffer();
            playback = VoicePlayback.Create("Voice " + now.Name, null, now.Channel, buffer);
            playback.transform.position = now.From ?? now.At;
            for (int i = 0; i < QueuedFirst; i++) Speak(now);
        }

        private static AudioClip Clip(Case now) => now.Feed == Feed.Gate ? ChaseSounds.OfGate(now.Gate) : now.Feed == Feed.Find ? ChaseSounds.OfFind(now.Find) : now.Feed == Feed.Knock ? ChaseSounds.Knock : ChaseSounds.Footstep;

        // How loud a struck clip is over the measured time, when nothing is taken away from it. The sound device plays more samples
        // in a second than the clip has and draws straight lines between them, which makes sharp noise up to a fifth quieter.
        private static double Loudness(Case now)
        {
            var clip = Clip(now); var all = new float[clip.samples]; clip.GetData(all, 0);
            double squares = 0, seconds = (Frames - Strikes) * 0.02;
            for (int i = 0; i + 1 < all.Length && i < seconds * clip.frequency; i++) squares += (all[i] * all[i] + all[i] * all[i + 1] + all[i + 1] * all[i + 1]) / 3;
            return Math.Sqrt(squares / clip.frequency / ((Frames - WarmFrames) * 0.02));
        }

        private static void Speak(Case now)
        {
            if (now.Feed != Feed.Voice) return;
            for (int i = 0; i < mono.Length; i++)
            {
                phase += 2 * Math.PI * now.Hertz / VoiceAudioBuffer.SampleRate;
                mono[i] = Height * (float)Math.Sin(phase);
            }
            VoiceAudioBuffer.Encode(mono, pcm);
            buffer.Push(pcm);
        }

        private static void Measure()
        {
            var now = cases[index];
            Speak(now);
            using (var ears = new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * 2, Allocator.Temp))
            {
                if (!AudioRenderer.Render(ears)) throw new InvalidOperationException("Unity rendered no sound");
                if (++frame > WarmFrames)
                    for (int i = 0; i + 1 < ears.Length; i += 2) { squaresLeft += ears[i] * ears[i]; squaresRight += ears[i + 1] * ears[i + 1]; samples++; }
            }
            if (frame == Changes)
            {
                if (playback != null) playback.transform.position = now.At;
                if (now.NewDevice)
                {
                    AudioRenderer.Stop();
                    var device = AudioSettings.GetConfiguration();
                    device.dspBufferSize = device.dspBufferSize == 512 ? 1024 : 512;
                    if (!AudioSettings.Reset(device) || !AudioRenderer.Start()) throw new InvalidOperationException("Unity did not start its sound again");
                }
            }
            if (frame == Strikes && strike != null) strike.PlayOneShot(Clip(now));
            if (frame < Frames) return;
            if (samples == 0) throw new InvalidOperationException("no samples for " + now.Name);
            double whole = strike != null ? Loudness(now) : 1;
            if (strike != null && !(whole > 0.02)) throw new InvalidOperationException("the clip for " + now.Name + " is empty: " + whole);
            float left = (float)(Math.Sqrt(squaresLeft / samples) / whole), right = (float)(Math.Sqrt(squaresRight / samples) / whole);
            bool right_ = right >= now.Right.x && right <= now.Right.y, left_ = left >= now.Left.x && left <= now.Left.y;
            if (left_ && right_) passed++;
            Debug.Log("[BPVP-VOICE-SOUND] " + (left_ && right_ ? "ok " : "WRONG ") + now.Name + ": left " + left.ToString("F4") + ", right " + right.ToString("F4") +
                " (full is " + Full + "; wanted left " + now.Left.x + " to " + now.Left.y + ", right " + now.Right.x + " to " + now.Right.y + ")");
            Next();
        }

        private static void End(int exitCode)
        {
            code = exitCode; leaving = true;
            AudioRenderer.Stop(); Time.captureFramerate = 0;
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
        }
    }
}

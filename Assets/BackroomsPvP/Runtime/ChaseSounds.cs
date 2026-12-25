using UnityEngine;

namespace BackroomsPvP
{
    // Chase sounds made in code (decision 097), so no sound files change the build receipt. Each clip is made once
    // from a fixed seed, so every player hears the same sound.
    public static class ChaseSounds
    {
        // Set by the four-player test windows. Growls and steps are still counted, but nothing plays.
        public static bool Silent { get; set; }

        private const int Rate = 22050;
        private static AudioClip growl, footstep, alarm, knock;
        private static readonly AudioClip[] ofGates = new AudioClip[System.Enum.GetValues(typeof(GateSound)).Length];
        private static readonly AudioClip[] ofFinds = new AudioClip[System.Enum.GetValues(typeof(FindSound)).Length];

        // With another sound device, such as a headset that is put in, Unity forgets every clip that was made in code: the next
        // growl, step, alarm, knock or gate needs a new one.
        static ChaseSounds() => AudioSettings.OnAudioConfigurationChanged += _ =>
        {
            foreach (var clip in new[] { growl, footstep, alarm, knock }) Forget(clip);
            foreach (var clip in ofGates) Forget(clip);
            foreach (var clip in ofFinds) Forget(clip);
            growl = footstep = alarm = knock = null; System.Array.Clear(ofGates, 0, ofGates.Length); System.Array.Clear(ofFinds, 0, ofFinds.Length);
        };
        private static void Forget(AudioClip clip) { if (clip == null) return; if (Application.isPlaying) Object.Destroy(clip); else Object.DestroyImmediate(clip); }

        // 0.35 s of low, rough noise that swells and fades.
        public static AudioClip Growl => growl != null ? growl : growl = Make("Chase growl", 0.35f, 9701, 0.04f, 0.9f, t => Mathf.Sin(Mathf.PI * t));

        // 60 ms of short, dull noise with a quick decay.
        public static AudioClip Footstep => footstep != null ? footstep : footstep = Make("Chase footstep", 0.06f, 4413, 0.25f, 0.7f, t => Mathf.Exp(-6 * t));

        // Four seconds of a soft two-tone horn, for the stone that came out of its wall (decision 133).
        public static AudioClip Alarm
        {
            get
            {
                if (alarm != null) return alarm;
                const float seconds = 4;
                int count = Mathf.RoundToInt(seconds * Rate);
                var samples = new float[count];
                double phase = 0;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)Rate;
                    // Half a second high, half a second low, each with a soft start and end.
                    float part = t % 0.5f / 0.5f, tone = (int)(t / 0.5f) % 2 == 0 ? 370 : 277;
                    phase += 2 * Mathf.PI * tone / Rate;
                    float wave = (float)(System.Math.Sin(phase) + 0.3 * System.Math.Sin(2 * phase));
                    samples[i] = wave * Mathf.Sin(Mathf.PI * part) * Mathf.Clamp01((seconds - t) * 2) * 0.5f;
                }
                alarm = AudioClip.Create("Stone alarm", count, 1, Rate, false);
                alarm.SetData(samples, 0);
                return alarm;
            }
        }

        // 0.7 s of struck metal, for a fist on a pipe (decision 135): five tones, the high ones fade first, after the short click of
        // the knuckles.
        public static AudioClip Knock => knock != null ? knock : knock = Struck("Pipe knock", 0.7f, 2718,
            new[] { 310, 742, 1190, 1870, 2560f }, new[] { 1, 0.75f, 0.55f, 0.35f, 0.25f }, new[] { 6, 8, 11, 15, 20f }, 900, (0, 1));

        // The heavy iron gates (decision 136); first sounds. A latch that clunks, a gate that bangs shut and settles, a lock that clicks
        // open and whose box is on the floor half a second later, a fist on the bars, and the bars that give.
        public static AudioClip OfGate(GateSound sound)
        {
            ref var clip = ref ofGates[(int)sound];
            if (clip == null) clip = sound switch
            {
                GateSound.Latch => Struck("Gate latch", 0.45f, 3141, new[] { 95, 240, 560, 1130f }, new[] { 1, 0.8f, 0.5f, 0.3f }, new[] { 14, 18, 26, 38f }, 120, (0, 1), (0.07f, 0.6f)),
                GateSound.Shut => Struck("Gate bang", 1, 1618, new[] { 62, 148, 331, 705, 1420f }, new[] { 1, 0.9f, 0.7f, 0.5f, 0.3f }, new[] { 5, 7, 9, 13, 20f }, 40, (0, 1), (0.09f, 0.35f), (0.17f, 0.2f)),
                GateSound.Lock => Struck("Gate lock", 0.8f, 5772, new[] { 420, 980, 1740, 2900f }, new[] { 0.8f, 1, 0.6f, 0.4f }, new[] { 22, 28, 36, 48f }, 200, (0, 0.6f), (0.47f, 1), (0.58f, 0.4f)),
                GateSound.Punch => Struck("Gate punch", 0.6f, 1414, new[] { 70, 175, 390, 860f }, new[] { 1, 0.9f, 0.6f, 0.35f }, new[] { 9, 11, 15, 22f }, 60, (0, 1)),
                GateSound.Break => Struck("Gate break", 1.4f, 1732, new[] { 55, 130, 290, 640, 1210, 2100f }, new[] { 1, 0.9f, 0.8f, 0.6f, 0.4f, 0.25f }, new[] { 4, 5, 7, 9, 13, 18f }, 50,
                    (0, 1), (0.12f, 0.7f), (0.27f, 0.8f), (0.45f, 0.4f)),
                GateSound.Blow => Struck("Wedge blow", 0.3f, 2236, new[] { 180, 410, 760f }, new[] { 1, 0.6f, 0.3f }, new[] { 24, 34, 48f }, 150, (0, 1)),       // wood in iron
                GateSound.Splinter => Struck("Wedge splinters", 0.7f, 2645, new[] { 140, 520, 1310, 2700f }, new[] { 0.7f, 0.8f, 0.7f, 0.5f }, new[] { 18, 30, 40, 55f }, 25,
                    (0, 1), (0.06f, 0.8f), (0.15f, 0.6f), (0.31f, 0.4f)),
                _ => throw new System.ArgumentOutOfRangeException(nameof(sound)),
            };
            return clip;
        }

        // A find in somebody's hands (decision 137); first sounds. A can that cracks open and hisses, and a gulp.
        public static AudioClip OfFind(FindSound sound)
        {
            ref var clip = ref ofFinds[(int)sound];
            if (clip == null) clip = sound switch
            {
                FindSound.Open => Make("Can opens", 0.45f, 3301, 0.85f, 0.6f, t => t < 0.06f ? 1 : 0.35f * Mathf.Exp(-5 * t)),
                FindSound.Gulp => Make("Gulp", 0.16f, 5081, 0.05f, 0.7f, t => Mathf.Sin(Mathf.PI * t) * Mathf.Sin(Mathf.PI * t)),
                FindSound.Wind => Make("Bandage", 0.4f, 6607, 0.35f, 0.45f, t => Mathf.Sin(Mathf.PI * t) * (0.6f + 0.4f * Mathf.Sin(t * 40))),     // cloth that is pulled
                FindSound.Shot => Make("Stun gun", 0.7f, 8513, 0.95f, 0.9f, t => (t < 0.05f ? 1 : 0.7f * Mathf.Exp(-3 * t)) * (Mathf.Repeat(t * 26, 1) < 0.45f ? 1 : 0.2f)),     // a crack, and a crackle
                _ => throw new System.ArgumentOutOfRangeException(nameof(sound)),
            };
            return clip;
        }

        // Struck metal: tones that each fade at their own rate, after a burst of noise that fades at `click`. hits: when it is struck,
        // and how hard.
        private static AudioClip Struck(string name, float seconds, int seed, float[] tones, float[] loud, float[] fade, float click, params (float At, float Hard)[] hits)
        {
            int count = Mathf.RoundToInt(seconds * Rate);
            var samples = new float[count];
            var random = new System.Random(seed);
            float peak = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate, noise = (float)random.NextDouble() * 2 - 1, all = 0;
                foreach (var hit in hits)
                {
                    float since = t - hit.At;
                    if (since < 0) continue;
                    float sum = noise * Mathf.Exp(-click * since);
                    for (int tone = 0; tone < tones.Length; tone++) sum += loud[tone] * Mathf.Exp(-fade[tone] * since) * Mathf.Sin(2 * Mathf.PI * tones[tone] * since);
                    all += hit.Hard * sum;
                }
                samples[i] = all * Mathf.Clamp01((seconds - t) * 20);
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }
            for (int i = 0; i < count; i++) samples[i] *= 0.9f / peak;
            var clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // Noise through a one-pole low-pass filter. A smaller smoothing value gives a lower sound.
        private static AudioClip Make(string name, float seconds, int seed, float smoothing, float gain, System.Func<float, float> envelope)
        {
            int count = Mathf.RoundToInt(seconds * Rate);
            var samples = new float[count];
            var random = new System.Random(seed);
            float filtered = 0, peak = 0;
            for (int i = 0; i < count; i++)
            {
                filtered += smoothing * ((float)(random.NextDouble() * 2 - 1) - filtered);
                samples[i] = filtered * envelope(i / (float)count);
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }
            if (peak > 0) for (int i = 0; i < count; i++) samples[i] *= gain / peak;
            var clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}

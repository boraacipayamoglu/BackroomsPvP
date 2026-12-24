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

        // With another sound device, such as a headset that is put in, Unity forgets every clip that was made in code: the next
        // growl, step, alarm or knock needs a new one.
        static ChaseSounds() => AudioSettings.OnAudioConfigurationChanged += _ =>
        {
            foreach (var clip in new[] { growl, footstep, alarm, knock })
                if (clip == null) continue; else if (Application.isPlaying) Object.Destroy(clip); else Object.DestroyImmediate(clip);
            growl = footstep = alarm = knock = null;
        };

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
        public static AudioClip Knock
        {
            get
            {
                if (knock != null) return knock;
                const float seconds = 0.7f;
                float[] tones = { 310, 742, 1190, 1870, 2560 }, loud = { 1, 0.75f, 0.55f, 0.35f, 0.25f }, fade = { 6, 8, 11, 15, 20 };
                int count = Mathf.RoundToInt(seconds * Rate);
                var samples = new float[count];
                var random = new System.Random(2718);
                float peak = 0;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)Rate, sum = ((float)random.NextDouble() * 2 - 1) * Mathf.Exp(-900 * t);
                    for (int tone = 0; tone < tones.Length; tone++) sum += loud[tone] * Mathf.Exp(-fade[tone] * t) * Mathf.Sin(2 * Mathf.PI * tones[tone] * t);
                    samples[i] = sum * Mathf.Clamp01((seconds - t) * 20);
                    peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
                }
                for (int i = 0; i < count; i++) samples[i] *= 0.9f / peak;
                knock = AudioClip.Create("Pipe knock", count, 1, Rate, false);
                knock.SetData(samples, 0);
                return knock;
            }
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

using System;

namespace BackroomsPvP
{
    // Bounded volatile playback buffer. Unity calls Read on its audio thread.
    public sealed class VoiceAudioBuffer
    {
        public const int SampleRate = 16000;
        public const int FrameSamples = 320;
        public const int FrameBytes = FrameSamples * 2;
        private readonly object gate = new object();
        private readonly float[] samples = new float[SampleRate / 4];
        private int read, count;
        private bool primed;
        private bool outputPrimed;
        private float left, right;
        private double fraction;
        private long consumed;
        public long ConsumedSamples { get { lock (gate) return consumed; } }

        public void Push(byte[] pcm)
        {
            if (pcm == null || pcm.Length != FrameBytes) return;
            lock (gate)
            {
                if (count + FrameSamples > samples.Length) { read = count = 0; primed = outputPrimed = false; }
                for (int i = 0; i < FrameSamples; i++)
                    samples[(read + count + i) % samples.Length] =
                        (short)(pcm[2 * i] | pcm[2 * i + 1] << 8) / 32768f;
                count += FrameSamples;
            }
        }

        public void Read(float[] output)
        {
            Array.Clear(output, 0, output.Length);
            lock (gate)
            {
                if (!primed && count < Math.Min(samples.Length, Math.Max(FrameSamples * 3, output.Length))) return;
                primed = true;
                int take = Math.Min(count, output.Length);
                for (int i = 0; i < take; i++) output[i] = samples[(read + i) % samples.Length];
                read = (read + take) % samples.Length;
                count -= take;
                consumed += take;
                if (take < output.Length) primed = false;
            }
        }

        public void Clear()
        {
            lock (gate) { Array.Clear(samples, 0, samples.Length); read = count = 0; primed = outputPrimed = false; fraction = 0; left = right = 0; }
        }

        // AudioSource's DSP callback runs at the device output rate. Resample here so
        // Unity never prefetches a long streaming AudioClip and adds a second queue.
        public void ReadOutput(float[] output, int channels, int outputRate)
        {
            Array.Clear(output, 0, output.Length);
            if (channels <= 0 || outputRate <= 0) return;
            lock (gate)
            {
                if (!outputPrimed)
                {
                    if (count < FrameSamples * 3) return;
                    left = Take(); right = Take(); fraction = 0; outputPrimed = true;
                }
                double step = SampleRate / (double)outputRate;
                for (int offset = 0; offset + channels <= output.Length; offset += channels)
                {
                    float value = left + (right - left) * (float)fraction;
                    for (int c = 0; c < channels; c++) output[offset + c] = value;
                    fraction += step;
                    while (fraction >= 1)
                    {
                        if (count == 0) { outputPrimed = false; return; }
                        left = right; right = Take(); fraction--;
                    }
                }
            }
        }

        private float Take()
        {
            float value = samples[read]; read = (read + 1) % samples.Length; count--; consumed++; return value;
        }

        public static void Encode(float[] mono, byte[] pcm)
        {
            for (int i = 0; i < FrameSamples; i++)
            {
                float value = float.IsNaN(mono[i]) || float.IsInfinity(mono[i]) ? 0 : mono[i];
                short sample = (short)(Math.Max(-1f, Math.Min(1f, value)) * 32767);
                pcm[2 * i] = (byte)sample;
                pcm[2 * i + 1] = (byte)(sample >> 8);
            }
        }
    }
}

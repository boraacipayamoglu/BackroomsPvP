using UnityEngine;

namespace BackroomsPvP
{
    // One voice as a sound source. The source plays a constant. Unity makes the constant quieter with the distance and turns it
    // to the left or the right, and only then asks for the sound: the voice is multiplied into what Unity made of it. A voice
    // that is written over it is equally loud everywhere and comes from no direction (decision 135; Editor/VoiceSoundChecks.cs).
    [RequireComponent(typeof(AudioSource))]
    public sealed class VoicePlayback : MonoBehaviour
    {
        // Full loudness up to here, then less, and nothing at VoiceRoutingPolicy.DefaultProximityRange.
        public const float NearFull = 2;
        // A voice out of a pipe carries further, from an opening that the listener has to find. Speech is as loud through this band
        // as beside its speaker.
        private const float PipeFull = 4, PipeLow = 450, PipeHigh = 2600;
        // Unity gives each ear 0.707 of a sound from the front. With this a voice from there is as loud as it was sent.
        private const float FrontGain = 1.4142f;

        [System.NonSerialized] public VoiceAudioBuffer Buffer;
        private volatile int outputRate;
        private float[] voice = System.Array.Empty<float>();     // the audio thread's
        private AudioClip carrier;

        // The one way in which a voice becomes a sound source. Group voice and radio are the same everywhere.
        public static VoicePlayback Create(string name, Transform parent, VoiceChannel channel, VoiceAudioBuffer buffer)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            var source = holder.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = true;
            bool pipe = channel == VoiceChannel.Pipe;
            source.spatialBlend = pipe || channel == VoiceChannel.Proximity || channel == VoiceChannel.Camera ? 1 : 0;
            source.rolloffMode = AudioRolloffMode.Linear; source.minDistance = pipe ? PipeFull : NearFull;
            source.maxDistance = pipe ? StoneRules.PipeHears : VoiceRoutingPolicy.DefaultProximityRange;
            var playback = holder.AddComponent<VoicePlayback>();
            playback.Buffer = buffer;
            if (pipe)
            {
                // A pipe lets only the middle of a voice through. Unity runs a source's filters in the order in which they were
                // added: in front of the voice they would take the constant away, and nothing would be heard.
                holder.AddComponent<AudioHighPassFilter>().cutoffFrequency = PipeLow;
                holder.AddComponent<AudioLowPassFilter>().cutoffFrequency = PipeHigh;
            }
            playback.Play();
            return playback;
        }

        // Each voice has a constant of its own, and makes it again when the computer gets another sound device, such as a headset:
        // Unity then stops every source and forgets every clip that was made in code.
        private void Play()
        {
            if (carrier != null) Destroy(carrier);
            var ones = new float[VoiceAudioBuffer.SampleRate / 10];
            System.Array.Fill(ones, 1);
            carrier = AudioClip.Create("Voice carrier", ones.Length, 1, VoiceAudioBuffer.SampleRate, false);
            carrier.SetData(ones, 0);
            var source = GetComponent<AudioSource>();
            source.clip = carrier; source.Play();
        }

        private void OnEnable()
        {
            outputRate = AudioSettings.outputSampleRate;
            AudioSettings.OnAudioConfigurationChanged += ConfigurationChanged;
        }
        private void ConfigurationChanged(bool changed) { outputRate = AudioSettings.outputSampleRate; Play(); }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            var queued = Buffer;
            if (queued == null) { System.Array.Clear(data, 0, data.Length); return; }
            if (voice.Length != data.Length) voice = new float[data.Length];
            queued.ReadOutput(voice, channels, outputRate);
            for (int i = 0; i < data.Length; i++) data[i] *= voice[i] * FrontGain;
        }

        private void OnDisable() { AudioSettings.OnAudioConfigurationChanged -= ConfigurationChanged; }
        private void OnDestroy() { if (carrier != null) Destroy(carrier); }
    }
}

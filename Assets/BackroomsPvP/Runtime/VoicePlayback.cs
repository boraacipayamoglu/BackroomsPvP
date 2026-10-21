using UnityEngine;

namespace BackroomsPvP
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class VoicePlayback : MonoBehaviour
    {
        [System.NonSerialized] public VoiceAudioBuffer Buffer;
        private volatile int outputRate;
        private void OnEnable()
        {
            outputRate = AudioSettings.outputSampleRate;
            AudioSettings.OnAudioConfigurationChanged += ConfigurationChanged;
        }
        private void ConfigurationChanged(bool changed) { outputRate = AudioSettings.outputSampleRate; }
        private void OnAudioFilterRead(float[] data, int channels) { Buffer?.ReadOutput(data, channels, outputRate); }
        private void OnDisable() { AudioSettings.OnAudioConfigurationChanged -= ConfigurationChanged; }
    }
}

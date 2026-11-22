using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class VoiceAudioChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Voice Audio Checks")]
        public static void Run()
        {
            FloorCommunicationChecks.Run();
            FloorCommunicationAssetChecks.Run();
            VoiceProfileChecks.Run();
            VoiceRoutingChecks.Run();
            SameSectorRadioChecks.Run();
            var frame = new float[VoiceAudioBuffer.FrameSamples];
            var pcm = new byte[VoiceAudioBuffer.FrameBytes];
            for (int i = 0; i < frame.Length; i++) frame[i] = 0.5f;
            VoiceAudioBuffer.Encode(frame, pcm);
            var buffer = new VoiceAudioBuffer();
            var output = new float[960]; // 10 ms of stereo output at 48 kHz.
            buffer.Push(pcm); buffer.Push(pcm);
            buffer.ReadOutput(output, 2, 48000);
            Require(output[0] == 0 && buffer.ConsumedSamples == 0, "startup prebuffer");
            buffer.Push(pcm);
            buffer.ReadOutput(output, 2, 48000);
            Require(Math.Abs(output[0] - 0.5f) < 0.001f && output[0] == output[1], "PCM decode and stereo output");
            Require(buffer.ConsumedSamples >= 160 && buffer.ConsumedSamples <= 162, "16k to 48k rate");
            buffer.Clear(); buffer.ReadOutput(output, 2, 48000);
            Require(Array.TrueForAll(output, value => value == 0), "clear removes queued speech");
            for (int i = 0; i < 100; i++) buffer.Push(pcm);
            var drained = new float[16000];
            long before = buffer.ConsumedSamples;
            buffer.ReadOutput(drained, 1, 16000);
            Require(buffer.ConsumedSamples - before <= 4000, "bounded backlog");
            Require(drained[drained.Length - 1] == 0, "underrun is silence");
            frame[0] = 10; frame[1] = -10; frame[2] = float.NaN;
            VoiceAudioBuffer.Encode(frame, pcm);
            Require((short)(pcm[0] | pcm[1] << 8) == 32767 &&
                (short)(pcm[2] | pcm[3] << 8) == -32767 && pcm[4] == 0 && pcm[5] == 0, "PCM bounds and nonfinite handling");
            Debug.Log("[BPVP-VOICE-AUDIO] PASS checks=7; buffer/PCM/resampling only, not physical audio hardware.");
        }

        public static void BuildWindows() { Run(); LanPrototypeBuilder.BuildWindows(); }
        public static void BuildAppleSilicon() { Run(); LanMacBuilder.BuildAppleSilicon(); }
        private static void Require(bool passed, string check)
        { if (!passed) throw new InvalidOperationException("[BPVP-VOICE-AUDIO] FAIL " + check); }
    }
}

using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class CctvWarningChecks
    {
        [MenuItem("BackroomsPvP/Run CCTV Warning Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string reason) { if (!value) throw new InvalidOperationException("CCTV warning: " + reason); checks++; }
            var state = new CctvWarningState();
            Check(state.Ready(0) && !state.Active(0), "new round ready and dark");
            Check(state.TryTrigger(10, 1, out state), "first trigger");
            Check(state.Camera == 1 && state.ActiveUntil == 13 && state.ReadyAt == 55 && state.Count == 1, "3/45 timing and room");
            Check(state.Active(12.999) && !state.Active(13), "exact effect expiry");
            Check(state.Lit(10.1, 1) && !state.Lit(10.3, 1) && state.Lit(10.6, 1), "two flashes per second");
            Check(!state.Lit(10.1, 0) && !state.Lit(10.1, 2) && !state.Lit(13, 1), "only selected room during effect");
            Check(!state.TryTrigger(54.999, 2, out _) && state.TryTrigger(55, 2, out _), "shared exact cooldown boundary");
            foreach (double invalid in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1 })
                Check(!state.Ready(invalid) && !state.Active(invalid) && !state.TryTrigger(invalid, 0, out _), "invalid clock");
            foreach (int camera in new[] { -1, 3, int.MaxValue, int.MinValue })
                Check(!state.TryTrigger(55, camera, out var unchanged) && unchanged.Equals(state), "invalid camera cannot change state");
            for (int i = 0; i < 3; i++)
            {
                Check(state.TryTrigger(55, i, out var next) && next.Count == 2 && next.Camera == i && next.ReadyAt == 100, "all three destinations");
                Vector3 lamp = CctvWarningState.LampPosition(i);
                CctvCameraChecks.LegacyPose(i, out var eye, out var rotation);
                Vector3 relative = Quaternion.Inverse(rotation) * (lamp - eye);
                float height = Mathf.Tan(CctvRules.FieldOfView * Mathf.Deg2Rad / 2) * relative.z;
                Check(RoomLayout.RoomAt(lamp) == i + 1 && relative.z > CctvRules.NearClip && relative.z < CctvRules.FarClip &&
                    Mathf.Abs(relative.y) < height && Mathf.Abs(relative.x) < height * 1.6f, "lamp inside matching room and feed");
            }
            using var writer = new FastBufferWriter(64, Allocator.Temp);
            writer.WriteNetworkSerializable(state);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out CctvWarningState restored);
            Check(state.Equals(restored), "atomic snapshot serialization");
            Check(default(CctvWarningState).Ready(0) && default(CctvWarningState).Count == 0, "round reset clears shared history");
            Debug.Log("[BPVP-CCTV-WARNING-CHECKS] PASS checks=" + checks + "; three-second flash, shared cooldown boundaries, room geometry and snapshot.");
        }
    }
}

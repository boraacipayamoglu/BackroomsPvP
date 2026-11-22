using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class ShiftingWallChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Shifting Wall Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string name) { if (!value) throw new InvalidOperationException("Shifting wall: " + name); checks++; }
            var state = new ShiftingWallState();
            Check(!state.TryApply(false, 0, out _), "idle cannot change layout");
            for (int i = 0; i < 4; i++)
            {
                byte old = state.Layout; uint epoch = state.Epoch;
                Check(state.TryQueue(out state) && state.Pending && state.Epoch != epoch, "queue advances generation");
                Check(!state.TryQueue(out _), "duplicate request rejected");
                Check(!state.TryApply(true, 0, out var blocked) && blocked.Equals(state), "occupied sweep preserves state");
                Check(state.TryApply(false, 0, out state) && !state.Pending && state.Layout == 1 - old, "clear sweep changes once");
                Check(!state.TryApply(false, 0, out _), "no repeat without a new request");
                using var writer = new FastBufferWriter(32, Allocator.Temp);
                writer.WriteNetworkSerializable(state);
                using var reader = new FastBufferReader(writer, Allocator.Temp);
                reader.ReadNetworkSerializable(out ShiftingWallState restored);
                Check(restored.Equals(state), "atomic snapshot round trip");
            }
            state.TryQueue(out state);
            var cancelled = state.Cancel();
            Check(!cancelled.Pending && cancelled.Layout == state.Layout && cancelled.Epoch != state.Epoch, "round end cancels without moving");
            var reset = state.Reset();
            Check(!reset.Pending && reset.Layout == 0 && reset.Epoch != state.Epoch, "new round resets A");
            var invalid = new ShiftingWallState { Layout = 2, Pending = true };
            Check(!invalid.TryQueue(out _) && !invalid.TryApply(false, 0, out _), "invalid layout rejected");
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if (run == null || !run.HasWallFrame) throw new InvalidOperationException("Saved doorway anchor is missing.");
            var frame = run.WallFrame;
            for (byte layout = 0; layout < 2; layout++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<ShiftingWallPresentation>(ShiftingWallAssets.PrefabPath);
                if(prefab==null || !prefab.HasBindings)throw new InvalidOperationException("Bound wall prefab missing.");
                var wall = UnityEngine.Object.Instantiate(prefab).gameObject;
                try
                {
                    var position = ShiftingWallState.LocalPosition(layout);
                    wall.transform.SetPositionAndRotation(frame.TransformPoint(position), frame.rotation);
                    wall.transform.localScale = ShiftingWallState.Size;
                    Physics.SyncTransforms();
                    var bounds = new Bounds(position, ShiftingWallState.Size);
                    Check(bounds.min.z >= -RoomLayout.DoorHalfWidth && bounds.max.z <= RoomLayout.DoorHalfWidth, "wall stays inside aperture");
                    float gap = layout == 0 ? RoomLayout.DoorHalfWidth - bounds.max.z : bounds.min.z + RoomLayout.DoorHalfWidth;
                    Check(gap >= 1.5f && Mathf.Abs(bounds.max.y - 2.5f) < 0.001f, "1.5 m passage below lintel");
                    for (int step = 0; step <= 8; step++)
                    {
                        var feet = frame.TransformPoint(new Vector3(-1 + step * 0.25f, 0.1f, ShiftingWallState.PassageCenter(layout)));
                        Check(!Physics.CheckCapsule(feet + Vector3.up * 0.35f, feet + Vector3.up * 1.65f, 0.35f), "full body fits passage including fixed frame");
                    }
                    Check(ShiftingWallState.LocalSweptBounds.Contains(bounds.min) && ShiftingWallState.LocalSweptBounds.Contains(bounds.max), "sweep contains whole wall");
                }
                finally { UnityEngine.Object.DestroyImmediate(wall); }
            }
            foreach (float z in new[] { -0.75f, 0, 0.75f })
                Check(ShiftingWallState.OccupiesSweep(new Bounds(new Vector3(0, 1, z), new Vector3(0.7f, 2, 0.7f)), Vector3.zero, Quaternion.identity), "both endpoints and middle occupied");
            Check(ShiftingWallState.OccupiesSweep(new Bounds(new Vector3(-0.5f, 1, 0), new Vector3(0.5f, 2, 0.7f)), Vector3.zero, Quaternion.identity), "body touching sweep with feet outside wall thickness");
            Check(!ShiftingWallState.OccupiesSweep(new Bounds(new Vector3(-1, 1, 0), new Vector3(0.7f, 2, 0.7f)), Vector3.zero, Quaternion.identity), "clear side");
            Debug.Log("[BPVP-WALL-CHECKS] PASS checks=" + checks + "; atomic queue/apply/reset, occupied sweep, serialization, fixed frame and both 1.5 m capsule routes.");
        }
    }
}

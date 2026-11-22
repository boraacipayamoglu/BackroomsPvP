using System;
using UnityEditor;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class CctvChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run CCTV Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string reason) { if (!value) throw new InvalidOperationException("CCTV: " + reason); checks++; }
            foreach (bool spawned in new[] { false, true })
            foreach (bool owner in new[] { false, true })
            foreach (bool running in new[] { false, true })
            foreach (var role in new[] { VoiceRole.Unknown, VoiceRole.Monster, VoiceRole.Survivor })
            foreach (var life in new[] { SurvivorCondition.Healthy, SurvivorCondition.Injured, SurvivorCondition.Imprisoned, SurvivorCondition.Eliminated })
            foreach (bool operating in new[] { false, true })
            {
                Check(CctvRules.Allowed(spawned, owner, running, role, life, operating) ==
                    (spawned && owner && running && operating && role == VoiceRole.Survivor &&
                    (life == SurvivorCondition.Healthy || life == SurvivorCondition.Injured)), "station owner/role/life policy");
                if (!operating) Check(CctvRules.SpectatorAllowed(spawned, owner, running, role, life) ==
                    (spawned && owner && running && role == VoiceRole.Survivor && life == SurvivorCondition.Eliminated), "spectator owner/role/life policy");
            }
            Check((CctvRules.Mask(-1) & CctvRules.HiddenBit) == 0, "private layer excluded");
            Check((CctvRules.Mask(-1) | CctvRules.HiddenBit) == -1 && CctvRules.Mask(0) == 0, "other culling bits preserved");
            Check((Physics.DefaultRaycastLayers & CctvRules.HiddenBit) != 0, "camera privacy does not remove physics hits");
            Check(LayerMask.LayerToName(CctvRules.HiddenLayer) == CctvRules.LayerName, "reserved project privacy layer");
            var lease = CctvStationState.Empty;
            Check(!lease.Occupied && lease.Camera == -1 && !lease.TrySelect(0, out _), "empty station has no active camera");
            lease = lease.Change(12); uint old = lease.Epoch;
            Check(lease.Matches(12, old) && !lease.Matches(13, old), "owner fence");
            Check(lease.Camera == 0, "first feed on entry");
            Check(CctvRules.LimitAim(new Vector2(3, 4)).Equals(new Vector2(3, 4)) &&
                Mathf.Abs(CctvRules.LimitAim(new Vector2(20, -20)).magnitude - 5) < 0.001f, "local CCTV aim stays inside five degrees");
            for (int camera = 0; camera < CctvRules.CameraCount; camera++)
            {
                uint previousFeed = lease.FeedRevision;
                Check(lease.TrySelect(camera, out lease) && lease.Camera == camera && lease.Epoch == old && lease.Operator == 12, "selection retains lease");
                Check(lease.FeedRevision == previousFeed + (camera == 0 ? 0u : 1u), "actual feed switches invalidate old speaker packets");
                Check(CctvRules.CameraLit(true, lease, camera, 10.1) && !CctvRules.CameraLit(true, lease, camera, 10.6), "one blink per second");
                Check(!CctvRules.CameraLit(false, lease, camera, 10.1) && !CctvRules.CameraLit(true, lease, (camera + 1) % 10, 10.1), "only active feed blinks in round");
            }
            foreach (int invalid in new[]{-1, 10, int.MaxValue}) Check(!lease.TrySelect(invalid, out var unchanged) && unchanged.Equals(lease), "invalid selection retains state");
            foreach (double invalid in new[]{-1, double.NaN, double.PositiveInfinity}) Check(!CctvRules.CameraLit(true, lease, lease.Camera, invalid), "invalid clock dark");
            lease = lease.Change(ulong.MaxValue).Change(12);
            Check(!lease.Matches(12, old) && lease.Matches(12, lease.Epoch), "reentry invalidates old lease");
            using var writer = new FastBufferWriter(32, Allocator.Temp);
            writer.WriteNetworkSerializable(lease);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out CctvStationState restored);
            Check(lease.Equals(restored), "atomic operator/epoch serialization");
            Debug.Log("[BPVP-CCTV-CHECKS] PASS checks=" + checks + "; owner/life policy, culling mask and layer/physics separation. Authored poses checked separately.");
        }
        public static void CheckWiring()
        {
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if (!CctvPrivacy.Gather(run, out var renderers)) throw new InvalidOperationException("CCTV requires both clue boards and terminal renderers.");
            Debug.Log("[BPVP-CCTV-WIRING] PASS private puzzle renderers=" + renderers.Count);
        }
    }
}

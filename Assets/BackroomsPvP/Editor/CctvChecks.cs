using System;
using UnityEditor;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class CctvChecks
    {
        [MenuItem("BackroomsPvP/Run CCTV Checks")]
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
            for (int i = 0; i < CctvRules.CameraCount; i++)
            {
                Check(CctvRules.TryPose(i, out var position, out var rotation) && RoomLayout.RoomAt(position) == i + 1 && position.y < 3,
                    "fixed pose inside room, below wall top");
                Check((rotation * Vector3.forward).y < 0, "camera looks down into a doorway");
            }
            foreach (int invalid in new[] { -1, 3, int.MaxValue }) Check(!CctvRules.TryPose(invalid, out _, out _), "invalid camera index");
            Check((CctvRules.Mask(-1) & CctvRules.HiddenBit) == 0, "private layer excluded");
            Check((CctvRules.Mask(-1) | CctvRules.HiddenBit) == -1 && CctvRules.Mask(0) == 0, "other culling bits preserved");
            Check((Physics.DefaultRaycastLayers & CctvRules.HiddenBit) != 0, "camera privacy does not remove physics hits");
            Check(LayerMask.LayerToName(CctvRules.HiddenLayer) == CctvRules.LayerName, "reserved project privacy layer");
            var lease = CctvStationState.Empty;
            Check(!lease.Occupied, "empty station");
            lease = lease.Change(12); uint old = lease.Epoch;
            Check(lease.Matches(12, old) && !lease.Matches(13, old), "owner fence");
            lease = lease.Change(ulong.MaxValue).Change(12);
            Check(!lease.Matches(12, old) && lease.Matches(12, lease.Epoch), "reentry invalidates old lease");
            using var writer = new FastBufferWriter(32, Allocator.Temp);
            writer.WriteNetworkSerializable(lease);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out CctvStationState restored);
            Check(lease.Equals(restored), "atomic operator/epoch serialization");
            Debug.Log("[BPVP-CCTV-CHECKS] PASS checks=" + checks + "; owner/life policy, bounded fixed poses, culling mask and layer/physics separation.");
        }
        public static void CheckWiring()
        {
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if (!CctvPrivacy.Gather(run, out var renderers)) throw new InvalidOperationException("CCTV requires both clue boards and terminal renderers.");
            Debug.Log("[BPVP-CCTV-WIRING] PASS private puzzle renderers=" + renderers.Count);
        }
    }
}

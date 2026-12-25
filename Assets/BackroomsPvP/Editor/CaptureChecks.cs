using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class CaptureChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Capture Checks")]
        public static void Run()
        {
            int checks = 0;
            var state = new SurvivorState();
            Require(state.IsFree && state.VoiceLife == VoiceLifeState.Free, "Initial state"); checks++;
            // A bandage heals an injury only, and the healed player's hands and feet go on: the same life number.
            Require(!state.Heal() && state.Hit(true, 0), "A whole arm needs no bandage"); checks++;
            uint hurtEpoch = state.Epoch;
            Require(state.Heal() && state.Condition == SurvivorCondition.Healthy && state.Captures == 0 && state.Epoch == hurtEpoch, "A bandage heals"); checks++;
            Require(!state.Heal(), "Only once"); checks++;
            Require(state.Hit(true, 0) && state.Condition == SurvivorCondition.Injured && state.Captures == 0, "Seen injury"); checks++;
            Require(state.Hit(true, 1000) && state.Condition == SurvivorCondition.Imprisoned && state.Captures == 1, "Persistent injury / first capture"); checks++;
            Require(!state.Hit(false, 1001) && state.VoiceLife == VoiceLifeState.Imprisoned, "Prison hit rejected"); checks++;
            Require(!state.Heal() && state.Condition == SurvivorCondition.Imprisoned, "No bandage in Holding"); checks++;
            uint capturedEpoch = state.Epoch;
            Require(state.Rescue(1002) && state.IsFree && state.Captures == 1 && state.Epoch != capturedEpoch, "Rescue preserves count"); checks++;
            Require(!state.Hit(false, 1004.999) && state.Condition == SurvivorCondition.Healthy, "Protected before boundary"); checks++;
            Require(state.Hit(false, 1005) && state.Condition == SurvivorCondition.Eliminated && state.Captures == 2, "Protection expiry / second capture"); checks++;
            Require(!state.Hit(true, 1006) && !state.Rescue(1006) && !state.Heal() && state.VoiceLife == VoiceLifeState.Eliminated, "Permanent elimination"); checks++;
            using var writer = new FastBufferWriter(64, Allocator.Temp);
            writer.WriteNetworkSerializable(state);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out SurvivorState decoded);
            Require(decoded.Equals(state), "Network snapshot"); checks++;
            uint oldEpoch = state.Epoch; state = state.Reset();
            Require(state.Condition == SurvivorCondition.Healthy && state.Captures == 0 && state.ProtectedUntil == 0 && state.Epoch != oldEpoch, "Round reset"); checks++;
            Require(state.Hit(false, 0) && state.Condition == SurvivorCondition.Imprisoned, "Unseen instant capture"); checks++;
            Require(state.Rescue(1) && state.Hit(true, 4) && state.Condition == SurvivorCondition.Injured && state.Captures == 1,
                "Rescued health requires two seen hits"); checks++;
            Require(state.Heal() && state.Condition == SurvivorCondition.Healthy && state.Captures == 1 && state.Hit(true, 4.5) && state.Condition == SurvivorCondition.Injured,
                "A bandage keeps the number of captures"); checks++;
            Require(state.Hit(true, 5) && state.Condition == SurvivorCondition.Eliminated, "Second seen capture"); checks++;
            foreach (double invalid in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                state = state.Reset(); Require(!state.Hit(true, invalid), "Invalid hit time");
                state.Hit(false, 0); Require(!state.Rescue(invalid), "Invalid rescue time"); checks += 2;
            }
            for (int i = 0; i < 3; i++)
            {
                Vector3 spot = RoomCaptureAssets.LegacyFeet(i);
                Require(RoomLayout.RoomAt(spot) == 1 && Mathf.Abs(spot.z) > RoomLayout.DoorHalfWidth, "Holding location"); checks++;
                for (int j = 0; j < i; j++) { Require(Vector3.Distance(spot, RoomCaptureAssets.LegacyFeet(j)) > 1.2f, "Holding spacing"); checks++; }
            }
            Debug.Log("[BPVP-CAPTURE-CHECKS] PASS checks=" + checks + "; injury, captures, rescue, immunity boundary, voice states, reset and snapshot.");
        }
        private static void Require(bool value, string message)
        { if (!value) throw new InvalidOperationException("Capture: " + message); }
    }
}

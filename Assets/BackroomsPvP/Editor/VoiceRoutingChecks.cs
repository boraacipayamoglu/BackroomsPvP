using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class VoiceRoutingChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Voice Routing Policy Checks")]
        public static void Run()
        {
            int passed = 0;
            // Rows/columns: free survivor, imprisoned survivor, eliminated survivor,
            // free monster, invalid imprisoned monster, unknown role, unknown life, default snapshot.
            string[] proximity = { "11010000", "11010000", "00000000", "00000000",
                "00000000", "00000000", "00000000", "00000000" };
            string[] radio = { "11000000", "11000000", "00000000", "00000000",
                "00000000", "00000000", "00000000", "00000000" };
            for (int source = 0; source < 8; source++)
            for (int target = 0; target < 8; target++)
            {
                Check("proximity matrix " + source + " -> " + target,
                    VoiceRoutingPolicy.CanReceive(Profile(source, 10, 1), Profile(target, 100, 2), VoiceChannel.Proximity),
                    proximity[source][target] == '1', ref passed);
                Check("radio matrix " + source + " -> " + target,
                    VoiceRoutingPolicy.CanReceive(Profile(source, 10, 1), Profile(target, 100, 2), VoiceChannel.Radio),
                    radio[source][target] == '1', ref passed);
            }

            string[] adjacentRooms = { "010", "101", "010" };
            for (int sourceRoom = 1; sourceRoom <= 3; sourceRoom++)
            for (int targetRoom = 1; targetRoom <= 3; targetRoom++)
                Check("radio rooms " + sourceRoom + " -> " + targetRoom,
                    VoiceRoutingPolicy.CanReceive(Survivor(1, sourceRoom), Survivor(2, targetRoom,
                        area: 99, position: new Vector3(1000, 0, 0)), VoiceChannel.Radio),
                    adjacentRooms[sourceRoom - 1][targetRoom - 1] == '1', ref passed);

            VoiceParticipant speaker = Survivor(1, 1);
            Expect("nearby", speaker, Survivor(2, 2, position: new Vector3(2, 0, 0)), true, ref passed);
            Expect("exact range boundary", speaker, Survivor(2, 2, position: new Vector3(8, 0, 0)), true, ref passed);
            Expect("past range boundary", speaker, Survivor(2, 2, position: new Vector3(8.01f, 0, 0)), false, ref passed);
            Expect("vertical distance counts", speaker, Survivor(2, 2, position: new Vector3(0, 8.01f, 0)), false, ref passed);
            Expect("different acoustic area", speaker, Survivor(2, 2, area: 1), false, ref passed);
            Expect("unassigned acoustic areas", Survivor(1, 1, area: -1), Survivor(2, 2, area: -1), false, ref passed);
            Expect("same client has no loopback", speaker, Survivor(1, 2), false, ref passed);
            Expect("nonfinite sender position", Survivor(1, 1, position: new Vector3(float.NaN, 0, 0)),
                Survivor(2, 2), false, ref passed);
            Expect("nonfinite recipient position", speaker,
                Survivor(2, 2, position: new Vector3(0, float.PositiveInfinity, 0)), false, ref passed);
            Expect("overflowing distance", Survivor(1, 1, position: new Vector3(float.MaxValue, 0, 0)),
                Survivor(2, 2, position: new Vector3(-float.MaxValue, 0, 0)), false, ref passed);

            foreach (float range in new[] { 0f, -1f, float.NaN, float.PositiveInfinity, float.MaxValue })
                Check("invalid range " + range,
                    VoiceRoutingPolicy.CanReceive(speaker, Survivor(2, 2), VoiceChannel.Proximity, range),
                    false, ref passed);
            Check("custom range allows", VoiceRoutingPolicy.CanReceive(speaker,
                Survivor(2, 2, position: new Vector3(10, 0, 0)), VoiceChannel.Proximity, 12), true, ref passed);
            Check("custom range blocks", VoiceRoutingPolicy.CanReceive(speaker,
                Survivor(2, 2, position: new Vector3(10, 0, 0)), VoiceChannel.Proximity, 9), false, ref passed);
            Check("unknown channel", VoiceRoutingPolicy.CanReceive(speaker, Survivor(2, 2), VoiceChannel.Unknown), false, ref passed);
            Check("out of range channel", VoiceRoutingPolicy.CanReceive(speaker, Survivor(2, 2), (VoiceChannel)99), false, ref passed);
            Check("radio has no self loopback", VoiceRoutingPolicy.CanReceive(speaker, Survivor(1, 2), VoiceChannel.Radio), false, ref passed);
            foreach (int room in new[] { -1, 0, 4, int.MaxValue })
            {
                Check("invalid sender radio room " + room, VoiceRoutingPolicy.CanReceive(
                    Survivor(1, room), Survivor(2, 2), VoiceChannel.Radio), false, ref passed);
                Check("invalid receiver radio room " + room, VoiceRoutingPolicy.CanReceive(
                    speaker, Survivor(2, room), VoiceChannel.Radio), false, ref passed);
            }

            Debug.Log("[BPVP-VOICE-POLICY] PASS checks=" + passed +
                      ". Policy only; microphone, packet routing and audio playback are not tested.");
        }

        private static VoiceParticipant Survivor(ulong id, int room, int area = 0, Vector3 position = default)
        {
            return new VoiceParticipant(id, VoiceRole.Survivor, VoiceLifeState.Free, room, area, position);
        }

        private static VoiceParticipant Profile(int profile, ulong id, int room)
        {
            if (profile == 7) return default;
            VoiceRole role = profile <= 2 || profile == 6 ? VoiceRole.Survivor :
                profile <= 4 ? VoiceRole.Monster : VoiceRole.Unknown;
            VoiceLifeState state = profile == 1 || profile == 4 ? VoiceLifeState.Imprisoned :
                profile == 2 ? VoiceLifeState.Eliminated : profile == 6 ? VoiceLifeState.Unknown : VoiceLifeState.Free;
            return new VoiceParticipant(id, role, state, room, 0, Vector3.zero);
        }

        private static void Expect(string name, VoiceParticipant sender, VoiceParticipant receiver,
            bool expected, ref int passed)
        {
            Check(name, VoiceRoutingPolicy.CanReceive(sender, receiver, VoiceChannel.Proximity), expected, ref passed);
        }

        private static void Check(string name, bool actual, bool expected, ref int passed)
        {
            if (actual != expected)
                throw new InvalidOperationException("[BPVP-VOICE-POLICY] FAIL " + name +
                    ": expected=" + expected + " actual=" + actual);
            passed++;
        }
    }
}

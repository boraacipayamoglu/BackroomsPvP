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

            // A voice out of a pipe (decision 135): a free survivor speaks into the other end, and everyone alive near the opening
            // hears it, in whatever sector they stand.
            Vector3 mouth = new Vector3(100, 1.45f, 40);
            string[] pipe = { "11010000", "00000000", "00000000", "00000000", "00000000", "00000000", "00000000", "00000000" };
            for (int source = 0; source < 8; source++)
            for (int target = 0; target < 8; target++)
                Pipe("pipe matrix " + source + " -> " + target, Profile(source, 10, 1), Profile(target, 100, 2), Vector3.up, pipe[source][target] == '1', ref passed);
            VoiceParticipant Near(Vector3 from, int room = 3, int area = 3) => Survivor(2, room, area, new Vector3(mouth.x, 0.1f, mouth.z) + from);
            var far = Survivor(1, 1, 1, new Vector3(-50, 0.1f, 20));
            foreach (var way in new[] { Vector3.right, Vector3.back, new Vector3(0.6f, 0, 0.8f) })
            {
                Pipe("at 8 m", far, Near(way * 7.999f), mouth, true, ref passed);
                Pipe("past 8 m", far, Near(way * 8.01f), mouth, false, ref passed);
            }
            foreach (var (room, area) in new[] { (1, 1), (2, 2), (3, 3), (0, -1) })
                Pipe("a listener in sector " + room, far, Near(Vector3.right * 5, room, area), mouth, true, ref passed);
            Pipe("the speaker's sector does not matter", Survivor(1, 0, -1, new Vector3(-50, 0, 20)), Near(Vector3.zero), mouth, true, ref passed);
            Pipe("nobody hears themselves out of a pipe", Survivor(2, 1, 1, new Vector3(-50, 0, 20)), Near(Vector3.zero), mouth, false, ref passed);
            Pipe("a listener at no place", far, Near(new Vector3(float.NaN, 0, 0)), mouth, false, ref passed);
            Pipe("a listener infinitely far away", far, Near(new Vector3(0, 0, float.PositiveInfinity)), mouth, false, ref passed);
            Pipe("an opening at no place", far, Near(Vector3.zero), new Vector3(100, 1.45f, float.NaN), false, ref passed);

            // A knock rings for the same people, and for the one who knocked too. A height does not count, as for the voice.
            const string rings = "11010000";
            for (int target = 0; target < 8; target++)
                Check("a ring for profile " + target, VoiceRoutingPolicy.HearsAtPipe(Profile(target, 100, 2), Vector3.up), rings[target] == '1', ref passed);
            foreach (var way in new[] { Vector3.zero, Vector3.right * 7.999f, Vector3.back * 7.999f, new Vector3(5, 6, 5) })
                Check("a ring heard at " + way, VoiceRoutingPolicy.HearsAtPipe(Near(way), mouth), true, ref passed);
            foreach (var way in new[] { Vector3.right * 8.01f, new Vector3(6, 0, 6), new Vector3(float.NaN, 0, 0), new Vector3(0, 0, float.NegativeInfinity) })
                Check("a ring not heard at " + way, VoiceRoutingPolicy.HearsAtPipe(Near(way), mouth), false, ref passed);
            Check("a ring at no place", VoiceRoutingPolicy.HearsAtPipe(Near(Vector3.zero), new Vector3(float.NaN, 1.45f, 40)), false, ref passed);
            // A gate is heard by the same people, further away (decision 136).
            foreach (float metres in new[] { GateRules.HeardMetres, GateRules.BreakHeardMetres })
            {
                for (int target = 0; target < 8; target++)
                    Check("a gate for profile " + target + ", heard within " + metres + " m", VoiceRoutingPolicy.HearsAt(Profile(target, 100, 2), Vector3.up, metres), rings[target] == '1', ref passed);
                foreach (var way in new[] { Vector3.right, Vector3.back, new Vector3(0.6f, 0, 0.8f) })
                    foreach (var (at, heard) in new[] { (metres - 0.001f, true), (metres + 0.01f, false) })
                        Check("a gate " + at + " m away towards " + way + ", heard within " + metres + " m", VoiceRoutingPolicy.HearsAt(Near(way * at), mouth, metres), heard, ref passed);
            }
            foreach (float metres in new[] { 0, -1, float.NaN, float.PositiveInfinity })
                Check("a gate heard within " + metres + " m", VoiceRoutingPolicy.HearsAt(Near(Vector3.zero), mouth, metres), false, ref passed);
            Check("a pipe is not a channel of the direct voice", VoiceRoutingPolicy.CanReceive(speaker, Survivor(2, 2), VoiceChannel.Pipe), false, ref passed);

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

        private static void Pipe(string name, VoiceParticipant sender, VoiceParticipant receiver, Vector3 mouth, bool expected, ref int passed)
        {
            Check(name, VoiceRoutingPolicy.HearsPipe(sender, receiver, mouth), expected, ref passed);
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

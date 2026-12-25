using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    // Part 3 of the stone puzzle in the game, inside the new floor's round test (Docs/NewFloorPipesBuildPlan.md): a voice through
    // the pipes, a floor without a radio, and knocks on the pipes. The test windows send silent voice frames and count what
    // arrives, and they count the rings. Nothing is heard.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        // One voice of a test: who talks, at which end of a pipe they stand, who gets the voice from the speaker, and who gets it
        // out of which end. Players by their number in the test; 0 is the host.
        private struct Said { public int Speaker; public PipeMouth At, Out; public int[] Near, Far; }

        // What the test sends for a second. Nearby: each speaker's nearby voice. Radio: the same by radio. Forged: frames that say
        // they come out of a pipe. The last three the host makes by hand, as its own voice: a copy out of Pipe in for client 2, the
        // same with a state from before client 2's last one, and a copy out of the stone wall's pipe for client 1.
        private enum Words { Nearby, Radio, Forged, Copy, LateCopy, StoneCopy }

        // How often an end rings in a test, and on whose computers.
        private struct Rang { public PipeMouth End; public int Times; public int[] Heard; }

        private const string KnockLine = "Press E to knock on the pipe", VoicesLine = "\nVoices come out here.";
        private static readonly Vector3 RimHome = new Vector3(0, 0, -0.265f);      // in its pipe, as the floor was built
        private readonly int[] ringsBefore = new int[5];
        private readonly float[] rimMoved = new float[5];
        private bool knockPressed, fistSeen; private float fistNearest;
        private int knockStage;              // how many of its hand-made knocks this computer has sent in this part of the step
        private int stoneRings, stoneKnocks; // in the steps at the stones

        private const string MicrophoneOff = "Your microphone is off.", PipeBlocked = "The right pipe is blocked.";
        private static readonly int[] Nobody = Array.Empty<int>();
        private readonly long[,] pipeHeard = new long[4, 8], pipeBefore = new long[4, 8];     // by speaker and channel
        private readonly byte[] pipePcm = new byte[VoiceAudioBuffer.FrameBytes];
        private readonly Vector3?[] talkPlaces = new Vector3?[4];
        private bool pipeWatching, pipeEdgeSeen;
        private int talksDone, talkPhase;
        private double talkAt, talkNext;
        private long talkDropped, talkForwarded, pipeLast, pipeNearLast;

        private void PipeReceived(ulong speaker, VoiceChannel channel)
        {
            for (int i = 0; i < 4; i++) if (ids[i] == speaker) pipeHeard[i, (int)channel]++;
        }
        private void DetachPipes() { if (pipeWatching && voice != null) voice.PacketReceived -= PipeReceived; }

        private string TalkFile(string name, int player) => Path.Combine(folder, sequence + "-" + talksDone + "-" + name + "-" + player);
        private bool TalkFiles(string name) { for (int i = 0; i < 4; i++) if (!File.Exists(TalkFile(name, i))) return false; return true; }
        private long HeardSince(int speaker, VoiceChannel channel) => pipeHeard[speaker, (int)channel] - pipeBefore[speaker, (int)channel];

        // The opening of a pipe's end as it stands in the scene.
        private static Vector3 PipeOpening(StoneSet set, Transform wall, PipeMouth end) => PipeEndAt(set, wall, end).Find("Opening").position;
        private static Transform PipeEndAt(StoneSet set, Transform wall, PipeMouth end) =>
            end == PipeMouth.Fire ? set.Fire.Find("Pipe") : end == PipeMouth.In ? set.Colours.Find("Pipe in") : end == PipeMouth.Out ? set.Colours.Find("Pipe out") : wall.Find("Pipe");

        // Every frame of a talk or a knock: how far the metal of each end has moved on this computer, and where the own fist is.
        private void WatchMetal(StoneSet set, Transform wall)
        {
            bool fist = set.Fist.gameObject.activeInHierarchy;
            fistSeen |= fist;
            for (var end = PipeMouth.Fire; end <= PipeMouth.Stone; end++)
            {
                var rim = PipeEndAt(set, wall, end).Find("Rim");
                rimMoved[(int)end] = Mathf.Max(rimMoved[(int)end], Vector3.Distance(rim.localPosition, RimHome));
                if (fist) fistNearest = Mathf.Min(fistNearest, Vector3.Distance(set.Fist.position, rim.position));
            }
        }

        private void RequireMetal(StoneSet set, Transform wall, PipeMouth end, bool moved, string what)
        {
            float most = rimMoved[(int)end];
            Require(moved ? most > 0.0005f && most < 0.01f : most == 0, what + ": the metal of the end " + end + " has moved " + most + " m on this computer");
            Require(PipeEndAt(set, wall, end).Find("Rim").localPosition == RimHome, what + ": the metal of the end " + end + " does not come to rest");
        }

        private void RequirePlaces(string what)
        {
            for (int i = 0; i < 4; i++)
                if (talkPlaces[i].HasValue) Require(Vector3.Distance(Player(i).transform.position, talkPlaces[i].Value) < 0.3f, what + ": player " + i + " stands at " + Player(i).transform.position + ", not " + talkPlaces[i]);
        }

        private void TalkPlace(int player, Vector3 feet, string what) { Put(player, feet, what); talkPlaces[player] = feet; }

        // The host puts the bodies in their places. True as soon as they and the host's voice state are on all four computers;
        // pipeBefore holds what every voice had brought until then.
        private bool TalkReady(Action place)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (talkPhase == 0)
            {
                Array.Clear(talkPlaces, 0, 4); if (slot == 0) place();
                Array.Clear(rimMoved, 0, 5); knockPressed = fistSeen = false; fistNearest = 99; knockStage = 0;
                talkPhase = 1; talkAt = now;
            }
            if (talkPhase == 1 && now - talkAt > 0.9 && voice.Profiles.Count == 4)
            {
                for (var end = PipeMouth.Fire; end <= PipeMouth.Stone; end++) ringsBefore[(int)end] = Run.PipeRings(end);
                Array.Copy(pipeHeard, pipeBefore, pipeHeard.Length); talkDropped = voice.DroppedPackets; talkForwarded = voice.ForwardedPackets;
                File.WriteAllText(TalkFile("ready", slot), "ready"); talkPhase = 2;
            }
            if (talkPhase == 2 && TalkFiles("ready")) { talkPhase = 3; talkAt = talkNext = now; }
            return talkPhase >= 3;
        }

        private bool TalkTurn()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < talkNext) return false;
            talkNext = now + 0.03;
            return true;
        }

        // True as soon as all four computers have looked at what they heard. Only then the bodies may move again.
        private bool TalkOver()
        {
            if (talkPhase == 3) { File.WriteAllText(TalkFile("heard", slot), "heard"); talkPhase = 4; }
            if (!TalkFiles("heard")) return false;
            talksDone++; talkPhase = 0;
            return true;
        }

        // The index-th talk of a step: these voices sound for a second, all at once. Then every computer has got each of them exactly
        // as the test says and nothing else. True when it is over.
        private bool Talk(int index, StoneSet set, Transform wall, Words words, Action place, params Said[] voices)
        {
            if (talksDone != index) return talksDone > index;
            if (!TalkReady(place)) return false;
            double since = Time.realtimeSinceStartupAsDouble - talkAt;
            if (talkPhase == 3)
            {
                WatchMetal(set, wall);
                if (since < 1 && TalkTurn())
                {
                    if (words == Words.Nearby || words == Words.Radio || words == Words.Forged)
                    {
                        foreach (var said in voices)
                            if (said.Speaker != slot) continue;
                            else if (words == Words.Forged) voice.SendTestRevisionFrame(voice.Revision, VoiceChannel.Pipe, pipePcm);
                            else voice.SendTestFrame(words == Words.Radio ? VoiceChannel.Radio : VoiceChannel.Proximity, pipePcm);
                    }
                    else if (slot == 0)
                    {
                        int to = words == Words.StoneCopy ? 1 : 2;
                        voice.SendTestPipeDown(ids[to], ids[0], words == Words.LateCopy ? voice.Profiles[ids[to]].Since - 1 : voice.Revision,
                            words == Words.StoneCopy ? PipeMouth.Stone : PipeMouth.In, pipePcm);
                    }
                }
                if (since < 1.7) return false;
                bool anybody = false;
                for (int from = 0; from < 4; from++)
                {
                    int said = Array.FindIndex(voices, v => v.Speaker == from);
                    bool near = said >= 0 && Array.IndexOf(voices[said].Near, slot) >= 0, far = said >= 0 && Array.IndexOf(voices[said].Far, slot) >= 0;
                    anybody |= said >= 0 && voices[said].Near.Length + voices[said].Far.Length > 0;
                    for (int c = 1; c < 8; c++)
                    {
                        var channel = (VoiceChannel)c; long got = HeardSince(from, channel);
                        bool wanted = channel == VoiceChannel.Proximity ? near : channel == VoiceChannel.Pipe && far;
                        Require(wanted ? got > 5 : got == 0, "talk " + index + ": this computer got " + got + " frames of player " + from + " as " + channel + (wanted ? "; the voice should sound here" : "; nothing should sound here"));
                    }
                    if (near) RequireVoiceAt(from, VoiceChannel.Proximity, Player(from).transform.position + Vector3.up * 1.5f, index);
                    if (far) RequireVoiceAt(from, VoiceChannel.Pipe, PipeOpening(set, wall, voices[said].Out), index);
                    if (said >= 0 && (slot == 0 || slot == from))
                        Require(Player(from).AtPipe == voices[said].At, "talk " + index + ": player " + from + " stands at the pipe's end " + Player(from).AtPipe + ", not " + voices[said].At);
                }
                // The metal of an end trembles while a voice comes out of it, on the computers that hear it.
                for (var end = PipeMouth.Fire; end <= PipeMouth.Stone; end++)
                    RequireMetal(set, wall, end, Array.Exists(voices, v => v.Out == end && Array.IndexOf(v.Far, slot) >= 0), "talk " + index);
                Require(!fistSeen, "talk " + index + ": a fist shows without a knock");
                if (slot == 0)
                {
                    RequirePlaces("talk " + index);
                    // Where nobody may hear anything, the frames did come to the host, and the host dropped them.
                    if (!anybody && words <= Words.Forged)
                        Require(voice.DroppedPackets > talkDropped + 5 && voice.ForwardedPackets == talkForwarded, "talk " + index + ": the host dropped " + (voice.DroppedPackets - talkDropped) + " frames and passed " + (voice.ForwardedPackets - talkForwarded) + " on");
                }
            }
            return TalkOver();
        }

        // The index-th knock of a step. hands: what this computer's own player does, every frame. After 2.2 seconds every end has rung
        // here as often as the test says, only its metal has moved, and a fist showed before the eyes that pressed E. True when
        // it is over.
        private bool Knocks(int index, StoneSet set, Transform wall, Action place, Action<float> hands, params Rang[] rings)
        {
            if (talksDone != index) return talksDone > index;
            if (!TalkReady(place)) return false;
            if (talkPhase == 3)
            {
                float since = (float)(Time.realtimeSinceStartupAsDouble - talkAt); string what = "knock " + index;
                WatchMetal(set, wall);
                hands(since);
                if (since < 2.2f) return false;
                for (var end = PipeMouth.Fire; end <= PipeMouth.Stone; end++)
                {
                    int got = Run.PipeRings(end) - ringsBefore[(int)end], wanted = 0;
                    foreach (var ring in rings) if (ring.End == end && Array.IndexOf(ring.Heard, slot) >= 0) wanted = ring.Times;
                    Require(got == wanted, what + ": the end " + end + " rang " + got + " times on this computer, not " + wanted);
                    RequireMetal(set, wall, end, wanted > 0, what);
                }
                Require(fistSeen == knockPressed && !set.Fist.gameObject.activeInHierarchy, what + (knockPressed ? ": no fist shows, or it stays" : ": a fist shows on a computer that did not press E"));
                if (knockPressed) Require(fistNearest < 0.14f, what + ": the fist comes only to " + fistNearest + " m of the rim's middle");
                if (slot == 0) RequirePlaces(what);
            }
            return TalkOver();
        }

        // The own player presses E, once.
        private void PressKnock(float since, float at)
        {
            if (knockPressed || since < at) return;
            knockPressed = true; Local.PressTestKnock();
        }

        // What a changed client may send at this second: a knock on that end with a look at this point.
        private void SendKnock(int stage, float since, float at, PipeMouth end, Vector3 look, float turned = 0)
        {
            if (knockStage != stage || since < at) return;
            knockStage++;
            LookAt(Local.PhysicalEye, look, out float yaw, out float pitch); Local.SendTestKnock(end, yaw + turned, pitch);
        }

        private void RequireKnockLine(string line) =>
            Require(Local.TestStoneLine == line, "this computer reads \"" + (Local.TestStoneLine ?? "no line") + "\" at the pipe, not \"" + (line ?? "no line") + "\"");

        // What this computer's survivor reads at a pipe. The test windows have no microphone and no keyboard.
        private void RequireTalkLine(string start)
        {
            string line = voice.TestTalkLine;
            Require(start == null ? line == null : line != null && line.StartsWith(start, StringComparison.Ordinal), "this computer reads \"" + (line ?? "no line") + "\" at the pipes, not \"" + (start ?? "no line") + "\"");
        }

        private void RequireVoiceAt(int from, VoiceChannel channel, Vector3 at, int index)
        {
            var sound = GameObject.Find("Voice " + ids[from] + " " + channel);
            Require(sound != null, "talk " + index + ": the voice of player " + from + " has no sound source as " + channel);
            Require(Vector3.Distance(sound.transform.position, at) < 0.03f && sound.GetComponent<AudioSource>().spatialBlend == 1,
                "talk " + index + ": the voice of player " + from + " comes from " + sound.transform.position + " as " + channel + ", not from " + at);
        }

        private bool StepNewFloorPipes()
        {
            if (!command.StartsWith("pipe-", StringComparison.Ordinal) && !command.StartsWith("knock-", StringComparison.Ordinal)) return false;
            var local = Local;
            if (Run == null || local == null) return true;
            var floor = session.Rooms.NewFloorLayout;
            bool first = !acted;
            if (first) { talksDone = talkPhase = stoneStage = 0; pipeEdgeSeen = false; pipeLast = -1; }
            acted = true;
            if (!pipeWatching) { pipeWatching = true; voice.PacketReceived += PipeReceived; }
            if (!stoneLogHeard) { stoneLogHeard = true; Application.logMessageReceived += HearStoneLog; }
            Require(stoneError == null, "this computer logged an error during the puzzle: " + stoneError);
            var set = Run.StoneSetShown;
            Require(Run.PvpRunning && set != null && floor != null && set == floor.Stones && session.Rooms.ShownLayout == floor, "the new floor shows its stone puzzle in a round");
            var deal = StonePuzzleDeal.Create(StoneSeed, StoneRules.Spots);
            var board = Run.Stones; var wall = set.Places[deal.Place];
            Vector3 atFire = Stand(set.Fire, 0.98f, 1), besideFire = Stand(set.Fire, -0.9f, 1), atIn = Stand(set.Colours, -0.89f, 1.2f),
                atOut = Stand(set.Colours, 0.89f, 1.2f), besideIn = Stand(set.Colours, -1.9f, 1.2f), left = Stand(wall, -1, 1), right = Stand(wall, 1, 1);
            Vector2 axes = Vector2.zero;
            Said Voice(int speaker, PipeMouth at, int[] near, int[] far, PipeMouth comesOut = PipeMouth.None) => new Said { Speaker = speaker, At = at, Near = near, Far = far, Out = comesOut };
            bool Talks(int index, Words words, Action place, params Said[] voices) => Talk(index, set, wall, words, place, voices);
            Vector3 fireMouth = PipeOpening(set, wall, PipeMouth.Fire), inMouth = PipeOpening(set, wall, PipeMouth.In), outMouth = PipeOpening(set, wall, PipeMouth.Out), stoneMouth = PipeOpening(set, wall, PipeMouth.Stone);
            Vector3 atStone = Stand(wall, StoneSet.PipeX, 1);
            Vector3? face = null;            // what this computer's player looks at; nothing: the wall of the room
            Rang Rings(PipeMouth end, int times, params int[] heard) => new Rang { End = end, Times = times, Heard = heard };
            bool Knocked(int index, Action place, Action<float> hands, params Rang[] rings) => Knocks(index, set, wall, place, hands, rings);
            float FlatTo(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
            void InColourRoom() { TalkPlace(2, atIn, "the place at Pipe in"); TalkPlace(3, atOut, "the place at Pipe out"); TalkPlace(0, besideIn, "the place beside Pipe in"); }
            bool done = false;
            switch (command)
            {
                case "pipe-fire":
                    // Two metres beside the fire's pipe a voice goes nowhere. At the pipe the colour room hears it out of Pipe in, the
                    // monster too, 127 m away. A line tells the survivors at the two ends that take a voice.
                    if (talkPhase == 3) RequireTalkLine(slot == 3 ? PipeBlocked : slot == 1 && talksDone == 1 ? MicrophoneOff : null);
                    if (!Talks(0, Words.Nearby, () => { InColourRoom(); TalkPlace(1, besideFire, "the place beside the fire's pipe"); }, Voice(1, PipeMouth.None, Nobody, Nobody))) break;
                    if (!Talks(1, Words.Nearby, () => TalkPlace(1, atFire, "the place at the fire's pipe"), Voice(1, PipeMouth.Fire, Nobody, new[] { 0, 2, 3 }, PipeMouth.In))) break;
                    done = true;
                    break;
                case "pipe-new-device":
                    // Client 1 stands at the fire's pipe with an open microphone, and somebody plugs a headset in. Unity ends the recording
                    // and says nothing: the screen must not go on promising an open microphone.
                    if (first && slot == 0) TalkPlace(1, atFire, "the place at the fire's pipe");
                    if (slot == 1 && stoneStage == 0 && Elapsed > 0.6)
                    {
                        stoneStage = 1;
                        voice.OpenTestMicrophone(); RequireTalkLine("Hold V to talk into the pipe.");
                        Require(AudioSettings.Reset(AudioSettings.GetConfiguration()), "Unity starts its sound again");
                    }
                    if (Elapsed < 1.4) return true;
                    if (slot == 1) { RequireTalkLine(MicrophoneOff); Require(voice.TestMicrophoneStatus.Contains("sound device"), "the panel says why: " + voice.TestMicrophoneStatus); }
                    done = true;
                    break;
                case "pipe-one-way":
                    // Two talk at once. What is said at Pipe in does not go back to the fire.
                    if (!Talks(0, Words.Nearby, () => { InColourRoom(); TalkPlace(1, atFire, "the place at the fire's pipe"); },
                        Voice(1, PipeMouth.Fire, Nobody, new[] { 0, 2, 3 }, PipeMouth.In), Voice(2, PipeMouth.None, new[] { 0, 3 }, Nobody))) break;
                    done = true;
                    break;
                case "pipe-range":
                {
                    // Decision 110: whoever is near enough to the opening hears it, in another voice sector too. The monster is too far away.
                    Vector3 other = new Vector3(-58.25f, 0.1f, 25.25f), tooFar = new Vector3(-57.75f, 0.1f, 27.75f), opening = PipeOpening(set, wall, PipeMouth.In);
                    if (talkPhase == 3)
                    {
                        float near = Vector2.Distance(new Vector2(other.x, other.z), new Vector2(opening.x, opening.z)), away = Vector2.Distance(new Vector2(tooFar.x, tooFar.z), new Vector2(opening.x, opening.z));
                        Require(near > 7 && near < 7.6f && away > 8.4f && away < 9, "the places are " + near + " and " + away + " m from Pipe in");
                        Require(voice.Profiles[ids[2]].Room != voice.Profiles[ids[3]].Room && voice.Profiles[ids[2]].Room != 0, "client 2 stands in another sector than the colour room: " + voice.Profiles[ids[2]].Room);
                    }
                    if (!Talks(0, Words.Nearby, () => { InColourRoom(); TalkPlace(2, other, "the place in the Ducts"); TalkPlace(0, tooFar, "the farther place in the Ducts"); TalkPlace(1, atFire, "the place at the fire's pipe"); },
                        Voice(1, PipeMouth.Fire, Nobody, new[] { 2, 3 }, PipeMouth.In))) break;
                    done = true;
                    break;
                }
                case "pipe-forged":
                    // A client that says its frame comes out of a pipe is not believed. A copy from the host is, but not one from before the
                    // listener's last voice state.
                    if (!Talks(0, Words.Forged, () => { InColourRoom(); TalkPlace(1, atFire, "the place at the fire's pipe"); }, Voice(1, PipeMouth.Fire, Nobody, Nobody))) break;
                    if (!Talks(1, Words.Copy, () => { }, Voice(0, PipeMouth.None, Nobody, new[] { 2 }, PipeMouth.In))) break;
                    if (!Talks(2, Words.LateCopy, () => { }, Voice(0, PipeMouth.None, Nobody, Nobody))) break;
                    done = true;
                    break;
                case "pipe-radio":
                    // This floor has no radio (decision 135): two survivors in one room hear each other by voice only. What a changed
                    // client sends by radio beside a pipe does not go into it either.
                    if (talkPhase == 3) Require(voice.Profiles[ids[2]].Room == voice.Profiles[ids[3]].Room && voice.Profiles[ids[2]].Room != 0 && !voice.HasRadio, "clients 2 and 3 are in one sector of a floor without a radio");
                    if (!Talks(0, Words.Radio, () => { InColourRoom(); TalkPlace(1, atFire, "the place at the fire's pipe"); },
                        Voice(2, PipeMouth.None, Nobody, Nobody), Voice(1, PipeMouth.Fire, Nobody, Nobody))) break;
                    if (!Talks(1, Words.Nearby, () => { }, Voice(2, PipeMouth.None, new[] { 0, 3 }, Nobody))) break;
                    done = true;
                    break;
                case "pipe-leave":
                {
                    // Client 1 walks along the wall away from the pipe in the middle of a sentence. They are still at it 1.2 m away and not
                    // any more 1.3 m away. From then on nothing comes out of the pipe, and client 3 hears them beside them all the time.
                    if (!TalkReady(() => { InColourRoom(); TalkPlace(1, atFire, "the place at the fire's pipe"); TalkPlace(3, Stand(set.Fire, -1.95f, 1), "the place left of the fire"); })) break;
                    float into = (float)(Time.realtimeSinceStartupAsDouble - talkAt);
                    var opening = PipeOpening(set, wall, PipeMouth.Fire); var feet = Player(1).transform.position;
                    float from = Vector2.Distance(new Vector2(feet.x, feet.z), new Vector2(opening.x, opening.z));
                    if (slot == 1)
                    {
                        if (into > 1 && into < 3) axes = new Vector2(-0.3f, 0);
                        if (into < 4 && TalkTurn()) voice.SendTestFrame(VoiceChannel.Proximity, pipePcm);
                    }
                    if (slot == 0 && talkPhase == 3)
                    {
                        if (from < 1.22f) Require(Player(1).AtPipe == PipeMouth.Fire, from + " m from the opening client 1 is not at the pipe any more");
                        if (from > 1.02f && from < 1.22f) pipeEdgeSeen = true;
                        if (from > 1.3f) Require(Player(1).AtPipe == PipeMouth.None, from + " m from the opening client 1 is still at the pipe");
                    }
                    bool colours = slot == 0 || slot == 2;
                    if (stoneStage == 0 && into > 0.95f) { stoneStage = 1; Require(colours ? HeardSince(1, VoiceChannel.Pipe) > 5 : HeardSince(1, VoiceChannel.Pipe) == 0, "client 1 at the pipe: " + HeardSince(1, VoiceChannel.Pipe) + " frames out of it"); }
                    if (stoneStage == 1 && into > 3) { stoneStage = 2; pipeLast = HeardSince(1, VoiceChannel.Pipe); pipeNearLast = HeardSince(1, VoiceChannel.Proximity); }
                    if (into < 4.6f) break;
                    if (talkPhase == 3)
                    {
                        Require(from > 1.6f && local.AtPipe == PipeMouth.None, "client 1 has walked " + from + " m away from the opening");
                        RequireTalkLine(null);
                        if (slot == 0) Require(pipeEdgeSeen, "client 1 was seen on the way out of the pipe's reach");
                        Require(HeardSince(1, VoiceChannel.Pipe) == pipeLast, "the voice goes on out of the pipe: " + pipeLast + " and then " + HeardSince(1, VoiceChannel.Pipe));
                        Require(slot == 3 ? HeardSince(1, VoiceChannel.Proximity) > pipeNearLast + 5 : HeardSince(1, VoiceChannel.Proximity) == 0, "client 1's nearby voice: " + pipeNearLast + " and then " + HeardSince(1, VoiceChannel.Proximity));
                    }
                    if (!TalkOver()) break;
                    done = true;
                    break;
                }
                case "pipe-watch":
                    // An eliminated friend and one who came back are at the colour room's pipes: only the monster between them hears client 2.
                    // They cannot talk into the fire's pipe either. Client 2 stays at a pipe until the round ends.
                    if (talksDone == 0 && talkPhase == 3) Require(Player(1).Life.Condition == SurvivorCondition.Eliminated && Player(3).RejoinedSpectator, "client 1 is eliminated and client 3 came back");
                    if (talkPhase == 3) RequireTalkLine(slot != 2 ? null : talksDone == 0 ? MicrophoneOff : PipeBlocked);
                    if (!Talks(0, Words.Nearby, () => { InColourRoom(); TalkPlace(1, atIn, "the place at Pipe in"); TalkPlace(2, atFire, "the place at the fire's pipe"); }, Voice(2, PipeMouth.Fire, Nobody, new[] { 0 }, PipeMouth.In))) break;
                    if (!Talks(1, Words.Nearby, () => { TalkPlace(1, atFire, "the place at the fire's pipe"); TalkPlace(3, atFire, "the place at the fire's pipe"); TalkPlace(2, atOut, "the place at Pipe out"); },
                        Voice(1, PipeMouth.None, Nobody, Nobody), Voice(3, PipeMouth.None, Nobody, Nobody))) break;
                    if (slot == 0) Require(Player(2).AtPipe == PipeMouth.Out, "client 2 stands at Pipe out when the round ends: " + Player(2).AtPipe);
                    done = true;
                    break;
                case "pipe-blocked":
                case "pipe-new-round":
                    // The stone wall's pipe is still in the wall: what is said into Pipe out comes out nowhere, not even at the dealt wall. A
                    // copy that comes before the board is dropped without an error. A new round begins like this again.
                    Require(board.Pipe == 0, "no pipe is out of a stone wall yet: " + board.Pipe);
                    // Client 3 talks alone in the colour room. A computer that does not know of the pipe drops such a frame in silence, so
                    // the host's own count has to say that it sent none.
                    if (!Talks(0, Words.Nearby, () => { TalkPlace(3, atOut, "the place at Pipe out"); TalkPlace(2, besideFire, "the place beside the fire's pipe"); TalkPlace(0, right, "the right place at the stone wall");
                            if (command == "pipe-new-round") TalkPlace(1, left, "the left place at the stone wall"); },
                        Voice(3, PipeMouth.Out, Nobody, Nobody))) break;
                    if (!Talks(1, Words.StoneCopy, () => { }, Voice(0, PipeMouth.None, Nobody, Nobody))) break;
                    done = true;
                    break;
                case "pipe-caught":
                {
                    // The monster catches client 1 in the middle of a sentence at the fire's pipe. Nothing comes out of it any more, although
                    // client 1 goes on talking in Holding.
                    if (!TalkReady(() => { InColourRoom(); TalkPlace(1, atFire, "the place at the fire's pipe"); TalkPlace(0, besideFire, "the place beside the fire's pipe"); })) break;
                    float into = (float)(Time.realtimeSinceStartupAsDouble - talkAt); bool colours = slot == 2 || slot == 3;
                    if (slot == 1 && into < 4 && TalkTurn()) voice.SendTestFrame(VoiceChannel.Proximity, pipePcm);
                    if (stoneStage == 0 && into > 1)
                    {
                        stoneStage = 1;
                        Require(colours ? HeardSince(1, VoiceChannel.Pipe) > 5 : HeardSince(1, VoiceChannel.Pipe) == 0, "client 1 at the pipe: " + HeardSince(1, VoiceChannel.Pipe) + " frames out of it");
                    }
                    if (slot == 0 && stoneStage == 1 && into > 1.4f)
                    {
                        stoneStage = 2; Require(Player(1).AtPipe == PipeMouth.Fire, "client 1 is at the pipe before the hit");
                        LookAt(local.PhysicalEye, Player(1).transform.position + Vector3.up * 1.2f, out float yaw, out float pitch); local.SendTestRawAttack(yaw, pitch, Run.Stamp);
                    }
                    if (pipeLast < 0 && into > 2.4f) pipeLast = HeardSince(1, VoiceChannel.Pipe);
                    if (into < 4.6f) break;
                    if (talkPhase == 3)
                    {
                        Require(Player(1).Life.Condition == SurvivorCondition.Imprisoned && local.AtPipe == (slot == 3 ? PipeMouth.Out : PipeMouth.None), "client 1 is caught: " + Player(1).Life.Condition + ", and this player is at " + local.AtPipe);
                        if (slot == 0) Require(Player(1).AtPipe == PipeMouth.None, "a caught survivor is at no pipe: " + Player(1).AtPipe);
                        Require(HeardSince(1, VoiceChannel.Pipe) == pipeLast, "a caught survivor goes on talking out of the pipe: " + pipeLast + " and then " + HeardSince(1, VoiceChannel.Pipe));
                    }
                    if (!TalkOver()) break;
                    done = true;
                    break;
                }
                case "pipe-stone":
                    // Now it is out. The survivor and the monster at the stone wall hear client 3 out of it, and client 2 beside client 3 hears
                    // only client 3. What is said at the stone wall does not go back.
                    Require(board.Pipe == deal.Place + 1, "the pipe is out of the dealt wall: " + board.Pipe);
                    if (talkPhase == 3) RequireTalkLine(slot == 3 || slot == 1 && talksDone == 2 ? MicrophoneOff : null);
                    if (!Talks(0, Words.Nearby, () => { InColourRoom(); TalkPlace(0, right, "the right place at the stone wall"); TalkPlace(1, left, "the left place at the stone wall"); },
                        Voice(3, PipeMouth.Out, new[] { 2 }, new[] { 0, 1 }, PipeMouth.Stone))) break;
                    if (!Talks(1, Words.Nearby, () => { TalkPlace(0, left, "the left place at the stone wall"); TalkPlace(1, Stand(wall, StoneSet.PipeX, 1), "the place at the stone wall's pipe"); },
                        Voice(3, PipeMouth.Out, new[] { 2 }, new[] { 0, 1 }, PipeMouth.Stone), Voice(1, PipeMouth.None, new[] { 0 }, Nobody))) break;
                    // Two survivors 1.8 m apart in the colour room: one listens at Pipe in while the other talks into Pipe out.
                    if (!Talks(2, Words.Nearby, () => TalkPlace(1, atFire, "the place at the fire's pipe"),
                        Voice(1, PipeMouth.Fire, Nobody, new[] { 2, 3 }, PipeMouth.In), Voice(3, PipeMouth.Out, new[] { 2 }, new[] { 0 }, PipeMouth.Stone))) break;
                    done = true;
                    break;
                case "pipe-host-talks":
                {
                    // Another round, in which a client is the monster: the host as a survivor talks into the fire's pipe.
                    int monster = Array.FindIndex(ids, id => Run.AssignedRole(id) == VoiceRole.Monster);
                    Require(monster > 0, "a client is the monster: " + monster);
                    int beside = monster % 3 + 1, away = beside % 3 + 1;
                    if (!Talks(0, Words.Nearby, () =>
                        {
                            TalkPlace(0, atFire, "the place at the fire's pipe"); TalkPlace(beside, besideFire, "the place beside the fire's pipe");
                            TalkPlace(monster, atIn, "the place at Pipe in"); TalkPlace(away, atOut, "the place at Pipe out");
                        }, Voice(0, PipeMouth.Fire, new[] { beside }, new[] { monster, away }, PipeMouth.In))) break;
                    done = true;
                    break;
                }
                case "knock-rings":
                {
                    // Client 1 knocks on the fire's pipe. It rings there, and out of Pipe in for whoever is near enough, in another sector too;
                    // the monster is 8.6 m away. E stays down while client 1 turns to the gate behind them: that press was the knock's, and
                    // the gate stays down. With a new press it goes up, and the hands at it do not knock.
                    var gates = Run.GateSet; int gate = -1;
                    for (int i = 0; i < gates.Count; i++)
                        if (!gates.Gates[i].Locked && (gate < 0 || gates.Opening(i).SqrDistance(atFire) < gates.Opening(gate).SqrDistance(atFire))) gate = i;
                    Require(gates.Opening(gate).SqrDistance(atFire) < 1.5f, "a gate stands beside the place at the fire's pipe: " + gates.Gates[gate].Name);
                    var bars = gates.Opening(gate).center;
                    if (!Knocked(0, () =>
                        {
                            TalkPlace(1, atFire, "the place at the fire's pipe"); TalkPlace(2, atIn, "the place at Pipe in");
                            TalkPlace(3, new Vector3(-58.25f, 0.1f, 25.25f), "the place in the Ducts"); TalkPlace(0, new Vector3(-57.75f, 0.1f, 27.75f), "the farther place in the Ducts");
                        }, since =>
                        {
                            // Without the test key L the host's window says nothing of a knock: the host may be the monster.
                            if (slot == 0) Require(!Run.HostJumpHelp.Contains("knock"), "the host reads " + Run.HostJumpHelp);
                            if (slot != 1) return;
                            face = since < 0.9f ? fireMouth : bars;
                            if (since > 0.25f && since < 0.4f) RequireKnockLine(KnockLine);
                            if (since > 0.35f && since < 1.9f) local.HoldTestStone(StoneAct.None);     // E is down
                            PressKnock(since, 0.4f);
                            if (since > 0.95f && since < 1.9f) local.HoldTestGate(gate);
                            if (since > 1.3f) Require(local.TestGateHold.Gate < 0 && Run.GateLift(gate) == 0, "the press that knocked lifts the gate too");
                        }, Rings(PipeMouth.Fire, 1, 1), Rings(PipeMouth.In, 1, 2, 3))) break;
                    if (!Knocked(1, () => { }, since =>
                        {
                            if (slot != 1) return;
                            face = bars;
                            if (since > 0.2f && since < 1.4f) local.HoldTestGate(gate);
                            if (since > 0.8f && since < 1.4f) Require(local.TestGateHold.Gate == gate, "a new press takes the gate " + gates.Gates[gate].Name + ": " + local.TestGateHold.Gate);
                            SendKnock(0, since, 1, PipeMouth.Fire, fireMouth);
                        })) break;
                    if (Run.GateLift(gate) > 0) break;       // it has fallen when the next step begins
                    done = true;
                    break;
                }
                case "knock-cannot":
                    // What a changed client may send: from two metres beside the pipe, for an end across the map, for ends that are none, and
                    // with a look away from it. Nothing rings. Ten knocks in one moment are two.
                    if (!Knocked(0, () => { InColourRoom(); TalkPlace(1, besideFire, "the place beside the fire's pipe"); }, since =>
                        {
                            if (slot != 1) return;
                            face = fireMouth;
                            SendKnock(0, since, 0.2f, PipeMouth.Fire, fireMouth); SendKnock(1, since, 0.6f, PipeMouth.In, inMouth);
                            SendKnock(2, since, 1, PipeMouth.None, fireMouth); SendKnock(3, since, 1.4f, (PipeMouth)9, fireMouth);
                        })) break;
                    if (!Knocked(1, () => TalkPlace(1, atFire, "the place at the fire's pipe"), since =>
                        {
                            if (slot != 1) return;
                            SendKnock(0, since, 0.2f, PipeMouth.Fire, fireMouth, 90); SendKnock(1, since, 0.6f, PipeMouth.In, fireMouth); SendKnock(2, since, 1, PipeMouth.Stone, fireMouth);
                        })) break;
                    if (!Knocked(2, () => { }, since => { if (slot == 1) for (int i = 0; i < 10; i++) SendKnock(i, since, 0.4f, PipeMouth.Fire, fireMouth); },
                        Rings(PipeMouth.Fire, 2, 1), Rings(PipeMouth.In, 2, 0, 2, 3))) break;
                    done = true;
                    break;
                case "knock-monster":
                    // The monster can knock, to fool or to frighten who listens at the other end (decision 135).
                    if (!Knocked(0, () => { InColourRoom(); TalkPlace(0, atIn, "the place at Pipe in"); TalkPlace(2, besideIn, "the place beside Pipe in"); TalkPlace(1, atFire, "the place at the fire's pipe"); }, since =>
                        {
                            if (slot != 0) return;
                            face = inMouth;
                            if (since > 0.25f && since < 0.4f) RequireKnockLine(KnockLine + VoicesLine);
                            PressKnock(since, 0.4f);
                        }, Rings(PipeMouth.In, 1, 0, 2, 3), Rings(PipeMouth.Fire, 1, 1))) break;
                    done = true;
                    break;
                case "knock-blocked":
                    // The stone wall's pipe is still in the wall: a knock on Pipe out rings there and nowhere else. The monster at the dealt wall
                    // knocks where the pipe will come out, and the host sends client 1 a ring from there that comes before the board: nothing.
                    Require(board.Pipe == 0, "no pipe is out of a stone wall yet: " + board.Pipe);
                    if (!Knocked(0, () => { TalkPlace(3, atOut, "the place at Pipe out"); TalkPlace(2, besideFire, "the place beside the fire's pipe"); TalkPlace(0, right, "the right place at the stone wall"); }, since =>
                        {
                            if (slot != 3) return;
                            face = outMouth;
                            PressKnock(since, 0.4f);
                        }, Rings(PipeMouth.Out, 1, 3))) break;
                    if (!Knocked(1, () => { }, since =>
                        {
                            if (slot != 0) return;
                            face = stoneMouth;
                            if (since > 0.3f && knockStage == 0) Require(local.TestStoneLine == null, "the monster reads \"" + local.TestStoneLine + "\" where a pipe is still in the wall");
                            SendKnock(0, since, 0.4f, PipeMouth.Stone, stoneMouth);
                            if (knockStage == 1 && since > 0.8f) { knockStage = 2; Player(1).RingOnServer(PipeMouth.Stone); }
                        })) break;
                    done = true;
                    break;
                case "knock-stone":
                    // Now it is out. A knock on Pipe out rings at the stone wall, for the survivor and the monster there; one at the stone wall
                    // rings in the colour room.
                    Require(board.Pipe == deal.Place + 1, "the pipe is out of the dealt wall: " + board.Pipe);
                    if (!Knocked(0, () =>
                        {
                            TalkPlace(3, atOut, "the place at Pipe out"); TalkPlace(2, atIn, "the place at Pipe in");
                            TalkPlace(0, left, "the left place at the stone wall"); TalkPlace(1, atStone, "the place at the stone wall's pipe");
                        }, since => { if (slot == 3) { face = outMouth; PressKnock(since, 0.4f); } }, Rings(PipeMouth.Out, 1, 2, 3), Rings(PipeMouth.Stone, 1, 0, 1))) break;
                    if (!Knocked(1, () => { }, since =>
                        {
                            if (slot != 1) return;
                            face = stoneMouth;
                            if (since > 0.25f && since < 0.4f) RequireKnockLine(KnockLine + VoicesLine);
                            PressKnock(since, 0.4f);
                        }, Rings(PipeMouth.Out, 1, 2, 3), Rings(PipeMouth.Stone, 1, 0, 1))) break;
                    done = true;
                    break;
                case "knock-carrier":
                    // Client 2 knocks at the stone wall with the rolled sheet in the hands and keeps E down while the look goes on to the stones:
                    // the sheet stays in the hands.
                    if (!Knocked(0, () => { TalkPlace(2, atStone, "the place at the stone wall's pipe"); TalkPlace(1, atOut, "the place at Pipe out"); }, since =>
                        {
                            if (slot != 2) return;
                            face = since < 0.9f ? stoneMouth : wall.TransformPoint(0.3f, 1.2f, 0);
                            if (since > 0.35f && since < 0.9f) local.HoldTestStone(StoneAct.None);
                            PressKnock(since, 0.4f);
                            if (since > 0.9f && since < 2.1f) local.HoldTestStone(StoneAct.LayDown);
                            if (since > 1.4f) Require(local.TestStoneHold.Act == StoneAct.None, "the press that knocked lays the sheet down too");
                        }, Rings(PipeMouth.Stone, 1, 2), Rings(PipeMouth.Out, 1, 1))) break;
                    Require(board.Sheet == SheetState.Away && board.SheetCarrier == ids[2], "the carrier still has the sheet: " + board.Sheet + ", " + board.SheetCarrier);
                    done = true;
                    break;
                case "knock-prisoner":
                    // A prisoner knocks on nothing, also when they stand at a pipe. They hear a free friend's knock there.
                    if (talkPhase == 3 && talksDone < 2) Require(Player(1).Life.Condition == SurvivorCondition.Imprisoned && Player(2).Life.IsFree, "client 1 is a prisoner and client 2 is free");
                    if (!Knocked(0, () => TalkPlace(1, atFire, "the place at the fire's pipe"), since =>
                        {
                            if (slot != 1) return;
                            face = fireMouth;
                            if (since > 0.25f) RequireKnockLine(null);
                            if (since > 0.4f && knockStage == 0) local.PressTestKnock();
                            SendKnock(0, since, 0.5f, PipeMouth.Fire, fireMouth);
                        })) break;
                    if (!Knocked(1, () => { TalkPlace(1, besideFire, "the place beside the fire's pipe"); TalkPlace(2, atFire, "the place at the fire's pipe"); }, since =>
                        { if (slot == 2) { face = fireMouth; PressKnock(since, 0.4f); } }, Rings(PipeMouth.Fire, 1, 1, 2))) break;
                    if (slot == 0) Player(1).ResetForRunOnServer(Run.HoldingPosition(ids[1]));
                    done = true;
                    break;
                case "knock-watch":
                    // An eliminated friend and one who came back watch: they hear no ring and knock on nothing. The monster between them hears it.
                    if (talkPhase == 3) Require(Player(1).Life.Condition == SurvivorCondition.Eliminated && Player(3).RejoinedSpectator, "client 1 is eliminated and client 3 came back");
                    if (!Knocked(0, () => { InColourRoom(); TalkPlace(1, atIn, "the place at Pipe in"); TalkPlace(2, atFire, "the place at the fire's pipe"); }, since =>
                        {
                            if (slot == 2) { face = fireMouth; PressKnock(since, 0.4f); }
                            if (slot == 1) SendKnock(0, since, 0.9f, PipeMouth.In, inMouth);
                            if (slot == 3) SendKnock(0, since, 0.9f, PipeMouth.Out, outMouth);
                        }, Rings(PipeMouth.Fire, 1, 2), Rings(PipeMouth.In, 1, 0))) break;
                    done = true;
                    break;
                case "pipe-friend":
                {
                    // The host's test key L (RoomHostJump.cs): the host and the first free friend stand at the two ends of a pipe and look at them.
                    // Each press goes on to the next end. The others stay where they are. Every computer looks in the middle of the time
                    // between two presses, because the windows are a little apart.
                    const float each = 1.4f; const int presses = 5;       // and then a knock
                    int friend = 1; for (int i = 2; i < 4; i++) if (ids[i] < ids[friend]) friend = i;
                    Vector3 Before(PipeMouth end) => end == PipeMouth.Fire ? atFire : end == PipeMouth.In ? Stand(set.Colours, -0.89f, 1) : end == PipeMouth.Out ? Stand(set.Colours, 0.89f, 1) : atStone;
                    float Off(PipeMouth end) => Vector3.Angle(PipeOpening(set, wall, end) - local.PhysicalEye, Quaternion.Euler(local.TestLook.x, local.TestLook.y, 0) * Vector3.forward);
                    if (first) { knockPressed = false; for (int i = 0; i < 4; i++) jumpOthers[i] = Player(i).transform.position; }
                    float into = (float)Elapsed - 0.5f;
                    if (into < 0) return true;           // no test input in this step: it would turn the view back
                    int press = (int)(into / each);
                    if (press < presses && talkPhase == press)
                    {
                        talkPhase++;
                        if (slot == 0) Require(Run.TryHostPipe(), "press " + (press + 1) + ": the host brings a friend");
                        else if (press == 0) Require(!Run.TryHostPipe(), "only the host brings a friend");
                    }
                    if (press < presses && stoneStage == press && into - press * each > 0.9f)
                    {
                        stoneStage++;
                        string what = "press " + (press + 1) + ": ";
                        var end = (PipeMouth)(press % 4 + 1); var other = StoneSet.OtherEnd(end); var own = slot == 0 ? end : other;
                        Require(FlatTo(Player(0).transform.position, Before(end)) < 0.3f && FlatTo(Player(friend).transform.position, Before(other)) < 0.3f,
                            what + "the host stands at " + Player(0).transform.position + ", the friend at " + Player(friend).transform.position);
                        for (int i = 1; i < 4; i++)
                            if (i != friend) Require(FlatTo(Player(i).transform.position, jumpOthers[i]) < 0.05f, what + "player " + i + " stays");
                        // The stone wall's place is a secret of the host: a friend's own computer cannot turn to a pipe that is not out.
                        if (slot == 0 || slot == friend && (own != PipeMouth.Stone || board.Pipe > 0))
                            Require(Off(own) < 12, what + "this computer's player looks " + Off(own) + " degrees beside the end " + own);
                        if (slot == 0)
                            Require(Run.HostJumpHelp.Contains("Player " + ids[friend] + ": ") && Run.HostJumpHelp.Contains("still in the wall") == (end >= PipeMouth.Out && board.Pipe == 0),
                                what + "the host reads " + Run.HostJumpHelp);
                    }
                    // The host stands at the fire's pipe again and knocks: the window says who heard it. All the lines have room in a low window.
                    if (slot == 0) PressKnock(into, presses * each);
                    if (slot == 0 && talkPhase > 0) Require(Run.HostJumpHelp.Split('\n').Length <= 3, "the host's lines: " + Run.HostJumpHelp);
                    if (into < presses * each + 0.8f) return true;
                    Require(stoneStage == presses, "every press was looked at: " + stoneStage);
                    if (slot == 0) Require(Run.HostJumpHelp.Contains("Last knock heard at the fire: you") && Run.HostJumpHelp.Substring(Run.HostJumpHelp.IndexOf("left pipe: ", StringComparison.Ordinal)).Contains("Player " + ids[friend]), "the host reads " + Run.HostJumpHelp);
                    // P brings the answer back in the place of L's lines. It stays until the round ends: the next floor-start looks.
                    if (slot == 0)
                    {
                        Run.SwitchHostAnswer();
                        Require(Run.HostJumpHelp.StartsWith("Answer: ", StringComparison.Ordinal) && !Run.HostJumpHelp.Contains("Last knock"), "P shows the answer in the place of L's lines: " + Run.HostJumpHelp);
                    }
                    done = true;
                    break;
                }
                case "knock-client-monster":
                {
                    // Another round, in which a client is the monster: its press goes to the host and back.
                    int monster = Array.FindIndex(ids, id => Run.AssignedRole(id) == VoiceRole.Monster);
                    Require(monster > 0, "a client is the monster: " + monster);
                    int beside = monster % 3 + 1, away = beside % 3 + 1;
                    if (!Knocked(0, () =>
                        {
                            TalkPlace(0, atFire, "the place at the fire's pipe"); TalkPlace(beside, besideFire, "the place beside the fire's pipe");
                            TalkPlace(monster, atIn, "the place at Pipe in"); TalkPlace(away, atOut, "the place at Pipe out");
                        }, since =>
                        {
                            if (slot != monster) return;
                            face = inMouth;
                            if (since > 0.25f && since < 0.4f) RequireKnockLine(KnockLine + VoicesLine);
                            PressKnock(since, 0.4f);
                        }, Rings(PipeMouth.In, 1, monster, away), Rings(PipeMouth.Fire, 1, 0, beside))) break;
                    done = true;
                    break;
                }
                default:
                    Require(false, "unknown pipe step " + command);
                    break;
            }
            if (face.HasValue && !local.RejoinedSpectator && local.Life.Condition != SurvivorCondition.Eliminated)
            {
                LookAt(local.PhysicalEye, face.Value, out float yaw, out float pitch);
                local.SubmitTestInput(axes, yaw, pitch);
            }
            else if (local.Life.IsFree && !local.RejoinedSpectator)
            {
                // Everyone looks at the wall of the room they stand in.
                Vector3 here = local.transform.position; Transform faced = set.Fire;
                foreach (var candidate in new[] { set.Colours, wall }) if (Vector3.Distance(here, candidate.position) < Vector3.Distance(here, faced.position)) faced = candidate;
                local.SubmitTestInput(axes, faced.eulerAngles.y);
            }
            if (done) Ack();
            return true;
        }
#endif
    }
}

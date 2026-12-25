using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // The right hand before the eyes, frame by frame (decision 138): the game's own views play a change, a take, a use and the fire at 120 pictures a
    // second. No picture has two right hands, and nothing jumps. A check of the room build, without graphics.
    public static partial class NewFloorOneAssets
    {
        private const float HandFrame = 1 / 120f, HalfPicture = 0.7673f;       // the tangent of half of 75 degrees

        [MenuItem("BackroomsPvP/Checks/Run Hand Frame Checks")]
        public static void HandFrames()
        {
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath, OpenSceneMode.Single);
            CheckHandFrames();
        }

        public static void CheckHandFrames()
        {
            var floor = Object.FindAnyObjectByType<RoomTestRun>().Session.Rooms.NewFloorLayout;
            bool silent = ChaseSounds.Silent; ChaseSounds.Silent = true; floor.Preview(true);
            var wrong = new List<string>(); int frames = 0;
            try
            {
                foreach (var thing in HandThings)
                {
                    using (var stage = new HandStage(floor, wrong)) { ChangeInHand(stage, thing); frames += stage.Frames; }
                    foreach (bool full in new[] { false, true })
                        foreach (float turned in new[] { -1, 0.05f, 0.12f, 0.17f, 0.2f, 0.24f, 0.3f })
                            using (var stage = new HandStage(floor, wrong)) { TakeFromFloor(stage, thing, full, turned); frames += stage.Frames; }
                }
                using (var stage = new HandStage(floor, wrong)) { DrinkThenLock(stage); frames += stage.Frames; }
                using (var stage = new HandStage(floor, wrong)) { LockThenGun(stage); frames += stage.Frames; }
                using (var stage = new HandStage(floor, wrong)) { AwayFromFire(stage); frames += stage.Frames; }
                foreach (var use in new[] { FindKind.Drink, FindKind.None }) using (var stage = new HandStage(floor, wrong)) { OtherEyes(stage, use); frames += stage.Frames; }
                foreach (bool front in new[] { false, true }) using (var stage = new HandStage(floor, wrong)) { LetGoOfWedge(stage, front); frames += stage.Frames; }
            }
            finally { floor.Preview(false); ChaseSounds.Silent = silent; }
            if (wrong.Count > 0) throw new InvalidOperationException("[BPVP-HAND-FRAMES] FAIL: " + string.Join("; ", wrong));
            Debug.Log("[BPVP-HAND-FRAMES] PASS frames=" + frames);
        }

        private static readonly (string Name, int Find, StoneThing Thing)[] HandThings =
        {
            ("the can", FirstFind(FindKind.Drink), StoneThing.None), ("the bandage", FirstFind(FindKind.Bandage), StoneThing.None), ("the wedge", FirstFind(FindKind.Wedge), StoneThing.None),
            ("the stun gun", FirstFind(FindKind.StunGun), StoneThing.None), ("the sheet", -1, StoneThing.Sheet), ("the exit key", -1, StoneThing.ExitKey), ("a paper", -1, StoneThing.Paper),
        };

        private sealed class HandStage : IDisposable
        {
            public const ulong Own = 7;
            private readonly JourneyFloorLayout floor; private readonly StoneRoomsView rooms; private readonly GateView gates; private readonly FindView finds; private readonly HandPicture picture;
            private readonly List<string> wrong; private readonly Transform[] hands; private double now = 100;
            public HandPicture.Boards Boards; public StoneEyes Eyes; public byte Wants; public (int Gate, GateAction Action, float Seconds) Hands = (-1, GateAction.None, 0); public FindInHands Use;
            public int Frames { get; private set; }

            public HandStage(JourneyFloorLayout floor, List<string> wrong)
            {
                this.floor = floor; this.wrong = wrong;
                rooms = new StoneRoomsView(floor.Stones); gates = new GateView(floor.Gates, floor.Stones); finds = new FindView(floor.Finds, floor.Stones, floor.Gates); picture = new HandPicture(rooms);
                var fists = floor.Stones.Fist.parent; hands = new[] { floor.Stones.Hand, fists.Find("Find hand"), fists.Find("Key hand") };
                Eyes = new StoneEyes { Client = Own, View = new Pose(floor.transform.TransformPoint(20, 1.65f, 74), Quaternion.LookRotation(Vector3.right)) };
                Boards.Finds.Active = Boards.Keys.Active = true;
                Boards.Stones = new StoneBoard { Active = true, Doer = StoneBoard.Nobody, SheetCarrier = StoneBoard.Nobody, KeyCarrier = StoneBoard.Nobody, GlassesCarrier = StoneBoard.Nobody };
                for (int key = 0; key < GateRules.Keys; key++) Boards.Keys[key] = new GateKey { Carrier = StoneBoard.Nobody, At = Far };
                for (int find = 0; find < FindRules.Total; find++) Boards.Finds[find] = new Find { State = FindState.Floor, At = Far };
            }
            private static readonly Vector3 Far = new Vector3(0, -40, 0);

            // A thing at the own body, or on the floor at a place.
            public void Carry(int find, StoneThing thing) => Set(find, thing, true, default);
            public void Lay(int find, StoneThing thing, Vector3 at) => Set(find, thing, false, at);
            private void Set(int find, StoneThing thing, bool own, Vector3 at)
            {
                ulong who = own ? Own : StoneBoard.Nobody;
                if (find >= 0) Boards.Finds[find] = own ? new Find { State = FindState.Belt, Carrier = Own, Loop = (byte)(FindRules.KindOf(find) == FindKind.Drink ? 0 : 1) } : new Find { State = FindState.Floor, At = at };
                if (thing == StoneThing.Sheet) { Boards.Stones.SheetCarrier = who; Boards.Stones.SheetAt = at; }
                else if (thing == StoneThing.ExitKey) { Boards.Stones.Pipe = 1; Boards.Stones.KeyOut = true; Boards.Stones.KeyCarrier = who; Boards.Stones.KeyAt = at; }
                else if (thing == StoneThing.Paper) Boards.Stones.Papers[2] = own ? new StonePaper { Place = PaperPlace.Hand, Carrier = Own } : new StonePaper { Place = PaperPlace.Floor, At = at };
            }

            public Transform Piece(int find, StoneThing thing) => find >= 0 ? floor.Finds.transform.Find("Find " + find) : thing == StoneThing.Sheet ? floor.Stones.Sheet.Find("Roll") :
                thing == StoneThing.Paper ? floor.Stones.Fire.Find("Paper 2") : floor.Stones.Places[0].Find("Exit key");
            public Transform StoneHand => floor.Stones.Hand;
            public FloorGateSet Gates => floor.Gates;

            // Every frame of these seconds. each: what else has to be true in it.
            public void Run(string what, float seconds, Action each = null)
            {
                for (float t = 0; t < seconds; t += HandFrame)
                {
                    now += HandFrame; Frames++;
                    if (Use.Kind != FindKind.None) Use.Seconds += HandFrame;
                    if (Hands.Action != GateAction.None) Hands.Seconds += HandFrame;
                    picture.Show(gates, finds, Boards, now, HandFrame, Eyes, Eyes.Client == Own, Wants, Eyes.Client == Own ? Hands : (-1, GateAction.None, 0), who => who == Own ? Use : default, _ => null, who => who == Own ? Wants : HandRules.Empty);
                    int shown = hands.Count(hand => hand.gameObject.activeInHierarchy);
                    Check(shown <= 1, what + ": the picture has " + shown + " right hands");
                    each?.Invoke();
                }
            }

            private readonly HashSet<string> said = new HashSet<string>();
            public void Check(bool value, string name)
            {
                string kind = name.Split('~')[0];
                if (!value && said.Add(kind)) wrong.Add(name.Replace("~", "") + " (after " + (now - 100).ToString("0.00") + " s)");
            }

            // How high in the picture the piece's highest point is: -1 is the lower edge, 0 the middle. Out of the picture counts as the lower edge.
            public float High(Transform piece)
            {
                float high = -1; if (!piece.gameObject.activeInHierarchy) return high;
                foreach (var mesh in piece.GetComponentsInChildren<MeshFilter>())
                    foreach (var point in mesh.sharedMesh.vertices)
                    {
                        var at = Quaternion.Inverse(Eyes.View.rotation) * (mesh.transform.TransformPoint(point) - Eyes.View.position);
                        if (at.z > 0.02f) high = Mathf.Max(high, at.y / (at.z * HalfPicture));
                    }
                return high;
            }

            public void Dispose() { finds.Dispose(); gates.Dispose(); rooms.Dispose(); }
        }

        private static byte InHand(int find) => find >= 0 ? HandRules.Of(find) : HandRules.Puzzle;
        private static int Another(int find) => FirstFind(find >= 0 && FindRules.KindOf(find) == FindKind.Drink ? FindKind.Bandage : FindKind.Drink);

        // Down with one thing, up with the other, and back. Each goes out of the picture downwards, and comes in from there.
        private static void ChangeInHand(HandStage stage, (string Name, int Find, StoneThing Thing) thing)
        {
            var piece = stage.Piece(thing.Find, thing.Thing); int other = Another(thing.Find);
            stage.Carry(thing.Find, thing.Thing); stage.Carry(other, StoneThing.None); stage.Wants = InHand(thing.Find);
            stage.Run(thing.Name + " comes up", 1);
            float rest = stage.High(piece), last = rest;
            stage.Check(rest > -0.8f && rest < 0, thing.Name + " in the hand shows up to ~" + rest);
            void Follow(string what)
            {
                float high = stage.High(piece);
                stage.Check(high <= rest + 0.02f, what + " shows higher than in the hand: ~" + high + ", not " + rest);
                stage.Check(Mathf.Abs(high - last) <= 0.2f, what + " jumps in the picture: ~from " + last + " to " + high);
                last = high;
            }
            stage.Wants = HandRules.Of(other); stage.Run(thing.Name + " goes down", 0.8f, () => Follow(thing.Name + " that goes down"));
            stage.Check(!piece.gameObject.activeInHierarchy, thing.Name + " still shows after it went down");
            stage.Wants = InHand(thing.Find); stage.Run(thing.Name + " comes back", 0.8f, () => Follow(thing.Name + " that comes up"));
            stage.Check(Mathf.Abs(last - rest) < 0.02f, thing.Name + " came back up to ~" + last + ", not " + rest);
        }

        // From the floor into the hand: with an empty hand, or with another thing in it. It glides there, and it never vanishes on the way, also when the
        // wheel turns to the other thing so many seconds after the take.
        private static void TakeFromFloor(HandStage stage, (string Name, int Find, StoneThing Thing) thing, bool full, float turned)
        {
            var piece = stage.Piece(thing.Find, thing.Thing); int other = Another(thing.Find);
            string what = thing.Name + (full ? " for a full hand" : " for an empty hand") + (turned < 0 ? "" : ", the wheel turned after " + turned + " s");
            var eye = stage.Eyes.View; var at = eye.position + eye.rotation * new Vector3(0.1f, 0, 1.1f); at.y = eye.position.y - 1.62f;
            stage.Eyes.View = new Pose(eye.position, Quaternion.LookRotation(at + eye.rotation * new Vector3(-0.1f, 0.2f, 0) - eye.position));
            if (full || turned >= 0) stage.Carry(other, StoneThing.None);
            if (full) stage.Wants = HandRules.Of(other);
            stage.Lay(thing.Find, thing.Thing, at); stage.Run(what + ", on the floor", 0.6f);
            stage.Check(piece.gameObject.activeInHierarchy, what + " lies on the floor and does not show");
            var last = piece.position; bool shown = true; float high = stage.High(piece);
            void Follow()
            {
                bool shows = piece.gameObject.activeInHierarchy;
                stage.Check(!shown || shows || high <= -0.98f, what + " vanishes ~at " + high);
                if (shows && shown) stage.Check(Vector3.Distance(piece.position, last) <= 0.14f, what + " jumps ~" + Vector3.Distance(piece.position, last) + " m");
                shown = shows; last = piece.position; high = stage.High(piece);
            }
            stage.Carry(thing.Find, thing.Thing); stage.Wants = InHand(thing.Find); stage.Run(what, turned < 0 ? 1 : turned, Follow);
            if (turned < 0) { stage.Check(shown, what + " is not in the hand"); return; }
            stage.Wants = HandRules.Of(other); stage.Run(what, 1, Follow);
            stage.Check(!shown && stage.High(stage.Piece(other, StoneThing.None)) > -0.8f, what + ": the other thing is not in the hand");
        }

        // The picture jumps to a friend's eyes in the middle of a drink or of a key's turn: the friend's hand is up with its thing in the first picture.
        private static void OtherEyes(HandStage stage, FindKind use)
        {
            const int gate = 20; int can = FirstFind(FindKind.Drink), gun = FirstFind(FindKind.StunGun);
            string what = use == FindKind.None ? "a friend's gun after the own key" : "a friend's gun after the own drink";
            stage.Boards.Gates = stage.Boards.Gates.With(gate, new GateMotion { Locked = true }); stage.Boards.Keys[0] = new GateKey { Carrier = HandStage.Own, Lock = gate + 1 };
            stage.Carry(can, StoneThing.None); stage.Boards.Finds[gun] = new Find { State = FindState.Belt, Carrier = HandStage.Own + 1, Loop = 1 };
            stage.Wants = HandRules.Of(can); stage.Run(what, 0.6f);
            if (use == FindKind.None) { stage.Hands = (gate, GateAction.Unlock, 0); stage.Wants = HandRules.Empty; } else stage.Use = new FindInHands { Kind = use, Find = can, For = HandStage.Own };
            stage.Run(what, 0.8f);
            stage.Eyes.Client = HandStage.Own + 1; stage.Wants = HandRules.Of(gun);
            float first = -1; bool seen = false; stage.Run(what, 1, () => { if (!seen) first = stage.High(stage.Piece(gun, StoneThing.None)); seen = true; });
            float rest = stage.High(stage.Piece(gun, StoneThing.None));
            stage.Check(rest > -0.8f && Mathf.Abs(first - rest) < 0.02f, what + " shows up to ~" + first + " in the first picture, not " + rest);
        }

        // E is let go when the wedge is nearly out: it slides back into the rail and does not jump.
        private static void LetGoOfWedge(HandStage stage, bool front)
        {
            const int gate = 0; int wedge = FirstFind(FindKind.Wedge); var piece = stage.Piece(wedge, StoneThing.None); string what = "a wedge that is let go, front " + front;
            var place = stage.Gates.WedgeAt(gate); var away = stage.Gates.Gates[gate].Bars.parent.forward * (front ? 0.9f : -0.9f);
            stage.Eyes.View = new Pose(place + away + Vector3.up * 0.4f, Quaternion.LookRotation(-away - Vector3.up * 0.4f));
            stage.Boards.Finds[wedge] = new Find { State = FindState.Gate, Gate = gate, Front = true }; stage.Run(what, 0.3f);
            var home = piece.position; stage.Hands = (gate, GateAction.WedgeOut, 0); stage.Run(what, 0.9f);
            stage.Check(Vector3.Distance(piece.position, home) > 0.1f, what + ": it came out only ~" + Vector3.Distance(piece.position, home) + " m");
            var last = piece.position; stage.Hands = (-1, GateAction.None, 0);
            stage.Run(what, 0.8f, () => { stage.Check(Vector3.Distance(piece.position, last) <= 0.02f, what + " jumps ~" + Vector3.Distance(piece.position, last) + " m"); last = piece.position; });
            stage.Check(Vector3.Distance(piece.position, home) < 0.002f, what + " is not back in the rail: ~" + Vector3.Distance(piece.position, home) + " m");
        }

        // A key turns in a lock right after a drink: the hand with the empty can goes down first.
        private static void DrinkThenLock(HandStage stage)
        {
            const int gate = 20; int can = FirstFind(FindKind.Drink);
            stage.Boards.Gates = stage.Boards.Gates.With(gate, new GateMotion { Locked = true }); stage.Boards.Keys[0] = new GateKey { Carrier = HandStage.Own, Lock = gate + 1 };
            stage.Carry(can, StoneThing.None); stage.Wants = HandRules.Of(can); stage.Run("before a drink", 0.6f);
            stage.Use = new FindInHands { Kind = FindKind.Drink, Find = can, For = HandStage.Own }; stage.Run("a drink", 1.5f);
            stage.Use = default; stage.Boards.Finds[can] = new Find { State = FindState.Gone }; stage.Wants = HandRules.Empty;
            stage.Hands = (gate, GateAction.Unlock, 0); stage.Run("a key after a drink", 1);
        }

        // The stun gun comes up right after a key: the key's hand goes down first.
        private static void LockThenGun(HandStage stage)
        {
            const int gate = 20; int gun = FirstFind(FindKind.StunGun);
            stage.Boards.Gates = stage.Boards.Gates.With(gate, new GateMotion { Locked = true }); stage.Boards.Keys[0] = new GateKey { Carrier = HandStage.Own, Lock = gate + 1 };
            stage.Carry(gun, StoneThing.None); stage.Hands = (gate, GateAction.Unlock, 0); stage.Run("a key", 1);
            stage.Hands = (-1, GateAction.None, 0); stage.Boards.Keys[0] = new GateKey { Carrier = StoneBoard.Nobody, Lock = gate + 1 }; stage.Wants = HandRules.Of(gun);
            stage.Use = new FindInHands { Kind = FindKind.StunGun, Find = gun }; stage.Run("the gun after a key", 1);
            stage.Check(stage.High(stage.Piece(gun, StoneThing.None)) > -0.8f, "the gun is not up");
        }

        // E is let go at the flames, and the wheel has chosen another thing: the hand comes back with its paper, and then it changes.
        private static void AwayFromFire(HandStage stage)
        {
            int can = FirstFind(FindKind.Drink); var paper = stage.Piece(-1, StoneThing.Paper);
            stage.Carry(can, StoneThing.None); stage.Carry(-1, StoneThing.Paper); stage.Wants = HandRules.Puzzle; stage.Run("a paper comes up", 1);
            stage.Eyes.Reach = 1; stage.Run("a paper at the flames", 0.6f);
            stage.Eyes.Reach = 0; stage.Wants = HandRules.Of(can);
            stage.Run("a paper that comes back", 1.5f, () => stage.Check(!stage.StoneHand.gameObject.activeInHierarchy || paper.gameObject.activeInHierarchy && Vector3.Distance(paper.position, stage.StoneHand.position) < 0.1f,
                "the hand comes back from the flames without its paper~"));
            stage.Check(stage.High(stage.Piece(can, StoneThing.None)) > -0.8f, "the can is not up after the fire");
        }
    }
}

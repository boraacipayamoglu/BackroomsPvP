using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP
{
    // The lock boxes, the gate keys and the hands at a locked gate on one computer, and what a gate sounds like (decision 136).
    // Only looks and sounds: the host decides what opens and who hears it (RoomGates.cs, RoomGateKeys.cs, RoomGateSounds.cs).
    // No saved look and no saved place changes.
    public sealed class GateView
    {
        private const float FallSeconds = 0.47f;          // a lock box falls 1.1 m by its weight
        private const float HandSeconds = 0.25f;          // a key goes from the floor to the belt, and from there to a lock
        private const float FullMetres = 3;               // a gate's sound is at its full loudness up to here
        private const float ViewSize = 0.5f;              // a hand before the eyes, at half its size and distance (StoneRoomsView.cs)
        private const float BeltRound = 0.52f, BeltHigh = 0.85f;
        private static readonly float[] BeltSides = { -60, -80, -100, -120 };     // around the left hip, in degrees from the front
        // On a key: its middle and where the fingers hold it. On a lock box: the middle of its keyhole.
        private static readonly Vector3 KeyMiddle = new Vector3(0, 0, -0.075f), Grip = new Vector3(0, 0, -0.12f), Keyhole = new Vector3(0, 0.02f, 0.031f);
        // In the view: the right hand and the monster's left fist below the picture, and that fist raised before a punch.
        private static readonly Vector3 HandBelow = new Vector3(0.34f, -0.5f, 0.5f), FistBelow = new Vector3(-0.34f, -0.5f, 0.5f), FistReady = new Vector3(-0.25f, -0.27f, 0.62f);
        private const float RaiseSeconds = 0.25f, WindUpSeconds = 0.33f, StrikeSeconds = 0.12f, RestSeconds = 0.05f, BackSeconds = 0.3f, WindUp = 0.12f;

        private sealed class Lock
        {
            public int Gate; public Transform[] Boxes; public Vector3[] Homes; public Quaternion[] Turns;    // before the gate, and behind it
            public bool Off; public float Fell;           // the boxes have come off, and for how many seconds
        }

        // A key, or a find (FindView.cs), goes from place to place: it moves from where it was.
        internal sealed class Piece
        {
            public Transform T; public Renderer Look; public Vector3 Home; public Quaternion HomeTurn;
            public ulong Place; public Vector3 From; public Quaternion FromTurn; public float FromSize, Way = 1;
            public bool Unlit;
        }
        private const ulong OnFloor = 1, OwnBelt = 2, InLock = 3, AtBelt = 100;

        private readonly FloorGateSet set; private readonly StoneSet stones;
        private readonly Lock[] locks = new Lock[0]; private readonly Piece[] pieces;
        private readonly AudioSource[] sources;
        private readonly Transform hand, handSkin, fist;
        private readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
        private bool shown; private ulong shownEyes = StoneBoard.Nobody;
        private float handWay, fistUp; private int handKey = -1; private Pose handGrip;
        private float handTurn; private Vector3 fistAt; private int fistPast = -1;   // the punches from before this hold

        public GateView(FloorGateSet set, StoneSet stones)
        {
            this.set = set; this.stones = stones;
            sources = new AudioSource[set.Count];
            for (int g = 0; g < set.Count; g++)
            {
                if (!set.Gates[g].Locked) continue;
                var boxes = new[] { set.Gates[g].Locks.GetChild(0), set.Gates[g].Locks.GetChild(1) };
                Array.Resize(ref locks, locks.Length + 1);
                locks[locks.Length - 1] = new Lock { Gate = g, Boxes = boxes, Homes = Array.ConvertAll(boxes, b => b.localPosition), Turns = Array.ConvertAll(boxes, b => b.localRotation) };
            }
            pieces = Array.ConvertAll(set.Keys, k => new Piece { T = k, Look = k.GetComponent<Renderer>(), Home = k.localPosition, HomeTurn = k.localRotation });
            // The knocking fist of the stone puzzle is a left one. The survivor's right hand is its mirror picture, and the
            // monster's fist is dark.
            hand = Copy("Key hand"); handSkin = hand.Find("Skin");
            fist = Copy("Punching fist");
            foreach (var (part, colour) in new[] { ("Skin", StonePipesView.BeastSkin), ("Sleeve", StonePipesView.BeastSleeve) })
            {
                tint.SetColor("_BaseColor", colour); tint.SetColor("_EmissionColor", colour * 0.5f);
                fist.Find(part).GetComponent<Renderer>().SetPropertyBlock(tint);
            }
            tint.Clear(); tint.SetColor("_EmissionColor", Color.black);
        }

        private Transform Copy(string name)
        {
            var copy = Object.Instantiate(stones.Fist.gameObject, stones.Fist.parent).transform;
            copy.name = name; copy.gameObject.SetActive(false);
            return copy;
        }

        // ---- Sounds ----

        public static float Heard(GateSound sound) => sound == GateSound.Punch || sound == GateSound.Break || sound == GateSound.Splinter ? GateRules.BreakHeardMetres : GateRules.HeardMetres;

        // The source of a gate's sounds: the loudness goes down in a straight line and is over where the sound is not heard any more.
        public static AudioSource Source(Transform parent, Vector3 at, GateSound sound) => Source(parent, at, Heard(sound));
        public static AudioSource Source(Transform parent, Vector3 at, float metres)
        {
            var source = new GameObject("Gate sound").AddComponent<AudioSource>();
            source.transform.SetParent(parent, false); source.transform.position = at;
            source.playOnAwake = false; source.spatialBlend = 1; source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear; source.minDistance = FullMetres; source.maxDistance = metres;
            return source;
        }

        public void Sound(int gate, GateSound sound)
        {
            if (ChaseSounds.Silent) return;
            if (sources[gate] == null) sources[gate] = Source(set.transform, set.Opening(gate).center, sound);
            sources[gate].maxDistance = Heard(sound);
            sources[gate].PlayOneShot(ChaseSounds.OfGate(sound), 0.9f);
        }

        // ---- Looks ----

        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        private static void Put(Transform piece, bool show) { if (piece.gameObject.activeSelf != show) piece.gameObject.SetActive(show); }

        // Every frame, after the camera has its place. eyes: whose view the picture is. own: it is this computer's own player, with
        // no map before the eyes, and `hands` is what the host says they do at a gate. bodyOf: where a carrier's body stands,
        // or null when it does not show in this picture.
        public void Show(in GateBoard board, in GateKeyBoard keys, float dt, in StoneEyes eyes, bool own, (int Gate, GateAction Action, float Seconds) hands, Func<ulong, Transform> bodyOf, in FindBoard finds = default)
        {
            bool fresh = !shown, cut = fresh || eyes.Client != shownEyes;       // the picture jumps to other eyes: nothing glides
            shown = keys.Active; shownEyes = eyes.Client;
            if (!own) hands = (-1, GateAction.None, 0);
            foreach (var one in locks) ShowBoxes(one, keys.Active && !board.Locked(one.Gate), fresh, dt);
            ShowHand(board, keys, dt, eyes, hands, cut);
            for (int k = 0; k < pieces.Length; k++) ShowKey(k, board, keys, dt, eyes, own, bodyOf, cut);
            ShowFist(board, finds, dt, eyes.View, hands, cut);
        }

        // The two boxes of a lock hang on both sides of the bars. When the lock is open or broken they fall to the floor and stay
        // there. Who comes to it later sees them lie.
        private static void ShowBoxes(Lock one, bool off, bool fresh, float dt)
        {
            if (!off && !one.Off) return;
            one.Fell = off ? one.Off ? one.Fell + dt : fresh ? FallSeconds : 0 : 0;
            one.Off = off;
            float way = Mathf.Clamp01(one.Fell / FallSeconds);
            for (int i = 0; i < one.Boxes.Length; i++)
            {
                float side = i == 0 ? 1 : -1; var home = one.Homes[i];
                one.Boxes[i].localPosition = new Vector3(home.x, Mathf.Lerp(home.y, 0.03f, way * way), Mathf.Lerp(home.z, side * 0.2f, way));
                one.Boxes[i].localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-90 * side, 0, 0), way) * one.Turns[i];   // its keyhole up
            }
        }

        // A key in a lock, its teeth down, and turned to the right as its hand sees it.
        private Pose InKeyhole(int gate, bool front, float turned)
        {
            var box = set.Gates[gate].Locks.GetChild(front ? 0 : 1);
            return new Pose(box.TransformPoint(Keyhole), Quaternion.LookRotation(-box.forward, -box.right) * Quaternion.Euler(0, 0, -90 * turned));
        }
        // The key goes in first, then it turns.
        private static float TurnShown(float turned) => Smooth((turned - 0.3f) / 0.7f);

        // The own right hand brings a key from the belt to the lock and turns it there, when the hand with a thing is down. It goes back when the turn is
        // over.
        private void ShowHand(in GateBoard board, in GateKeyBoard keys, float dt, in StoneEyes eyes, in (int Gate, GateAction Action, float Seconds) hands, bool cut)
        {
            int turning = hands.Action == GateAction.Unlock ? keys.Find(eyes.Client, hands.Gate + 1) : -1;
            if (turning >= 0)
            {
                handKey = turning; handTurn = TurnShown(hands.Seconds / GateRules.UnlockSeconds);
                handGrip = InKeyhole(hands.Gate, board.KeyInFront(hands.Gate), handTurn);
            }
            handWay = cut || !keys.Active ? 0 : Mathf.MoveTowards(handWay, turning >= 0 && (handWay > 0 || eyes.Down) ? 1 : 0, dt / HandSeconds);
            Put(hand, handWay > 0);
            if (handWay <= 0) { handKey = -1; return; }
            float way = Smooth(handWay), size = Mathf.Lerp(ViewSize, 1, way);
            Vector3 from = Below(eyes.View), to = handGrip.position + handGrip.rotation * Grip;
            hand.SetPositionAndRotation(Vector3.Lerp(from, to, way), Quaternion.LookRotation(to - from, eyes.View.rotation * Vector3.up));
            hand.localScale = new Vector3(-size, size, size);
            handSkin.localRotation = Quaternion.Euler(0, 0, 90 * handTurn);       // the wrist turns, not the arm
        }
        internal bool HandUp => handWay > 0;
        private static Vector3 Below(Pose view) => view.position + view.rotation * (HandBelow * ViewSize);

        private void ShowKey(int k, in GateBoard board, in GateKeyBoard keys, float dt, in StoneEyes eyes, bool own, Func<ulong, Transform> bodyOf, bool cut)
        {
            var piece = pieces[k];
            if (!keys.Active) { piece.Place = 0; Put(piece.T, false); return; }
            var key = keys[k]; bool mine = key.Carrier != StoneBoard.Nobody && key.Carrier == eyes.Client;
            if (mine && own && k == handKey)
            {
                // In the own hand, on its way to the lock or back.
                float way = Smooth(handWay), size = hand.localScale.y;
                var turn = Quaternion.Slerp(eyes.View.rotation, handGrip.rotation, way);
                piece.Place = 0; Put(piece.T, true);
                piece.T.SetPositionAndRotation(hand.position - turn * Grip * size, turn); piece.T.localScale = Vector3.one * size;
            }
            else if (key.Lock != 0 && !(mine && own))
            {
                int gate = key.Lock - 1; bool front = board.KeyInFront(gate);
                var pose = InKeyhole(gate, front, board.Locked(gate) ? TurnShown(board.Turned(gate)) : 1);
                Go(piece, InLock + (ulong)gate * 2 + (front ? 0ul : 1ul), pose.position, pose.rotation, 1, dt, cut);
            }
            else if (mine)
            {
                // At the own belt it is out of the picture.
                if (own) Go(piece, OwnBelt, Below(eyes.View), eyes.View.rotation, ViewSize, dt, cut);
                if (!own || piece.Way >= 1) Put(piece.T, false);
            }
            else if (key.Carrier != StoneBoard.Nobody)
            {
                var body = bodyOf(key.Carrier);
                if (body == null) { piece.Place = 0; Put(piece.T, false); return; }
                int at = 0;
                for (int j = 0; j < k; j++) if (keys[j].Carrier == key.Carrier && keys[j].Lock == 0) at++;
                var side = Quaternion.Euler(0, BeltSides[at], 0) * Vector3.forward;
                Go(piece, unchecked(AtBelt + key.Carrier * 8 + (ulong)at), body.TransformPoint(side * BeltRound + Vector3.up * BeltHigh),
                    body.rotation * Quaternion.LookRotation(Vector3.down, side), 1, dt, cut);
            }
            else
            {
                var turn = Quaternion.Euler(0, 35 + 80 * k, 0);
                Go(piece, OnFloor, key.At + Vector3.up * 0.02f - turn * KeyMiddle, turn, 1, dt, cut);
            }
            // It glows a little, but not in a dark room, and not when it is used up.
            bool unlit = key.Carrier == StoneBoard.Nobody && key.Lock != 0 || stones.Dark(piece.T.position);
            if (unlit == piece.Unlit) return;
            piece.Unlit = unlit; piece.Look.SetPropertyBlock(unlit ? tint : null);
        }

        internal static void Go(Piece piece, ulong place, Vector3 at, Quaternion turn, float size, float dt, bool cut)
        {
            if (piece.Place != place)
            {
                piece.Place = place; piece.Way = 0;
                piece.From = piece.T.position; piece.FromTurn = piece.T.rotation; piece.FromSize = piece.T.localScale.x;
            }
            if (cut || !piece.T.gameObject.activeSelf) piece.Way = 1;
            Put(piece.T, true);
            if (piece.Way < 1)
            {
                piece.Way = Mathf.MoveTowards(piece.Way, 1, dt / HandSeconds);
                float t = Smooth(piece.Way);
                at = Vector3.Lerp(piece.From, at, t); turn = Quaternion.Slerp(piece.FromTurn, turn, t); size = Mathf.Lerp(piece.FromSize, size, t);
            }
            piece.T.SetPositionAndRotation(at, turn); piece.T.localScale = Vector3.one * size;
        }

        // The monster's fist: it comes up with the hold of E, winds up before each punch and is at the bars when they bend. A last
        // push with it breaks them.
        private void ShowFist(in GateBoard board, in FindBoard finds, float dt, Pose view, in (int Gate, GateAction Action, float Seconds) hands, bool cut)
        {
            // At a wedge it hits the end that sticks out on this side.
            int wedge = hands.Action == GateAction.WedgeBreak ? finds.InGate(hands.Gate) : -1;
            bool punches = hands.Action == GateAction.Break || wedge >= 0;
            int bent = !punches ? 0 : wedge >= 0 ? finds[wedge].Hits : board.Bend(hands.Gate);
            fistUp = cut ? 0 : Mathf.MoveTowards(fistUp, punches ? 1 : 0, dt / RaiseSeconds);
            fistPast = !punches ? -1 : fistPast < 0 ? bent : fistPast;
            Put(fist, fistUp > 0);
            if (fistUp <= 0) return;
            Vector3 ready = view.position + view.rotation * (FistReady * ViewSize), at = Vector3.Lerp(view.position + view.rotation * (FistBelow * ViewSize), ready, Smooth(fistUp));
            float way = punches ? Swing(hands.Seconds, fistPast) : 0;
            if (punches && wedge >= 0 && set.WedgeInReach(hands.Gate, view.position))
            {
                var pose = set.WedgePose(hands.Gate, finds[wedge].Front, 0);
                fistAt = pose.position + pose.rotation * Vector3.forward * ((finds[wedge].Front == set.InFront(hands.Gate, view.position) ? -1 : 1) * FindSet.WedgeLength / 2);
            }
            else if (punches) fistAt = OnBars(hands.Gate, view, wedge >= 0 ? 0 : bent);
            Vector3 to = fistAt - at;
            fist.SetPositionAndRotation(at + to * way, Quaternion.LookRotation(to, view.rotation * Vector3.up));
            fist.localScale = Vector3.one * Mathf.Lerp(ViewSize, 1, way);
        }

        // How far the fist is from where it is raised (0) to the bars (1) at this time of the hold; below 0 while it winds up. A hold that goes
        // on with a stopped break begins after its past punches.
        private static float Swing(float t, int past)
        {
            float free = 0;
            for (int punch = past + 1; punch <= GateRules.Punches + 1; punch++)
            {
                float hit = punch <= GateRules.Punches ? GateRules.PunchAt(punch) : GateRules.BreakSeconds, from = Mathf.Max(free, hit - StrikeSeconds - WindUpSeconds);
                free = hit + RestSeconds + BackSeconds;
                if (t > free) continue;
                if (t < from) return 0;
                if (t < hit - StrikeSeconds) return -WindUp * Smooth((t - from) / (hit - StrikeSeconds - from));
                if (t < hit) { float s = 1 - (hit - t) / StrikeSeconds; return Mathf.Lerp(-WindUp, 1, s * s); }
                return t < hit + RestSeconds ? 1 : 1 - Smooth((t - hit - RestSeconds) / BackSeconds);
            }
            return 0;
        }

        // Where the look meets the bars; bent ones have gone back a little.
        private Vector3 OnBars(int gate, Pose view, int bend)
        {
            var root = set.Gates[gate].Bars.parent;
            Vector3 from = root.InverseTransformPoint(view.position), way = root.InverseTransformDirection(view.rotation * Vector3.forward);
            float side = from.z > 0 ? 1 : -1, plane = -side * 0.1f * bend * Mathf.Clamp01(1 - Mathf.Abs(from.x) / 0.8f);
            float far = way.z * side < -0.2f ? (plane - from.z) / way.z : Mathf.Abs(from.z);
            return root.TransformPoint(from + way * Mathf.Clamp(far, 0.3f, GateRules.Reach + 1));
        }

        // Everything as the floor was saved.
        public void Dispose()
        {
            foreach (var one in locks) ShowBoxes(one, false, false, 0);
            foreach (var piece in pieces)
            {
                if (piece.T == null) continue;
                Put(piece.T, false); piece.Look.SetPropertyBlock(null);
                piece.T.localPosition = piece.Home; piece.T.localRotation = piece.HomeTurn; piece.T.localScale = Vector3.one;
            }
            foreach (var copy in new[] { hand, fist }) if (copy != null) Remove(copy.gameObject);
            foreach (var source in sources) if (source != null) Remove(source.gameObject);
        }
        internal static void Remove(GameObject made) { if (Application.isPlaying) Object.Destroy(made); else Object.DestroyImmediate(made); }

#if UNITY_EDITOR || DEBUG
        // For the test driver: what this computer shows.
        internal Vector3 BoxAt(int gate, bool front) => set.Gates[gate].Locks.GetChild(front ? 0 : 1).position;
        internal bool KeyShown(int key) => pieces[key].T.gameObject.activeInHierarchy;
        internal Vector3 KeyAt(int key) => pieces[key].T.position;
        internal bool HandShown => hand.gameObject.activeInHierarchy;
        internal Vector3 HandAt => hand.position;
        internal bool FistShown => fist.gameObject.activeInHierarchy;
        internal Vector3 FistAt => fist.position;
#endif
    }
}

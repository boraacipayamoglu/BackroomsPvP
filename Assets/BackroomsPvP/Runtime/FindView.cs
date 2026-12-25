using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP
{
    // The things to find on one computer (decisions 137 and 138): where they lie, at whose belt they hang, and the hands that hold and use them,
    // before the eyes and at the bodies of the others. Only looks and sounds: the host decides (RoomFinds.cs, LanPlayerFinds.cs).
    // No saved look and no saved place changes.
    public sealed class FindView
    {
        private const float HandSeconds = 0.3f;           // the hand brings a find to where it is used, and back
        private const float ViewSize = 0.5f;              // before the eyes, at half its size and distance (StoneRoomsView.cs)
        private const float BeltRound = 0.57f, BeltHigh = 0.85f;       // at the right hip: it sticks out of the body from the front and from behind
        private static readonly float[] BeltSides = { 74, 106 };        // the two loops, in degrees from the front
        // In the view: the right hand below the picture, with a find in front of the eyes, and with the can at the mouth.
        private static readonly Vector3 Below = new Vector3(0.34f, -0.55f, 0.5f), AtOwnBelt = new Vector3(0.34f, -0.6f, 0.5f), Ready = new Vector3(0.17f, -0.2f, 0.52f), AtMouth = new Vector3(0.03f, -0.14f, 0.34f);
        // The stun gun before the eyes, up.
        private static readonly Vector3 Aimed = new Vector3(0.13f, -0.17f, 0.5f);
        // In the hand and not in use: at the lower right. The stun gun points at the floor.
        private static readonly Vector3 AtRest = new Vector3(0.23f, -0.24f, 0.58f), GunAtRest = new Vector3(0.195f, -0.24f, 0.54f);
        private static readonly Quaternion GunDown = Quaternion.Euler(38, -14, 0), WedgeAtRest = Quaternion.Euler(-62, -30, 0);
        // At a body: in the right hand, which holds it out to the side; the can at the mouth, and the raised gun.
        private static readonly Vector3 HandAtBody = new Vector3(0.72f, 1.05f, 0.12f), MouthAtBody = new Vector3(0.05f, 1.5f, 0.57f), GunAtBody = new Vector3(0.14f, 1.42f, 0.62f), MuzzleAt = new Vector3(0, 0.045f, 0.18f);
        private const float TipFrom = 0.4f, TipSeconds = 0.3f, TipDegrees = 112;      // the can tips after it has opened: its bottom goes up, its top to the mouth

        private const ulong OnFloor = 1, OwnBelt = 2, OwnRight = 3, AtBody = 100;

        private readonly FindSet set; private readonly StoneSet stones; private readonly FloorGateSet gates;
        private readonly GateView.Piece[] pieces;
        private readonly Transform hand; private readonly Renderer skin; private readonly MaterialPropertyBlock heat = new MaterialPropertyBlock();
        private readonly AudioSource[] sources = new AudioSource[Enum.GetValues(typeof(FindSound)).Length];
        private readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
        private bool shown; private ulong shownEyes = StoneBoard.Nobody;
        private int handFind = -1; private float handWay, handUp, tip;     // the find in the hand before the eyes; how far it is on its way to its use, and how far up from the belt
        private Vector3 restAt; private Quaternion restTurn; private Func<ulong, byte> handOf;
        private bool HandHolds => handFind >= 0 && (handWay > 0 || handUp > 0);

        // A wedge in a gate, or on its way in or out: how far it still sticks out where it goes in, and how long it has been falling, broken.
        private sealed class Wedge { public bool Front, InGate, Pulled; public float Out, Fell; }      // Pulled: the own hand works it out in this picture
        private readonly Wedge[] wedges;
        private const float WedgeFar = 0.16f, WedgePushed = 0.1f, PushFrom = 0.25f, PushSeconds = 0.25f, DriveSeconds = 0.05f, WindUp = 0.16f, FallSeconds = 0.46f, LieSeconds = 3, SlideSpeed = 0.5f;
        private const ulong InRail = 200000;

        // An arm that a bandage goes around. One for each roll: its arm, and the white that is around it already.
        private sealed class Wrap
        {
            public Transform Arm, Band; public float Way, Done, Turned;      // up in the picture; how much of it is wound; the roll's way around
            public ulong Winder = StoneBoard.Nobody, Patient = StoneBoard.Nobody;
        }
        private readonly Wrap[] wraps; private Mesh tube;
        // In the fist's own space (BuildFist): the sleeve from the wrist on. The band goes around it.
        private static readonly Vector3 Wrist = new Vector3(0, -0.02f, -0.18f), AlongArm = new Vector3(-0.05f, -0.28f, -1.07f).normalized;
        private const float BandFrom = 0.04f, BandLong = 0.24f, BandRound = 0.064f;
        // In the view: the own left arm across it; a friend's arm that comes from the front; the own arm that a friend winds at.
        private static readonly Pose OwnArm = new Pose(new Vector3(0.2f, -0.13f, 0.56f), Quaternion.LookRotation(new Vector3(0.86f, 0.2f, 0.3f))),
            FriendArm = new Pose(new Vector3(-0.2f, -0.13f, 0.46f), Quaternion.LookRotation(new Vector3(-0.78f, 0.05f, -0.62f))),
            HeldArm = new Pose(new Vector3(0.05f, -0.14f, 0.86f), Quaternion.LookRotation(new Vector3(0.25f, 0.1f, 0.96f)));
        private static readonly Quaternion OwnHand = Quaternion.LookRotation(new Vector3(-0.75f, 0.1f, 0.65f), Vector3.right), FriendHand = Quaternion.LookRotation(new Vector3(-0.35f, 0.05f, -0.93f), Vector3.right);
        private const float ArmHigh = 1.25f, ArmOut = 0.9f, ArmSide = 0.18f;      // at a body: the fist, stretched out to the front
        private const ulong AtArm = 100000;

        public FindView(FindSet set, StoneSet stones, FloorGateSet gates)
        {
            this.set = set; this.stones = stones; this.gates = gates;
            wedges = new Wedge[FindRules.Total];
            pieces = new GateView.Piece[FindRules.Total];
            for (int find = 0; find < pieces.Length; find++)
            {
                var copy = Object.Instantiate(set.Piece(FindRules.KindOf(find)).gameObject, set.transform).transform;
                copy.name = "Find " + find; copy.gameObject.SetActive(false);
                pieces[find] = new GateView.Piece { T = copy, Look = copy.GetComponent<Renderer>() };
                if (FindRules.KindOf(find) == FindKind.Wedge) wedges[find] = new Wedge();
            }
            // The right hand is the mirror picture of the knocking left fist, as the key's hand is.
            hand = Object.Instantiate(stones.Fist.gameObject, stones.Fist.parent).transform;
            hand.name = "Find hand"; hand.gameObject.SetActive(false); skin = hand.Find("Skin").GetComponent<Renderer>();
            tint.SetColor("_EmissionColor", Color.black);
            wraps = new Wrap[pieces.Length]; tube = Tube();
            for (int find = 0; find < pieces.Length; find++)
            {
                if (FindRules.KindOf(find) != FindKind.Bandage) continue;
                var arm = Object.Instantiate(stones.Fist.gameObject, stones.Fist.parent).transform;
                arm.name = "Arm " + find; arm.gameObject.SetActive(false);
                var band = new GameObject("Band").transform; band.SetParent(arm, false);
                band.gameObject.AddComponent<MeshFilter>().sharedMesh = tube;
                var look = band.gameObject.AddComponent<MeshRenderer>();
                look.sharedMaterial = pieces[find].Look.sharedMaterials[0]; look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                wraps[find] = new Wrap { Arm = arm, Band = band };
            }
        }

        // A round band of one metre with a radius of one metre, along z.
        private static Mesh Tube()
        {
            const int sides = 16;
            var points = new Vector3[(sides + 1) * 2]; var normals = new Vector3[points.Length]; var corners = new int[sides * 6];
            for (int i = 0; i <= sides; i++)
            {
                float a = i * 2 * Mathf.PI / sides;
                for (int end = 0; end < 2; end++) { normals[i * 2 + end] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); points[i * 2 + end] = normals[i * 2 + end] + Vector3.forward * end; }
                if (i == sides) break;
                int c = i * 6, p = i * 2;
                corners[c] = p; corners[c + 1] = p + 2; corners[c + 2] = p + 1; corners[c + 3] = p + 1; corners[c + 4] = p + 2; corners[c + 5] = p + 3;
            }
            var mesh = new Mesh { name = "Band", hideFlags = HideFlags.DontSave, vertices = points, normals = normals, triangles = corners };
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---- Sounds ----

        public static float Heard(FindSound sound) => sound == FindSound.Shot ? FindRules.ShotHeardMetres : FindRules.QuietMetres;

        public void Sound(FindSound sound, Vector3 at)
        {
            if (ChaseSounds.Silent) return;
            ref var source = ref sources[(int)sound];
            if (source == null) source = GateView.Source(set.transform, at, Heard(sound));
            source.transform.position = at;
            source.PlayOneShot(ChaseSounds.OfFind(sound), 0.9f);
        }

        // ---- Looks ----

        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        private static void Put(Transform piece, bool show) { if (piece.gameObject.activeSelf != show) piece.gameObject.SetActive(show); }

        // Every frame, after the camera has its place. eyes: whose view the picture is. useOf: what a survivor's hands use, and for how long.
        // bodyOf: where a carrier's body stands, or null when it does not show in this picture. hands: what the own player does at a gate. handOf: the
        // thing in somebody's right hand (HandRules).
        public void Show(in FindBoard board, float dt, in StoneEyes eyes, Func<ulong, FindInHands> useOf, Func<ulong, Transform> bodyOf, (int Gate, GateAction Action, float Seconds) hands = default, Func<ulong, byte> handOf = null)
        {
            this.handOf = handOf;
            bool cut = !shown || eyes.Client != shownEyes;       // the picture jumps to other eyes: nothing glides
            shown = board.Active; shownEyes = eyes.Client;
            for (int find = 0; find < pieces.Length; find++) if (wraps[find] != null) ShowArm(find, board, dt, eyes, useOf, bodyOf, cut);
            ShowHand(board, dt, eyes, cut, eyes.Client != StoneBoard.Nobody && !eyes.Away ? useOf(eyes.Client) : default, hands);
            for (int find = 0; find < pieces.Length; find++) ShowFind(find, board, dt, eyes, useOf, bodyOf, cut);
        }

        // The right hand brings a find to where it is used, or comes back from there.
        internal bool HandAway => handWay > 0;

        // The right hand is at a find that is not this thing, or a friend winds at the arm: a hand with this thing waits at the belt.
        internal bool HandElsewhere(byte thing, ulong client)
        {
            if (client == shownEyes && handWay > 0 && handFind != HandRules.FindIn(thing)) return true;
            foreach (var wrap in wraps) if (wrap != null && wrap.Way > 0 && wrap.Patient == client && wrap.Winder != client) return true;
            return false;
        }

        // The right hand before the eyes: it holds a find and brings it to where it is used, the can to the mouth, and back.
        private void ShowHand(in FindBoard board, float dt, in StoneEyes eyes, bool cut, in FindInHands use, in (int Gate, GateAction Action, float Seconds) hands)
        {
            // A wedge that is pulled out is still in its gate.
            bool pulls = hands.Action == GateAction.WedgeOut && !eyes.Away; int held = pulls ? board.InGate(hands.Gate) : use.Kind != FindKind.None ? use.Find : -1;
            int kept = board.Active && !eyes.Away && eyes.Hand.Way > 0 ? HandRules.FindIn(eyes.Hand.Thing) : -1;
            if (cut) handWay = 0;       // that was the last survivor's hand
            // Another thing goes down first.
            bool uses = held >= 0 && (handWay > 0 ? handFind == held : held == kept || eyes.Down);
            if (uses) handFind = held; else if (handWay <= 0) handFind = kept;
            handUp = handFind >= 0 && handFind == kept ? Smooth(eyes.Hand.Way) : 0;
            bool aims = handFind >= 0 && FindRules.KindOf(handFind) == FindKind.StunGun;
            handWay = !board.Active || eyes.Away ? 0 : Mathf.MoveTowards(handWay, uses ? 1 : 0, dt / (aims ? FindRules.RaiseSeconds : HandSeconds));
            tip = handWay <= 0 || handFind >= 0 && FindRules.KindOf(handFind) != FindKind.Drink ? 0 : uses ? Smooth((use.Seconds - TipFrom) / TipSeconds) : Mathf.MoveTowards(tip, 0, dt / HandSeconds);
            Put(hand, HandHolds);
            var view = eyes.View.rotation; float way = Smooth(handWay);
            hand.localScale = new Vector3(-ViewSize, ViewSize, ViewSize);
            restAt = eyes.View.position + view * (Vector3.Lerp(Below, aims ? GunAtRest : AtRest, handUp) * ViewSize + StoneRoomsView.Shaking(eyes.Hot, Time.timeAsDouble)); restTurn = view * OwnHand;
            StoneRoomsView.Heat(skin, heat, HandHolds ? eyes.Hot : 0);
            if (!HandHolds)
            {
                // A friend's hand winds around the own arm, when the own hand is down.
                handFind = -1;
                if (!eyes.Down) return;
                for (int find = 0; find < wraps.Length; find++)
                    if (wraps[find] is Wrap around && around.Way > 0 && around.Patient == eyes.Client && around.Winder != eyes.Client && !eyes.Away && board[find].State == FindState.Belt)
                    {
                        Put(hand, true);
                        var turn = view * FriendHand;
                        hand.SetPositionAndRotation(Roll(around).position + turn * Vector3.forward * (0.045f * ViewSize), turn);
                    }
                return;
            }
            if (wedges[handFind] is Wedge wedge)
            {
                ShowWedgeHand(wedge, eyes, uses, pulls ? hands : (use.Kind == FindKind.Wedge ? (int)use.For : -1, GateAction.WedgeIn, use.Seconds));
                return;
            }
            if (wraps[handFind] is Wrap wrap)
            {
                var turn = view * OwnHand;
                hand.SetPositionAndRotation(Vector3.Lerp(restAt, Roll(wrap).position + turn * Vector3.forward * (0.045f * ViewSize), way), turn);
                return;
            }
            if (aims) { hand.SetPositionAndRotation(Vector3.Lerp(restAt, eyes.View.position + view * (Aimed * ViewSize), way), Quaternion.Slerp(restTurn, view, way)); return; }
            var at = Vector3.Lerp(Ready, AtMouth, tip);
            if (use.Kind == FindKind.Drink && tip >= 1) at += Vector3.up * (0.006f * Mathf.Sin(use.Seconds * 21));      // it swallows
            hand.SetPositionAndRotation(Vector3.Lerp(restAt, eyes.View.position + view * (at * ViewSize), way), view * OwnHand);
        }

        // A find goes with the hand before the eyes. From the floor it comes into that hand; from the belt and from its use it is there at once.
        private static void ToHand(GateView.Piece piece, Vector3 at, Quaternion turn, float size, float dt, bool cut) =>
            GateView.Go(piece, OwnRight, at, turn, size, dt, cut || piece.Place != OwnRight && piece.Place != OnFloor && !(piece.Place == OwnBelt && piece.Way < 1));

        // Where the find in the resting hand is.
        private Quaternion RestOf(int find, Quaternion view) => wedges[find] != null ? view * WedgeAtRest : FindRules.KindOf(find) == FindKind.StunGun ? Quaternion.Slerp(view * GunDown, view, Smooth(handWay)) : view;

        // The own right hand with a wedge. At a gate's rail it brings the wedge, pushes it in and then knocks on it as a fist; or it takes hold of its end
        // and works it out.
        private void ShowWedgeHand(Wedge wedge, in StoneEyes eyes, bool uses, in (int Gate, GateAction Action, float Seconds) hands)
        {
            if (uses && hands.Gate >= 0 && gates != null)
            {
                bool near = gates.InFront(hands.Gate, eyes.View.position), pulls = hands.Action == GateAction.WedgeOut; float t = hands.Seconds;
                wedge.Pulled = pulls;
                if (pulls) wedge.Out = (near == wedge.Front ? 1 : -1) * (0.15f * Smooth(t / GateRules.WedgeOutSeconds) + 0.006f * Mathf.Sin(t * 25));
                var pose = gates.WedgePose(hands.Gate, wedge.Front, wedge.Out);
                wedgeEnd = pose.position + pose.rotation * Vector3.forward * ((near == wedge.Front ? -1 : 1) * (FindSet.WedgeLength / 2 - (pulls ? 0.03f : 0)));
                wedgeBack = pulls ? 0 : Swing(t);
                wedgeAway = pose.rotation * Vector3.back * (near == wedge.Front ? 1 : -1);
            }
            if (handWay <= 0) { hand.SetPositionAndRotation(restAt, restTurn); return; }
            Vector3 to = wedgeEnd + wedgeAway * wedgeBack; float way = Smooth(handWay), size = Mathf.Lerp(ViewSize, 1, way);
            hand.SetPositionAndRotation(Vector3.Lerp(restAt, to, way), Quaternion.Slerp(restTurn, Quaternion.LookRotation(Vector3.Lerp(to - restAt, -wedgeAway, 0.5f), eyes.View.rotation * Vector3.up), way * 2));
            hand.localScale = new Vector3(-size, size, size);
        }
        private Vector3 wedgeEnd, wedgeAway; private Pose wedgeStood; private float wedgeBack;     // stood: the wedge at its gate

        // How far the fist is back from the end of the wedge at this time: it pushes first, then it winds up and strikes three times.
        private static float Swing(float t)
        {
            for (int blow = 1; blow <= GateRules.Blows; blow++)
            {
                float hit = GateRules.BlowAt(blow), from = blow == 1 ? PushFrom + PushSeconds : GateRules.BlowAt(blow - 1) + DriveSeconds;
                if (t < from) return 0;
                if (t < hit) { float s = (t - from) / (hit - from); return WindUp * (s < 0.65f ? Smooth(s / 0.65f) : 1 - (s - 0.65f) / 0.35f * ((s - 0.65f) / 0.35f)); }
            }
            return 0;
        }

        // How far a wedge that goes in still sticks out: each blow drives it a third.
        private static float OutAt(float t)
        {
            float left = Mathf.Lerp(WedgeFar, WedgePushed, Smooth((t - PushFrom) / PushSeconds));
            for (int blow = 1; blow <= GateRules.Blows; blow++) left -= WedgePushed / GateRules.Blows * Mathf.Clamp01((t - GateRules.BlowAt(blow)) / DriveSeconds);
            return left;
        }

        // A wedge at its gate. True: it is there, on its way in, in the rail, or falling from it in splinters.
        private bool ShowWedge(int k, in Find find, float dt, in StoneEyes eyes, Func<ulong, FindInHands> useOf, Func<ulong, Transform> bodyOf, bool cut)
        {
            var piece = pieces[k]; var wedge = wedges[k];
            for (int hit = 0; hit < piece.T.childCount; hit++) Put(piece.T.GetChild(hit), hit < (find.State == FindState.Gone ? GateRules.Punches : find.Hits));
            var use = find.State == FindState.Belt ? useOf(find.Carrier) : default;
            bool inHand = k == handFind && HandHolds && find.State == FindState.Belt && find.Carrier == eyes.Client;
            if (gates != null && (find.State == FindState.Gate || use.Is(k)))
            {
                int gate = find.State == FindState.Gate ? find.Gate : (int)use.For;
                // Nobody pulls at it any more: it slides back.
                if (find.State == FindState.Gate) { wedge.Front = find.Front; if (!wedge.Pulled) wedge.Out = cut ? 0 : Mathf.MoveTowards(wedge.Out, 0, dt * SlideSpeed); wedge.Pulled = false; }
                else
                {
                    var body = find.Carrier == eyes.Client ? null : bodyOf(find.Carrier);
                    if (body != null || find.Carrier == eyes.Client) wedge.Front = gates.InFront(gate, body != null ? body.position : eyes.View.position);
                    wedge.Out = OutAt(use.Seconds);
                }
                var pose = gates.WedgePose(gate, wedge.Front, wedge.Out);
                wedge.InGate = find.State == FindState.Gate; wedge.Fell = 0;
                if (k == handFind) wedgeStood = pose;
                // The own hand brings it.
                if (inHand && handWay < 1) { Hold(eyes.View.rotation); return true; }
                GateView.Go(piece, InRail + (ulong)gate, pose.position, pose.rotation, 1, dt, cut);
                return true;
            }
            if (inHand) { Hold(eyes.View.rotation); wedge.InGate = false; return true; }        // and takes it back, or it holds it
            void Hold(Quaternion view)
            {
                float way = Smooth(handWay); var turn = RestOf(k, view);
                ToHand(piece, Vector3.Lerp(restAt - restTurn * Vector3.forward * (0.045f * ViewSize), wedgeStood.position, way), Quaternion.Slerp(turn, wedgeStood.rotation, way), Mathf.Lerp(ViewSize, 1, way), dt, cut);
            }
            // Broken: it falls out of the rail and lies there for a while.
            if (find.State != FindState.Gone || !wedge.InGate || cut || wedge.Fell > FallSeconds + LieSeconds) { wedge.InGate = false; return false; }
            float drop = Mathf.Min(wedge.Fell + dt, FallSeconds); wedge.Fell += dt;
            var at = piece.T.position; at.y = Mathf.Max(set.transform.position.y + FindSet.WedgeHeight / 2, set.transform.position.y + FloorGateSet.WedgeHeight - 0.5f * 9.81f * drop * drop);
            piece.Place = 0; piece.T.SetPositionAndRotation(at, piece.T.rotation);
            return true;
        }

        // Where the roll is on its way around the arm.
        private static Pose Roll(Wrap wrap)
        {
            float a = wrap.Turned * 2 * Mathf.PI, s = BandFrom + BandLong * wrap.Done + 0.01f;
            Vector3 side = Vector3.Cross(AlongArm, Vector3.up).normalized, over = Vector3.Cross(side, AlongArm), outward = side * Mathf.Cos(a) + over * Mathf.Sin(a);
            return new Pose(wrap.Arm.TransformPoint(Wrist + AlongArm * s + outward * (BandRound + FindSet.RollRadius)), wrap.Arm.rotation * Quaternion.LookRotation(Vector3.Cross(AlongArm, outward), outward));
        }

        // The arm that a bandage goes around: before the eyes of the two whom it concerns, and at the body for everyone else.
        private void ShowArm(int k, in FindBoard board, float dt, in StoneEyes eyes, Func<ulong, FindInHands> useOf, Func<ulong, Transform> bodyOf, bool cut)
        {
            var wrap = wraps[k]; var find = board.Active ? board[k] : default;
            var use = find.State == FindState.Belt ? useOf(find.Carrier) : default; bool uses = use.Is(k);
            if (uses)
            {
                wrap.Winder = find.Carrier; wrap.Patient = use.For; wrap.Turned = use.Seconds / FindRules.WindSeconds;
                wrap.Done = Mathf.Clamp01(use.Seconds / FindRules.WindFor(use.For != find.Carrier));
            }
            else if (find.State != FindState.Gone) wrap.Done = Mathf.MoveTowards(wrap.Done, 0, dt / HandSeconds);     // it comes off again
            wrap.Way = cut || !board.Active ? uses ? 1 : 0 : Mathf.MoveTowards(wrap.Way, uses ? 1 : 0, dt / HandSeconds);
            bool winds = wrap.Winder == eyes.Client, own = wrap.Patient == eyes.Client;
            var body = winds || own ? null : bodyOf(wrap.Patient);
            Put(wrap.Arm, wrap.Way > 0 && (winds || own ? !eyes.Away : body != null));
            if (!wrap.Arm.gameObject.activeSelf) return;
            if (body == null)
            {
                var pose = winds ? own ? OwnArm : FriendArm : HeldArm;
                var at = pose.position + Vector3.down * (0.45f * (1 - Smooth(wrap.Way)));
                wrap.Arm.SetPositionAndRotation(eyes.View.position + eyes.View.rotation * (at * ViewSize), eyes.View.rotation * pose.rotation);
                wrap.Arm.localScale = Vector3.one * ViewSize;
            }
            else
            {
                // Stretched out to the front, or to the friend who winds.
                var way = body.forward; var other = wrap.Winder != wrap.Patient ? bodyOf(wrap.Winder) : null;
                if (other != null) way = other.position - body.position;
                else if (wrap.Winder == eyes.Client) way = eyes.View.position - body.position;
                way.y = 0; way = way.sqrMagnitude > 0.0001f ? way.normalized : body.forward;
                float down = body.InverseTransformPoint(body.position).y;
                wrap.Arm.SetPositionAndRotation(body.position + Vector3.up * (ArmHigh + down) + way * (ArmOut * Smooth(wrap.Way)) + Vector3.Cross(way, Vector3.up) * ArmSide, Quaternion.LookRotation(way));
                wrap.Arm.localScale = Vector3.one;
            }
            Put(wrap.Band, wrap.Done > 0.01f);
            wrap.Band.localPosition = Wrist + AlongArm * BandFrom; wrap.Band.localRotation = Quaternion.LookRotation(AlongArm);
            wrap.Band.localScale = new Vector3(BandRound, BandRound, BandLong * wrap.Done);
        }

        private void ShowFind(int k, in FindBoard board, float dt, in StoneEyes eyes, Func<ulong, FindInHands> useOf, Func<ulong, Transform> bodyOf, bool cut)
        {
            var piece = pieces[k]; var find = board.Active ? board[k] : default; var kind = FindRules.KindOf(k);
            bool mine = find.State == FindState.Belt && find.Carrier == eyes.Client;
            var wrap = wraps[k]; bool before = k == handFind && HandHolds && (mine || find.State == FindState.Gone);      // in the hand before the eyes
            if (wrap != null && find.State == FindState.Gone) { piece.Place = 0; Put(piece.T, false); return; }       // all of it is around the arm
            if (wrap != null && find.State == FindState.Belt && !mine && wrap.Arm.gameObject.activeSelf && useOf(find.Carrier).Is(k))
            {
                // Around the arm of the friend who is seen, or around the own one.
                var roll = Roll(wrap);
                GateView.Go(piece, AtArm + find.Carrier, roll.position, roll.rotation, wrap.Arm.localScale.x, dt, cut);
            }
            else if (wedges[k] != null && ShowWedge(k, find, dt, eyes, useOf, bodyOf, cut)) { }
            else if (before && wedges[k] == null)
            {
                // An empty can goes down with the hand. Down there it is at the belt, out of the picture.
                var rest = RestOf(k, eyes.View.rotation);
                ToHand(piece, hand.position - hand.forward * (0.045f * ViewSize), wrap != null ? handWay > 0 ? Quaternion.Slerp(rest, Roll(wrap).rotation, Smooth(handWay)) : rest : rest * Quaternion.Euler(-TipDegrees * tip, 0, 0), ViewSize, dt, cut);
            }
            else if (find.State == FindState.Gone) { piece.Place = 0; Put(piece.T, false); return; }
            else if (mine)
            {
                // At the own belt it is out of the picture. The hand that held it is down there already. A find that had not yet come into the hand glides on.
                if (piece.Place == OwnRight && piece.Way >= 1) { piece.Place = OwnBelt; piece.Way = 1; }
                if (!eyes.Away) GateView.Go(piece, OwnBelt, eyes.View.position + eyes.View.rotation * (AtOwnBelt * ViewSize), RestOf(k, eyes.View.rotation), ViewSize, dt, cut);
                if (eyes.Away || piece.Way >= 1) Put(piece.T, false);
            }
            else if (find.State == FindState.Belt)
            {
                var body = bodyOf(find.Carrier);
                if (body == null) { piece.Place = 0; Put(piece.T, false); return; }
                var use = useOf(find.Carrier); bool uses = use.Is(k);
                var side = Quaternion.Euler(0, BeltSides[Mathf.Min(find.Loop, BeltSides.Length - 1)], 0) * Vector3.forward;
                if (!uses && handOf != null && handOf(find.Carrier) == HandRules.Of(k)) GateView.Go(piece, AtBody + find.Carrier * 3 + 2, body.TransformPoint(HandAtBody), body.rotation * InHandOf(kind), 1, dt, cut);
                else if (uses && kind == FindKind.StunGun) GateView.Go(piece, AtBody + find.Carrier * 3 + 1, body.TransformPoint(GunAtBody), body.rotation, 1, dt, cut);
                else if (uses) GateView.Go(piece, AtBody + find.Carrier * 3 + 1, body.TransformPoint(MouthAtBody), body.rotation * Quaternion.Euler(-TipDegrees * Smooth((use.Seconds - TipFrom) / TipSeconds), 0, 0), 1, dt, cut);
                else GateView.Go(piece, AtBody + find.Carrier * 3, body.TransformPoint(side * BeltRound + Vector3.up * BeltHigh), body.rotation * AtBelt(kind, side), 1, dt, cut);
            }
            else
            {
                var pose = FindSet.OnFloor(kind, find.At, 25 + 70 * k);
                GateView.Go(piece, OnFloor, pose.position, pose.rotation, 1, dt, cut);
            }
            // It glows a little, but not in a dark room. The own hand's thing glows there too, for its survivor alone, and it throws no shadow.
            bool unlit = !before && stones.Dark(piece.T.position);
            var shadow = before ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            if (piece.Look.shadowCastingMode != shadow) piece.Look.shadowCastingMode = shadow;
            if (unlit == piece.Unlit) return;
            piece.Unlit = unlit; piece.Look.SetPropertyBlock(unlit ? tint : null);
        }

        // The can stands in its loop; the roll lies flat against the hip; the wedge and the gun hang with their points down.
        private static Quaternion AtBelt(FindKind kind, Vector3 side) =>
            kind == FindKind.Drink ? Quaternion.identity : kind == FindKind.Bandage ? Quaternion.LookRotation(Vector3.down, side) * Quaternion.Euler(0, 0, 90) : Quaternion.LookRotation(Vector3.down, side);

        // In the hand at a body: the wedge points up and to the side, and the gun at the floor.
        private static Quaternion InHandOf(FindKind kind) => kind == FindKind.StunGun ? Quaternion.Euler(55, 0, 0) : kind == FindKind.Wedge ? Quaternion.LookRotation(new Vector3(0.6f, 0.8f, 0), Vector3.forward) : Quaternion.identity;

        // Where the bolt leaves this stun gun in the picture, also when the gun has just gone.
        public Vector3 Muzzle(int find) => pieces[find].T.TransformPoint(MuzzleAt);

        public void Dispose()
        {
            foreach (var piece in pieces) if (piece.T != null) GateView.Remove(piece.T.gameObject);
            if (hand != null) GateView.Remove(hand.gameObject);
            foreach (var wrap in wraps) if (wrap != null && wrap.Arm != null) GateView.Remove(wrap.Arm.gameObject);
            if (Application.isPlaying) Object.Destroy(tube); else Object.DestroyImmediate(tube);
            foreach (var source in sources) if (source != null) GateView.Remove(source.gameObject);
        }

#if UNITY_EDITOR || DEBUG
        // For the test driver: what this computer shows.
        internal bool FindShown(int find) => pieces[find].T.gameObject.activeInHierarchy;
        internal Vector3 FindAt(int find) => pieces[find].T.position;
        internal float FindSize(int find) => pieces[find].T.localScale.x;
        internal bool HandShown => hand.gameObject.activeInHierarchy;
        // The arm that this bandage goes around, how much is wound, and where the arm is.
        internal (bool Shown, float Done, Vector3 At) ArmShown(int find) => wraps[find] == null ? default : (wraps[find].Arm.gameObject.activeInHierarchy, wraps[find].Done, wraps[find].Arm.position);
#endif
    }
}

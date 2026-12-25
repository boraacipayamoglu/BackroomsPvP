using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP
{
    // The things to find on one computer (decision 137): where they lie, at whose belt they hang, and the hands that use them, before the
    // eyes and at the bodies of the others. Only looks and sounds: the host decides (RoomFinds.cs, LanPlayerFinds.cs).
    // No saved look and no saved place changes.
    public sealed class FindView
    {
        private const float HandSeconds = 0.3f;           // the hand brings a find from the belt up into the picture
        private const float ViewSize = 0.5f;              // before the eyes, at half its size and distance (StoneRoomsView.cs)
        private const float BeltRound = 0.55f, BeltHigh = 0.85f, BeltSide = 90;      // at the right hip: it sticks out of the body from the front and from behind
        // In the view: the right hand below the picture, with a find in front of the eyes, and with the can at the mouth.
        private static readonly Vector3 Below = new Vector3(0.34f, -0.5f, 0.5f), Ready = new Vector3(0.17f, -0.2f, 0.52f), AtMouth = new Vector3(0.03f, -0.14f, 0.34f);
        // The stun gun before the eyes, up.
        private static readonly Vector3 Aimed = new Vector3(0.13f, -0.17f, 0.5f);
        // At a body: the can at the mouth, and the raised gun.
        private static readonly Vector3 MouthAtBody = new Vector3(0.05f, 1.5f, 0.57f), GunAtBody = new Vector3(0.14f, 1.42f, 0.62f), MuzzleAt = new Vector3(0, 0.045f, 0.18f);
        private const float TipFrom = 0.4f, TipSeconds = 0.3f, TipDegrees = 112;      // the can tips after it has opened: its bottom goes up, its top to the mouth

        private const ulong OnFloor = 1, OwnBelt = 2, AtBody = 100;

        private readonly FindSet set; private readonly StoneSet stones; private readonly FloorGateSet gates;
        private readonly GateView.Piece[] pieces;
        private readonly Transform hand;
        private readonly AudioSource[] sources = new AudioSource[Enum.GetValues(typeof(FindSound)).Length];
        private readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
        private bool shown; private ulong shownEyes = StoneBoard.Nobody;
        private int handFind = -1; private float handWay, tip;

        // A wedge in a gate, or on its way in or out: how far it still sticks out where it goes in, and how long it has been falling, broken.
        private sealed class Wedge { public bool Front, InGate; public float Out, Fell; }
        private readonly Wedge[] wedges;
        private const float WedgeFar = 0.16f, WedgePushed = 0.1f, PushFrom = 0.25f, PushSeconds = 0.25f, DriveSeconds = 0.05f, WindUp = 0.16f, FallSeconds = 0.46f, LieSeconds = 3;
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
            hand.name = "Find hand"; hand.gameObject.SetActive(false);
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
        // bodyOf: where a carrier's body stands, or null when it does not show in this picture. hands: what the own player does at a gate.
        public void Show(in FindBoard board, float dt, in StoneEyes eyes, Func<ulong, FindInHands> useOf, Func<ulong, Transform> bodyOf, (int Gate, GateAction Action, float Seconds) hands = default)
        {
            bool cut = !shown || eyes.Client != shownEyes;       // the picture jumps to other eyes: nothing glides
            shown = board.Active; shownEyes = eyes.Client;
            for (int find = 0; find < pieces.Length; find++) if (wraps[find] != null) ShowArm(find, board, dt, eyes, useOf, bodyOf, cut);
            ShowHand(board, dt, eyes, cut, eyes.Client != StoneBoard.Nobody && !eyes.Away ? useOf(eyes.Client) : default, hands);
            for (int find = 0; find < pieces.Length; find++) ShowFind(find, board, dt, eyes, useOf, bodyOf, cut);
        }

        // The right hand before the eyes: it brings the can from the belt, opens it and tips it at the mouth.
        private void ShowHand(in FindBoard board, float dt, in StoneEyes eyes, bool cut, in FindInHands use, in (int Gate, GateAction Action, float Seconds) hands)
        {
            // A wedge that is pulled out is still in its gate.
            bool pulls = hands.Action == GateAction.WedgeOut && !eyes.Away; int held = pulls ? board.InGate(hands.Gate) : board.Of(eyes.Client);
            bool uses = (use.Kind != FindKind.None || pulls) && held >= 0;
            if (uses) handFind = held;
            bool aims = handFind >= 0 && FindRules.KindOf(handFind) == FindKind.StunGun;
            handWay = cut || !board.Active || eyes.Away ? 0 : Mathf.MoveTowards(handWay, uses ? 1 : 0, dt / (aims ? FindRules.RaiseSeconds : HandSeconds));
            tip = handWay <= 0 || handFind >= 0 && FindRules.KindOf(handFind) != FindKind.Drink ? 0 : uses ? Smooth((use.Seconds - TipFrom) / TipSeconds) : Mathf.MoveTowards(tip, 0, dt / HandSeconds);
            Put(hand, handWay > 0);
            var view = eyes.View.rotation;
            hand.localScale = new Vector3(-ViewSize, ViewSize, ViewSize);
            if (handWay <= 0)
            {
                // A friend's hand winds around the own arm.
                handFind = -1;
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
                hand.SetPositionAndRotation(Vector3.Lerp(eyes.View.position + view * (Below * ViewSize), Roll(wrap).position + turn * Vector3.forward * (0.045f * ViewSize), Smooth(handWay)), turn);
                return;
            }
            if (aims) { hand.SetPositionAndRotation(eyes.View.position + view * (Vector3.Lerp(Below, Aimed, Smooth(handWay)) * ViewSize), view); return; }
            var at = Vector3.Lerp(Vector3.Lerp(Below, Ready, Smooth(handWay)), AtMouth, tip * Smooth(handWay));
            if (use.Kind == FindKind.Drink && tip >= 1) at += Vector3.up * (0.006f * Mathf.Sin(use.Seconds * 21));      // it swallows
            hand.SetPositionAndRotation(eyes.View.position + view * (at * ViewSize), view * OwnHand);
        }

        // The own right hand at a gate's rail: it brings the wedge, pushes it in and then knocks on it as a fist; or it takes hold of its end
        // and works it out.
        private void ShowWedgeHand(Wedge wedge, in StoneEyes eyes, bool uses, in (int Gate, GateAction Action, float Seconds) hands)
        {
            if (uses && hands.Gate >= 0 && gates != null)
            {
                bool near = gates.InFront(hands.Gate, eyes.View.position), pulls = hands.Action == GateAction.WedgeOut; float t = hands.Seconds;
                if (pulls) wedge.Out = (near == wedge.Front ? 1 : -1) * (0.15f * Smooth(t / GateRules.WedgeOutSeconds) + 0.006f * Mathf.Sin(t * 25));
                var pose = gates.WedgePose(hands.Gate, wedge.Front, wedge.Out);
                wedgeEnd = pose.position + pose.rotation * Vector3.forward * ((near == wedge.Front ? -1 : 1) * (FindSet.WedgeLength / 2 - (pulls ? 0.03f : 0)));
                wedgeBack = pulls ? 0 : Swing(t);
                wedgeAway = pose.rotation * Vector3.back * (near == wedge.Front ? 1 : -1);
            }
            Vector3 from = eyes.View.position + eyes.View.rotation * (Below * ViewSize), to = wedgeEnd + wedgeAway * wedgeBack; float way = Smooth(handWay), size = Mathf.Lerp(ViewSize, 1, way);
            hand.SetPositionAndRotation(Vector3.Lerp(from, to, way), Quaternion.LookRotation(Vector3.Lerp(to - from, -wedgeAway, 0.5f), eyes.View.rotation * Vector3.up));
            hand.localScale = new Vector3(-size, size, size);
            wedgeTravel = hand.position - to;
        }
        private Vector3 wedgeEnd, wedgeAway, wedgeTravel, wedgeStood; private float wedgeBack;     // travel: how far the hand still is from the wedge's place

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
            bool inHand = k == handFind && handWay > 0 && find.State == FindState.Belt && find.Carrier == eyes.Client;
            if (gates != null && (find.State == FindState.Gate || use.Kind == FindKind.Wedge))
            {
                int gate = find.State == FindState.Gate ? find.Gate : (int)use.For;
                bool own = k == handFind && handWay > 0 && find.State == FindState.Gate;       // the own hand pulls at it
                if (find.State == FindState.Gate) { wedge.Front = find.Front; if (!own) wedge.Out = 0; }
                else
                {
                    var body = find.Carrier == eyes.Client ? null : bodyOf(find.Carrier);
                    if (body != null || find.Carrier == eyes.Client) wedge.Front = gates.InFront(gate, body != null ? body.position : eyes.View.position);
                    wedge.Out = OutAt(use.Seconds);
                }
                var pose = gates.WedgePose(gate, wedge.Front, wedge.Out);
                wedge.InGate = find.State == FindState.Gate; wedge.Fell = 0;
                if (k == handFind) wedgeStood = pose.position;
                // The own hand brings it from below.
                if (inHand && handWay < 1) { Hold(pose.rotation); return true; }
                GateView.Go(piece, InRail + (ulong)gate, pose.position, pose.rotation, 1, dt, cut);
                return true;
            }
            if (inHand) { Hold(piece.T.rotation); wedge.InGate = false; return true; }        // and takes it down again
            void Hold(Quaternion turn) { piece.Place = OwnBelt; piece.Way = 1; Put(piece.T, true); piece.T.SetPositionAndRotation(wedgeStood + wedgeTravel, turn); piece.T.localScale = Vector3.one; }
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
            var use = find.State == FindState.Belt ? useOf(find.Carrier) : default; bool uses = use.Kind == FindKind.Bandage;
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
            var wrap = wraps[k];
            if (wrap != null && find.State == FindState.Gone) { piece.Place = 0; Put(piece.T, false); return; }       // all of it is around the arm
            if (wrap != null && find.State == FindState.Belt && !mine && wrap.Arm.gameObject.activeSelf && useOf(find.Carrier).Kind == kind)
            {
                // Around the arm of the friend who is seen, or around the own one.
                var roll = Roll(wrap);
                GateView.Go(piece, AtArm + find.Carrier, roll.position, roll.rotation, wrap.Arm.localScale.x, dt, cut);
            }
            else if (wedges[k] != null && ShowWedge(k, find, dt, eyes, useOf, bodyOf, cut)) { }
            else if (k == handFind && handWay > 0 && wedges[k] == null && (mine || find.State == FindState.Gone))
            {
                // In the hand before the eyes; an empty can goes down with it. Down there it is at the belt, out of the picture.
                piece.Place = OwnBelt; piece.Way = 1; Put(piece.T, true);
                piece.T.SetPositionAndRotation(hand.position - hand.forward * (0.045f * ViewSize), wrap != null ? Roll(wrap).rotation : eyes.View.rotation * Quaternion.Euler(-TipDegrees * tip, 0, 0));
                piece.T.localScale = Vector3.one * ViewSize;
            }
            else if (find.State == FindState.Gone) { piece.Place = 0; Put(piece.T, false); return; }
            else if (mine)
            {
                // At the own belt it is out of the picture.
                if (!eyes.Away) GateView.Go(piece, OwnBelt, eyes.View.position + eyes.View.rotation * (Below * ViewSize), eyes.View.rotation, ViewSize, dt, cut);
                if (eyes.Away || piece.Way >= 1) Put(piece.T, false);
            }
            else if (find.State == FindState.Belt)
            {
                var body = bodyOf(find.Carrier);
                if (body == null) { piece.Place = 0; Put(piece.T, false); return; }
                var use = useOf(find.Carrier); bool uses = use.Kind == kind;
                var side = Quaternion.Euler(0, BeltSide, 0) * Vector3.forward;
                if (uses && kind == FindKind.StunGun) GateView.Go(piece, AtBody + find.Carrier * 2 + 1, body.TransformPoint(GunAtBody), body.rotation, 1, dt, cut);
                else if (uses) GateView.Go(piece, AtBody + find.Carrier * 2 + 1, body.TransformPoint(MouthAtBody), body.rotation * Quaternion.Euler(-TipDegrees * Smooth((use.Seconds - TipFrom) / TipSeconds), 0, 0), 1, dt, cut);
                else GateView.Go(piece, AtBody + find.Carrier * 2, body.TransformPoint(side * BeltRound + Vector3.up * BeltHigh), body.rotation * AtBelt(kind, side), 1, dt, cut);
            }
            else
            {
                var pose = FindSet.OnFloor(kind, find.At, 25 + 70 * k);
                GateView.Go(piece, OnFloor, pose.position, pose.rotation, 1, dt, cut);
            }
            // It glows a little, but not in a dark room.
            bool unlit = stones.Dark(piece.T.position);
            if (unlit == piece.Unlit) return;
            piece.Unlit = unlit; piece.Look.SetPropertyBlock(unlit ? tint : null);
        }

        // The can stands in its loop; the roll lies flat against the hip; the wedge and the gun hang with their points down.
        private static Quaternion AtBelt(FindKind kind, Vector3 side) =>
            kind == FindKind.Drink ? Quaternion.identity : kind == FindKind.Bandage ? Quaternion.LookRotation(Vector3.down, side) * Quaternion.Euler(0, 0, 90) : Quaternion.LookRotation(Vector3.down, side);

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

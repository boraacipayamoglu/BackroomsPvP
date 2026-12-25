using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace BackroomsPvP
{
    // Whose eyes a computer's picture shows at the stone puzzle, and what that computer knows of that survivor.
    public struct StoneEyes
    {
        public ulong Client;         // StoneBoard.Nobody: a camera on a wall
        public Pose View;
        public ushort Colours;       // of the eight symbols, two bits each, or 0: not told
        public float Reach;          // 0 to 1: how far the hold at the fire is
        public float Hot;            // 1 to 0: how hot the hand still is
        public bool Away;            // the hands hold the paper map
        public HandMotion Hand;      // the right hand with a thing: which one, and how far up it is
        public bool Wanted;          // a thing, a lock or a wedge needs that hand: a bare one goes out of the picture
        public bool Down;            // no other right hand is in the picture: one at a lock, at a wedge or at a find may come up
    }

    // The fire room, the colour room and everything that survivors carry, on one computer (RoomStoneClues.cs). Only looks: the
    // board says what is where, and the eyes say what is in the hand before them and which symbols have a colour. No saved look
    // changes.
    public sealed class StoneRoomsView
    {
        private const float TakeSeconds = 0.25f, BackSeconds = 0.6f, HurrySeconds = 0.3f, CrumbleSeconds = 0.8f;
        // The middle of a paper in the hand before the eyes, drawn at half its size and distance: it looks the same and never
        // goes into a wall.
        private static readonly Vector3 InView = new Vector3(0.27f, -0.2f, 0.62f), Below = new Vector3(0.34f, -0.55f, 0.5f); private const float ViewSize = 0.5f;
        // The roll and the key from that place, in the view's directions.
        private static readonly Vector3 RollInHand = new Vector3(0.02f, -0.66f, 0.06f), KeyInHand = new Vector3(0.01f, -0.07f, -0.02f);
        private const float RollLower = 0.36f;           // the roll is long: below the picture it is this much lower
        private static readonly Quaternion RollTilt = Quaternion.Euler(14, 0, -10), KeyTilt = Quaternion.Euler(0, 25, 0);
        // A thing at the body, for everyone else: in the right hand, which holds it out to the side, so that it shows from behind too; or on its face.
        private static readonly Vector3 RollAtBody = new Vector3(0.68f, 0.75f, 0.1f), PaperAtBody = new Vector3(0.76f, 1.12f, 0.14f), KeyAtBody = new Vector3(0.72f, 1.08f, 0.12f),
            GlassesAtBody = new Vector3(0, 1.22f, 0.5f);
        // Not in the hand: the roll hangs across the back, a paper and the key at the belt, behind the finds.
        private static readonly Vector3 RollOnBack = new Vector3(0, 0.95f, -0.58f), PaperAtBelt = new Vector3(0.36f, 0.82f, -0.42f), KeyAtBelt = new Vector3(0.36f, 0.85f, -0.42f);
        private static readonly Quaternion OnBack = Quaternion.Euler(0, 0, 38), BesideBelt = Quaternion.Euler(0, 140, 0);
        private const float GlassesSize = 1.6f, FoldedSize = 0.6f;

        // A thing that goes from place to place: it moves from where it was.
        private sealed class Piece
        {
            public Transform T; public Renderer[] Looks; public ShadowCastingMode[] Shadows;
            public ulong Place; public bool Held, Unlit;
            public Vector3 From; public Quaternion FromTurn; public float FromSize = 1, Way = 1, Seconds = 1;
            public PaperPlace Look;          // a paper's look: waiting, burning or glowing
        }

        private readonly StoneSet set;
        private readonly Transform fire, hand, glassesCase;
        private readonly Piece[] papers = new Piece[StonePuzzleDeal.Symbols], keys;
        private readonly Piece roll, glasses;
        private readonly Renderer[] symbols = new Renderer[StonePuzzleDeal.Symbols];
        private readonly Mesh[] savedSymbols = new Mesh[StonePuzzleDeal.Symbols];
        private readonly Transform[] flames; private readonly Vector3[] flameSize;
        private readonly Light fireLight; private readonly Renderer skin;
        private readonly Color paperColour, paperGlow;
        private readonly MaterialPropertyBlock tint = new MaterialPropertyBlock(), dark = new MaterialPropertyBlock();
        private bool shown, symbolsKnown, handShown; private uint shownWall; private ushort shownColours;
        private ulong shownEyes = StoneBoard.Nobody;
        private float reach, bare, handSize, handUp; private Vector3 handAt; private int handPaper;     // bare: how far up the empty hand is
        private Func<ulong, byte> handOf;

        public StoneRoomsView(StoneSet set)
        {
            this.set = set;
            fire = set.Fire; hand = set.Hand; glassesCase = set.Glasses.Find("Case");
            for (int i = 0; i < papers.Length; i++) papers[i] = NewPiece(fire.Find("Paper " + i));
            for (int i = 0; i < symbols.Length; i++) { symbols[i] = set.Colours.Find("Symbol " + i).GetComponent<Renderer>(); savedSymbols[i] = symbols[i].GetComponent<MeshFilter>().sharedMesh; }
            roll = NewPiece(set.Sheet.Find("Roll")); glasses = NewPiece(set.Glasses);
            keys = new Piece[set.Places.Length];
            for (int i = 0; i < keys.Length; i++) keys[i] = NewPiece(set.Places[i].Find("Exit key"));
            var burning = fire.Find("Flames"); flames = new Transform[burning.childCount]; flameSize = new Vector3[flames.Length];
            for (int i = 0; i < flames.Length; i++) { flames[i] = burning.GetChild(i); flameSize[i] = flames[i].localScale; }
            fireLight = fire.Find("Light").GetComponent<Light>(); skin = hand.Find("Skin").GetComponent<Renderer>();
            paperColour = set.PaperWaiting.GetColor("_BaseColor"); paperGlow = set.PaperWaiting.GetColor("_EmissionColor");
            dark.SetColor("_EmissionColor", Color.black);
            Hide();
        }

        private static Piece NewPiece(Transform t)
        {
            var piece = new Piece { T = t, Looks = t.GetComponentsInChildren<Renderer>(true) };
            piece.Shadows = new ShadowCastingMode[piece.Looks.Length];
            for (int i = 0; i < piece.Looks.Length; i++) piece.Shadows[i] = piece.Looks[i].shadowCastingMode;
            return piece;
        }

        // Everything as the floor was saved.
        public void Dispose()
        {
            Hide();
            for (int i = 0; i < papers.Length; i++)
            {
                papers[i].Looks[0].sharedMaterial = set.PaperWaiting; papers[i].Looks[0].SetPropertyBlock(null); papers[i].Look = PaperPlace.Wall;
                papers[i].T.localPosition = StoneSet.PaperHome(i); papers[i].T.localRotation = Quaternion.identity; papers[i].T.localScale = Vector3.one;
                Put(papers[i].T, true);
            }
            for (int i = 0; i < symbols.Length; i++) { symbols[i].GetComponent<MeshFilter>().sharedMesh = savedSymbols[i]; symbols[i].sharedMaterial = set.WallWhite; Put(symbols[i].transform, true); }
            for (int i = 0; i < flames.Length; i++) { flames[i].localScale = flameSize[i]; flames[i].localRotation = Quaternion.identity; }
            fireLight.intensity = StoneSet.FireLight; skin.SetPropertyBlock(null); Put(glassesCase, true);
        }

        // No round: the fire burns; the papers, the symbols, the glasses and the hand show nowhere. StoneView hides the roll and
        // the keys.
        private void Hide()
        {
            foreach (var paper in papers) { Rest(paper); Put(paper.T, false); }
            foreach (var symbol in symbols) Put(symbol.transform, false);
            foreach (var key in keys) Rest(key);
            Rest(roll); Rest(glasses); Put(glasses.T, false); Put(hand, false);
            shown = symbolsKnown = handShown = false; reach = bare = 0; shownEyes = StoneBoard.Nobody;
        }

        private static void Put(Transform piece, bool show) { if (piece.gameObject.activeSelf != show) piece.gameObject.SetActive(show); }
        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        // The empty hand is in the picture: it comes back from the flames, or it is hot.
        internal bool BareHand => bare > 0;
        internal bool AtFire => reach > 0;
        // The rolled sheet is in the hand before the eyes.
        public bool HoldsRoll { get; private set; }

        // now: the host's clock. bodyOf: where a carrier's body stands, or null when it does not show in this picture. handOf: the thing in somebody's
        // right hand (HandRules).
        public void Show(in StoneBoard board, double now, float dt, in StoneEyes eyes, Func<ulong, Transform> bodyOf, Func<ulong, byte> handOf = null)
        {
            this.handOf = handOf; HoldsRoll = false;
            Flames((float)(now % 1000));
            if (!board.Active)
            {
                if (shown) Hide();
                return;
            }
            bool cut = !shown || eyes.Client != shownEyes;         // the picture jumps to other eyes: nothing glides
            shown = true; shownEyes = eyes.Client;
            ShowSymbols(board.Wall, eyes.Client != StoneBoard.Nobody && board.GlassesCarrier == eyes.Client ? eyes.Colours : (ushort)0);
            HoldHand(board, now, dt, eyes, cut);
            for (int i = 0; i < papers.Length; i++) ShowPaper(i, board.Papers[i], now, dt, eyes, bodyOf, cut);
            // The glasses are out of their case while somebody wears them.
            Put(glassesCase, board.GlassesCarrier == StoneBoard.Nobody);
            if (board.GlassesCarrier != StoneBoard.Nobody) Carry(glasses, StoneThing.Glasses, board.GlassesCarrier, dt, eyes, bodyOf, cut);
            else Lay(glasses, true, OnFloor, board.GlassesAt, Quaternion.identity, dt, cut);
            // The roll is away while its carrier rolls it out: StoneView draws that.
            bool rollingOut = board.Act == StoneAct.LayDown;
            if (board.SheetCarrier != StoneBoard.Nobody && !rollingOut) Carry(roll, StoneThing.Sheet, board.SheetCarrier, dt, eyes, bodyOf, cut);
            else Lay(roll, board.Lies(StoneThing.Sheet) && !rollingOut, OnFloor, board.SheetAt, Quaternion.identity, dt, cut);
            // Each stone wall has its own key: the one behind its pulled stone.
            for (int i = 0; i < keys.Length; i++)
            {
                bool here = board.Pipe == i + 1;
                if (here && board.KeyCarrier != StoneBoard.Nobody) Carry(keys[i], StoneThing.ExitKey, board.KeyCarrier, dt, eyes, bodyOf, cut);
                else Lay(keys[i], here && board.Lies(StoneThing.ExitKey), board.KeyInWall ? AtHome : OnFloor, board.KeyAt,
                    board.KeyInWall ? set.Places[i].rotation * Quaternion.Euler(0, 0, -20) : Quaternion.Euler(90, 0, 0), dt, cut);
            }
        }

        private const ulong AtHome = 1, Burning = 2, OnFloor = 3, OwnBelt = 4, InHand = 5;

        private void ShowSymbols(uint wall, ushort colours)
        {
            if (symbolsKnown && wall == shownWall && colours == shownColours) return;
            symbolsKnown = true; shownWall = wall; shownColours = colours;
            for (int slot = 0; slot < symbols.Length; slot++)
            {
                int symbol = (int)(wall >> slot * 3 & 7); var colour = (SymbolColour)(colours >> symbol * 2 & 3);
                symbols[slot].GetComponent<MeshFilter>().sharedMesh = set.WallSymbols[symbol];
                symbols[slot].sharedMaterial = colour == SymbolColour.Red ? set.WallRed : colour == SymbolColour.Blue ? set.WallBlue : set.WallWhite;
                Put(symbols[slot].transform, true);
            }
        }

        // The hand before the eyes, with a thing of the puzzle: at the flames while E is held there. From there it comes back empty. A hot hand is red, shakes and
        // cools, and an empty one stays in the picture for that long.
        private void HoldHand(in StoneBoard board, double now, float dt, in StoneEyes eyes, bool cut)
        {
            var carries = board.Carried(eyes.Client); int paper = board.CarriedPaper(eyes.Client);
            if (paper >= 0) handPaper = paper;
            bool free = eyes.Client != StoneBoard.Nobody && !eyes.Away, holds = eyes.Hand.Thing == HandRules.Puzzle && carries != StoneThing.None && carries != StoneThing.Glasses;
            // E may bring the paper up first. Then the hand hurries after it.
            float goes = holds ? Smooth(eyes.Reach) : 0;
            reach = cut ? goes : Mathf.MoveTowards(reach, goes, dt / (goes > reach ? HurrySeconds : BackSeconds));
            bool back = free && !holds && reach > 0, stays = back || free && !holds && eyes.Hot > 0 && eyes.Hand.Way <= 0 && !eyes.Wanted;
            bare = !free ? 0 : back || cut && stays ? 1 : Mathf.MoveTowards(bare, stays ? 1 : 0, dt / HandRules.HalfChange);
            float up = Mathf.Max(bare, eyes.Hand.Thing == HandRules.Puzzle ? eyes.Hand.Way : 0);
            handShown = free && up > 0; handUp = Smooth(up);
            Put(hand, handShown);
            if (!handShown) return;
            var view = eyes.View.rotation;
            handAt = Vector3.Lerp(eyes.View.position + view * (Below * ViewSize), Vector3.Lerp(eyes.View.position + view * (InView * ViewSize), fire.TransformPoint(StoneSet.InFire(handPaper)), reach), handUp);
            handSize = Mathf.Lerp(ViewSize, 1, reach);
            handAt += view * Shaking(eyes.Hot, now);
            hand.SetPositionAndRotation(handAt, view); hand.localScale = Vector3.one * handSize;
            Heat(skin, tint, eyes.Hot);
        }
        // A hot hand gets red and glows. A cool one keeps its material: the same skin with a find, with a paper and with nothing in it.
        private static readonly Color HotSkin = new Color(0.9f, 0.08f, 0.03f), HotGlow = new Color(0.7f, 0.06f, 0.02f).linear;
        internal static void Heat(Renderer skin, MaterialPropertyBlock block, float hot)
        {
            if (hot <= 0) { skin.SetPropertyBlock(null); return; }
            var cool = skin.sharedMaterial; block.SetColor("_BaseColor", Color.Lerp(cool.GetColor("_BaseColor"), HotSkin, hot));
            block.SetVector("_EmissionColor", Color.Lerp(cool.GetColor("_EmissionColor"), HotGlow, hot)); skin.SetPropertyBlock(block);      // as it is: a material keeps its glow in linear numbers
        }
        internal static Vector3 Shaking(float hot, double now)
        {
            float beat = (float)(now % 1000);
            return hot <= 0 ? Vector3.zero : new Vector3(Mathf.Sin(beat * 41), Mathf.Sin(beat * 53), 0) * (0.004f * hot);
        }

        private void Tint(Renderer look, Color colour, Color glowing)
        {
            tint.SetColor("_BaseColor", colour); tint.SetColor("_EmissionColor", glowing); look.SetPropertyBlock(tint);
        }

        // In the fire every paper looks the same until its seconds are over. Then it crumbles, or it comes back to its place on
        // the wall, glowing.
        private void ShowPaper(int i, in StonePaper paper, double now, float dt, in StoneEyes eyes, Func<ulong, Transform> bodyOf, bool cut)
        {
            var piece = papers[i];
            if (paper.Place == PaperPlace.Hand) Carry(piece, StoneThing.Paper, paper.Carrier, dt, eyes, bodyOf, cut);
            else Release(piece);
            bool inside = paper.Place == PaperPlace.Fire || paper.Place == PaperPlace.Burned;
            float since = Mathf.Max(0, (float)(now - paper.Since)), gone = paper.Place == PaperPlace.Burned ? (since - (float)FireRules.BurnSeconds) / CrumbleSeconds : 0;
            if (gone >= 1) { Put(piece.T, false); return; }
            if (inside)
            {
                var at = StoneSet.InFire(i) + new Vector3(Mathf.Sin(since * 9) * 0.012f, Mathf.Sin(since * 13) * 0.01f, 0) * (1 - gone);
                Go(piece, Burning, fire.TransformPoint(at), fire.rotation * StoneSet.FireTurn(i), 1, TakeSeconds, default, dt, cut);
                if (gone > 0) { piece.T.position -= fire.up * (StoneSet.PaperSize / 2 * gone); piece.T.localScale = new Vector3(1, Mathf.Max(0.01f, 1 - gone), 1); }
            }
            else if (paper.Place == PaperPlace.Floor) Go(piece, OnFloor, paper.At, Quaternion.Euler(90, paper.Turn, 0), 1, TakeSeconds, default, dt, cut);
            else if (paper.Place != PaperPlace.Hand) Go(piece, AtHome, fire.TransformPoint(StoneSet.PaperHome(i)), fire.rotation, 1, BackSeconds, fire.rotation * Vector3.back * 0.25f, dt, cut);
            // The hand goes with its paper, also while it takes it.
            else if (paper.Carrier == eyes.Client && handShown && eyes.Hand.Thing == HandRules.Puzzle) { hand.position = piece.T.position; hand.localScale = piece.T.localScale; }
            var look = piece.Looks[0]; var looks = inside ? PaperPlace.Fire : paper.Place == PaperPlace.Survived ? PaperPlace.Survived : PaperPlace.Wall;
            if (looks != piece.Look)
            {
                piece.Look = looks; look.SetPropertyBlock(null); piece.Unlit = false;
                look.sharedMaterial = inside ? set.PaperBurning : looks == PaperPlace.Survived ? set.PaperGlowing : set.PaperWaiting;
            }
            if (!inside) return;
            float burnt = Mathf.Clamp01(since / (float)FireRules.BurnSeconds);
            Tint(look, Color.Lerp(paperColour, Color.black, burnt), Color.Lerp(Color.Lerp(paperGlow, new Color(1, 0.35f, 0.06f), burnt * 1.5f), Color.black, gone));
        }

        // A thing that nobody carries: it lies there, or it shows nowhere.
        private void Lay(Piece piece, bool lies, ulong place, Vector3 at, Quaternion turn, float dt, bool cut)
        {
            Release(piece);
            if (lies) Go(piece, place, at, turn, 1, TakeSeconds, default, dt, cut); else Put(piece.T, false);
        }

        // A thing in somebody's hands: before these eyes, or at the carrier's body.
        private void Carry(Piece piece, StoneThing thing, ulong client, float dt, in StoneEyes eyes, Func<ulong, Transform> bodyOf, bool cut)
        {
            bool own = client == eyes.Client; var body = own ? null : bodyOf(client);
            if (own ? eyes.Away || thing == StoneThing.Glasses : body == null) { Put(piece.T, false); return; }
            if (own && !(handShown && eyes.Hand.Thing == HandRules.Puzzle))
            {
                // On its way to the own belt, out of the picture. The hand that held it is down there already. A thing that had not yet come into it glides on.
                if (piece.Place == unchecked(InHand + client * 3 + 1) && piece.Way >= 1) { piece.Place = OwnBelt; piece.Way = 1; }
                var low = OwnPose(thing, eyes.View.position + eyes.View.rotation * (Below * ViewSize), ViewSize, 0, 0, eyes.View.rotation);
                Go(piece, OwnBelt, low.position, low.rotation, ViewSize, TakeSeconds, default, dt, cut);
                if (piece.Way >= 1) Put(piece.T, false);
                return;
            }
            bool inHand = own || thing == StoneThing.Glasses || handOf != null && handOf(client) == HandRules.Puzzle;
            Vector3 at; Quaternion turn; float size = own ? handSize : thing == StoneThing.Glasses ? GlassesSize : 1;
            if (own)
            {
                var pose = OwnPose(thing, handAt, size, handUp, reach, eyes.View.rotation); at = pose.position; turn = pose.rotation;
            }
            else if (!inHand)
            {
                turn = body.rotation * (thing == StoneThing.Sheet ? OnBack : BesideBelt); if (thing == StoneThing.Paper) size = FoldedSize;
                at = body.TransformPoint(thing == StoneThing.Sheet ? RollOnBack : thing == StoneThing.Paper ? PaperAtBelt : KeyAtBelt);
            }
            else
            {
                turn = thing == StoneThing.Glasses ? body.rotation * Quaternion.Euler(0, 180, 0) : body.rotation;       // their front is towards -z
                at = body.TransformPoint(thing == StoneThing.Sheet ? RollAtBody : thing == StoneThing.Paper ? PaperAtBody : thing == StoneThing.Glasses ? GlassesAtBody : KeyAtBody);
            }
            if (!piece.Held) { piece.Held = true; foreach (var look in piece.Looks) look.shadowCastingMode = ShadowCastingMode.Off; }
            Go(piece, unchecked(InHand + client * 3 + (own ? 1ul : inHand ? 2ul : 0)), at, turn, size, TakeSeconds, default, dt, cut);
            // In a dark room only its own survivor sees it. StoneView lights the roll.
            if (thing == StoneThing.Sheet) HoldsRoll = own; else Unlight(piece, !own && set.Dark(piece.T.position));
        }

        private void Unlight(Piece piece, bool unlit)
        {
            if (piece.Unlit == unlit) return;
            piece.Unlit = unlit;
            foreach (var look in piece.Looks) look.SetPropertyBlock(unlit ? dark : null);
        }

        // A thing in the own hand, when that hand is at this place and this far up.
        private Pose OwnPose(StoneThing thing, Vector3 hand, float size, float up, float toFire, Quaternion view) => new Pose(
            hand + view * ((thing == StoneThing.Paper ? Vector3.zero : thing == StoneThing.Sheet ? RollInHand + Vector3.down * (RollLower * (1 - up)) : KeyInHand) * size),
            thing == StoneThing.Paper ? Quaternion.Slerp(view, fire.rotation * StoneSet.FireTurn(handPaper), toFire) : view * (thing == StoneThing.Sheet ? RollTilt : KeyTilt));

        // Nobody carries it: it has its own shadow again. On its way out of the hand it grows to its own size.
        private void Release(Piece piece)
        {
            if (!piece.Held) return;
            piece.Held = false; Unlight(piece, false);
            for (int i = 0; i < piece.Looks.Length; i++) piece.Looks[i].shadowCastingMode = piece.Shadows[i];
        }

        private void Rest(Piece piece) { Release(piece); piece.Place = 0; piece.T.localScale = Vector3.one; }

        private static void Go(Piece piece, ulong place, Vector3 at, Quaternion turn, float size, float seconds, Vector3 arc, float dt, bool cut)
        {
            bool was = piece.T.gameObject.activeSelf;
            if (piece.Place != place)
            {
                piece.Place = place; piece.Seconds = seconds; piece.Way = 0;
                piece.From = piece.T.position; piece.FromTurn = piece.T.rotation; piece.FromSize = piece.T.localScale.x;
            }
            if (cut || !was) piece.Way = 1;
            Put(piece.T, true);
            if (piece.Way < 1)
            {
                piece.Way = Mathf.MoveTowards(piece.Way, 1, dt / piece.Seconds);
                float t = Smooth(piece.Way);
                at = Vector3.Lerp(piece.From, at, t) + arc * Mathf.Sin(Mathf.PI * t); turn = Quaternion.Slerp(piece.FromTurn, turn, t); size = Mathf.Lerp(piece.FromSize, size, t);
            }
            piece.T.SetPositionAndRotation(at, turn); piece.T.localScale = Vector3.one * size;
        }

        private void Flames(float clock)
        {
            for (int i = 0; i < flames.Length; i++)
            {
                float high = 0.75f + 0.5f * Mathf.PerlinNoise(clock * 3.1f, i * 7.3f), wide = 0.85f + 0.3f * Mathf.PerlinNoise(clock * 2.3f, i * 5.1f + 40);
                flames[i].localScale = Vector3.Scale(flameSize[i], new Vector3(wide, high, 1));
                flames[i].localRotation = Quaternion.Euler(0, 0, (Mathf.PerlinNoise(clock * 2.7f, i * 3.7f + 80) - 0.5f) * 22);
            }
            fireLight.intensity = StoneSet.FireLight * (0.85f + 0.3f * Mathf.PerlinNoise(clock * 4, 0.5f));
        }

#if UNITY_EDITOR || DEBUG
        // For the test driver: what this computer shows.
        internal bool PaperShown(int paper) => papers[paper].T.gameObject.activeInHierarchy;
        internal Vector3 PaperAt(int paper) => papers[paper].T.position;
        internal float PaperSize(int paper) => papers[paper].T.localScale.x;
        internal bool PaperGlows(int paper) => papers[paper].Looks[0].sharedMaterial == set.PaperGlowing;
        internal bool SymbolShown(int slot) => symbols[slot].gameObject.activeInHierarchy;
        internal int SymbolDrawn(int slot) => Array.IndexOf(set.WallSymbols, symbols[slot].GetComponent<MeshFilter>().sharedMesh);
        internal SymbolColour ColourDrawn(int slot) => symbols[slot].sharedMaterial == set.WallRed ? SymbolColour.Red : symbols[slot].sharedMaterial == set.WallBlue ? SymbolColour.Blue : SymbolColour.White;
        internal bool GlassesShown => glasses.T.gameObject.activeInHierarchy;
        internal Vector3 GlassesAt => glasses.T.position;
        internal bool CaseShown => glassesCase.gameObject.activeInHierarchy;
        internal bool HandShown => hand.gameObject.activeInHierarchy;
        internal bool KeyShown => Array.Exists(keys, key => key.T.gameObject.activeInHierarchy);
        internal Vector3 KeyAt { get { var key = Array.Find(keys, k => k.T.gameObject.activeInHierarchy); return key != null ? key.T.position : default; } }
#endif
    }
}

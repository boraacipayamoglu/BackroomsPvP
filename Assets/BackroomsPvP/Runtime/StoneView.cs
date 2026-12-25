using System.Collections.Generic;
using UnityEngine;

namespace BackroomsPvP
{
    // The stone walls, the flat sheet and the trail on one computer, shown as the board says (RoomStonePuzzle.cs). While
    // somebody's hands are at the sheet it unrolls, the knife goes around a square, and the sheet is pulled up the wall and
    // pinned (Bora, 2026-12-20). Only looks: the host changes the board when the hold is complete, and letting go brings the
    // old look back. StoneRoomsView shows the rolled sheet and the exit key, wherever they are.
    public sealed class StoneView
    {
        private const float HalfSheet = StoneRules.SheetSize / 2, HalfSquare = StoneRules.SquareSize / 2;
        private const float PullPart = 0.8f, Pulls = 3;                          // the hanging: three pulls, then two pins
        private const float CutPart = 0.85f, LiftDegrees = 65;                   // the cutting: around the square, then it lifts out
        private const float SlideSeconds = 0.8f, TossSeconds = 0.4f, BendMin = 0.125f, BendMore = 0.17f, MarkY = 0.012f;
        private const int ScrapCount = StoneSet.Scraps;

        // A piece of the sheet: x, and from how far to how far below the sheet's top edge it goes. A sign keeps its size.
        private sealed class Piece { public Transform T; public float X, Top, Height, Z; public bool Sign; public int Column = -1, Row; }

        private readonly StoneSet set;
        private readonly Transform roll, flat, aim, knife, unroll;
        private readonly List<Piece> pieces = new List<Piece>();
        private readonly Transform[] cuts = new Transform[4], pins = new Transform[2], scraps = new Transform[ScrapCount];
        private readonly Transform[,] wallPieces;          // each wall's hidden pieces, in the order of StoneSet.HiddenPieces
        private readonly Piece[,] squares = new Piece[StonePuzzleDeal.Symbols, StonePuzzleDeal.Symbols];
        private bool marksLive;                  // a mark may show
        // What the sheet's pieces were last laid out for: a still sheet is not laid out again.
        private bool posed; private float posedUp, posedShown, posedP; private StoneAct posedAct; private ulong posedHoles; private Transform posedPlace;
        private int posedA, posedB; private Vector3 posedHands;
        private readonly Transform[] marks;
        private readonly double[] markUntil;
        private readonly Renderer[] sheetRenderers;
        private readonly Material[][] savedLooks;
        private readonly List<Material> copies = new List<Material>();
        private readonly List<Color> glow = new List<Color>();
        private readonly Material red, blue;
        private int nextMark;
        private float up;                        // 0 on the floor, 1 hanging
        private Piece tossed; private int tossedTo, scrapsUsed; private float tossTime;
        private ulong shownHoles; private bool holesKnown;
        private uint shownColumns, shownRows; private bool shownRed, stripsKnown;
        private int lit = -1;                    // 0 dark, 1 lit
        private bool rollInHand; private readonly MaterialPropertyBlock glows = new MaterialPropertyBlock();

        public StoneView(StoneSet set)
        {
            this.set = set;
            roll = set.Sheet.Find("Roll"); flat = set.Sheet.Find("Flat"); aim = flat.Find("Aim");
            knife = flat.Find("Knife"); unroll = flat.Find("Unroll");
            void Add(string name, float x, float y, float height, float z = 0, bool sign = false, int column = -1, int row = 0) =>
                pieces.Add(new Piece { T = flat.Find(name), X = x, Top = HalfSheet - y - height / 2, Height = height, Z = z, Sign = sign, Column = column, Row = row });
            float strip = HalfSheet - StoneRules.StripSize / 2;
            Add("Strip top", 0, strip, StoneRules.StripSize);
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
            {
                Add("Strip " + i, -strip, StoneSet.SquareMiddle(0, i).y, StoneRules.SquareSize);
                Add("Column symbol " + i, StoneSet.SquareMiddle(i, 0).x, strip, StoneRules.StripSize, -0.003f, true);
                Add("Row symbol " + i, -strip, StoneSet.SquareMiddle(0, i).y, StoneRules.SquareSize, -0.003f, true);
                for (int r = 0; r < StonePuzzleDeal.Symbols; r++)
                    Add("Square " + i + " " + r, StoneSet.SquareMiddle(i, r).x, StoneSet.SquareMiddle(i, r).y, StoneRules.SquareSize, 0, false, i, r);
            }
            foreach (var piece in pieces) if (piece.Column >= 0) squares[piece.Column, piece.Row] = piece;
            wallPieces = new Transform[set.Places.Length, StoneSet.HiddenPieces.Length];
            for (int i = 0; i < set.Places.Length; i++)
                for (int k = 0; k < StoneSet.HiddenPieces.Length; k++) wallPieces[i, k] = set.Places[i].Find(StoneSet.HiddenPieces[k]);
            for (int i = 0; i < cuts.Length; i++) cuts[i] = flat.Find("Cut " + i);
            for (int i = 0; i < pins.Length; i++) pins[i] = flat.Find("Pin " + i);
            for (int i = 0; i < scraps.Length; i++) scraps[i] = set.Sheet.Find("Scraps/Scrap " + i);
            marks = new Transform[set.Trail.childCount]; markUntil = new double[marks.Length];
            for (int i = 0; i < marks.Length; i++) marks[i] = set.Trail.GetChild(i);
            // The sheet glows with the light of its room, so this computer's sheet gets its own copies of the looks: the
            // saved ones stay as they are.
            sheetRenderers = set.Sheet.GetComponentsInChildren<Renderer>(true);
            savedLooks = new Material[sheetRenderers.Length][];
            var copyOf = new Dictionary<Material, Material>();
            Material Copy(Material saved)
            {
                if (saved == null) return null;
                if (copyOf.TryGetValue(saved, out var copy)) return copy;
                copy = new Material(saved) { name = saved.name };
                copyOf[saved] = copy; copies.Add(copy); glow.Add(saved.HasProperty("_EmissionColor") ? saved.GetColor("_EmissionColor") : Color.black);
                return copy;
            }
            for (int i = 0; i < sheetRenderers.Length; i++)
            {
                savedLooks[i] = sheetRenderers[i].sharedMaterials;
                var own = new Material[savedLooks[i].Length];
                // The frame around the square looked at keeps its glow in the dark.
                for (int m = 0; m < own.Length; m++) own[m] = sheetRenderers[i].transform == aim ? savedLooks[i][m] : Copy(savedLooks[i][m]);
                sheetRenderers[i].sharedMaterials = own;
            }
            red = Copy(set.Red); blue = Copy(set.Blue);
            Hide();
        }

        public void Dispose()
        {
            Hide();
            for (int i = 0; i < sheetRenderers.Length; i++) if (sheetRenderers[i] != null) sheetRenderers[i].sharedMaterials = savedLooks[i];
            RollInHand(false);
            foreach (var copy in copies) if (copy != null) { if (Application.isPlaying) Object.Destroy(copy); else Object.DestroyImmediate(copy); }
            copies.Clear();
        }

        // Everything as the floor was saved: no piece shows.
        private void Hide()
        {
            foreach (var piece in wallPieces) piece.gameObject.SetActive(false);
            roll.gameObject.SetActive(false); flat.gameObject.SetActive(false); aim.gameObject.SetActive(false);
            foreach (var scrap in scraps) scrap.gameObject.SetActive(false);
            foreach (var mark in marks) mark.gameObject.SetActive(false);
            for (int i = 0; i < markUntil.Length; i++) markUntil[i] = 0;
            up = 0; scrapsUsed = 0; tossed = null; holesKnown = false; stripsKnown = false; marksLive = false; posed = false;
        }

        // A mark of a cursed hand, on the monster's computer.
        public void Mark(Vector3 at, double clock)
        {
            marks[nextMark].position = at + Vector3.up * MarkY;
            markUntil[nextMark] = clock + StoneRules.TrailSeconds; marksLive = true;
            nextMark = (nextMark + 1) % marks.Length;
        }

        public int Marks(double clock) { int n = 0; foreach (double until in markUntil) if (until > clock) n++; return n; }
#if UNITY_EDITOR || DEBUG
        // How high over the floor of the map the highest of the live marks lies.
        internal float HighestMark(double clock)
        { float high = float.MinValue; for (int i = 0; i < marks.Length; i++) if (markUntil[i] > clock) high = Mathf.Max(high, marks[i].position.y - MarkY); return high; }
#endif

        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        // now: the host's clock. hands: where the survivor at the sheet stands. looked: what this computer's own survivor looks at.
        public void Show(in StoneBoard board, double now, float dt, Vector3? hands, StoneAim looked)
        {
            double clock = Time.timeAsDouble;
            if (marksLive)
            {
                marksLive = false;
                for (int i = 0; i < marks.Length; i++)
                {
                    float left = (float)(markUntil[i] - clock); bool show = board.Active && left > 0;
                    if (marks[i].gameObject.activeSelf != show) marks[i].gameObject.SetActive(show);
                    if (show) { marks[i].localScale = Vector3.one * Mathf.Clamp01(left / StoneRules.TrailFade); marksLive = true; }
                }
            }
            if (!board.Active)
            {
                if (holesKnown || stripsKnown || roll.gameObject.activeSelf || flat.gameObject.activeSelf) Hide();
                return;
            }
            // The wall: before the pipe is out all five look like their room's walls.
            for (int i = 0; i < set.Places.Length; i++)
            {
                bool here = board.Pipe == i + 1;
                Put(wallPieces[i, 0], here); Put(wallPieces[i, 1], here); Put(wallPieces[i, 2], here);
                Transform stone = wallPieces[i, 3], hole = wallPieces[i, 4];
                bool pulled = here && board.Solved;
                Put(stone, pulled); Put(hole, pulled);
                if (pulled)
                {
                    var middle = StoneSet.SquareMiddle(board.Column, board.Row) + Vector3.up * StoneSet.SheetMiddle;
                    stone.localPosition = new Vector3(Mathf.Clamp(middle.x, -0.8f, 0.8f), 0.09f, -0.45f); stone.localRotation = Quaternion.Euler(0, 25, 0);
                    hole.localPosition = new Vector3(middle.x, middle.y, StoneSet.HoleZ);
                }
            }
            if (!stripsKnown || shownColumns != board.Columns || shownRows != board.Rows || shownRed != board.RedIsColumns)
            {
                stripsKnown = true; shownColumns = board.Columns; shownRows = board.Rows; shownRed = board.RedIsColumns;
                for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
                {
                    Draw(flat.Find("Column symbol " + i), board.ColumnSymbol(i), board.RedIsColumns ? red : blue);
                    Draw(flat.Find("Row symbol " + i), board.RowSymbol(i), board.RedIsColumns ? blue : red);
                }
            }
            var place = board.Pipe > 0 ? set.Places[board.Pipe - 1] : null;
            var act = place != null ? board.Act : StoneAct.None;
            float p = act == StoneAct.None ? 0 : Mathf.Clamp01((float)(now - board.Began) / StoneRules.Seconds(act));
            if (roll.gameObject.activeSelf) Light(roll.position);
            // A square that has just been cut out lands beside the sheet.
            if (holesKnown && place != null)
                for (int bit = 0; bit < 64; bit++)
                    if ((board.Holes & 1ul << bit) != 0 && (shownHoles & 1ul << bit) == 0)
                    {
                        tossed = squares[bit % 8, bit / 8]; tossedTo = scrapsUsed++ % ScrapCount; tossTime = 0;
                        scraps[tossedTo].gameObject.SetActive(true);
                    }
            holesKnown = true; shownHoles = board.Holes;
            Put(aim, false);
            if (place == null || board.Sheet == SheetState.Away && act != StoneAct.LayDown)
            {
                Put(flat, false);
                up = 0; posed = false;
                return;
            }
            Put(flat, true);
            var pose = set.SheetPose(place, board.Sheet == SheetState.Hanging);
            flat.SetPositionAndRotation(pose.position, pose.rotation);
            Light(place.TransformPoint(0, 0, -1));
            if (board.Sheet == SheetState.Away) { up = 0; Pose(board, place, StoneRules.SheetSize * Smooth(p), p, act, hands); return; }
            float rest = board.Sheet == SheetState.Hanging ? 1 : 0;
            if (act == StoneAct.HangUp) { float pull = Mathf.Min(p / PullPart, 1) * Pulls, whole = Mathf.Min(Mathf.Floor(pull), Pulls - 1); up = (whole + Smooth(pull - whole)) / Pulls; }
            else if (act == StoneAct.TakeDown) up = 1 - Smooth((p - 0.2f) / 0.8f);
            else up = Mathf.MoveTowards(up, rest, dt / SlideSeconds);
            Pose(board, place, StoneRules.SheetSize, p, act, hands);
            Toss(place, dt);
            bool frame = (looked.Act == StoneAct.Cut || looked.Act == StoneAct.Pull) && Mathf.Abs(up - rest) < 0.001f;
            Put(aim, frame);
            if (frame) aim.localPosition = StoneSet.SquareMiddle(looked.A, looked.B) + Vector3.back * 0.006f;
        }

        private static void Put(Transform piece, bool show) { if (piece.gameObject.activeSelf != show) piece.gameObject.SetActive(show); }

        private static void Draw(Transform sign, int symbol, Material colour, Mesh[] symbols)
        {
            sign.GetComponent<MeshFilter>().sharedMesh = symbols[symbol];
            sign.GetComponent<Renderer>().sharedMaterial = colour;
        }

        private void Draw(Transform sign, int symbol, Material colour) => Draw(sign, symbol, colour, set.Symbols);

        // The sheet glows with the light of its room: in a dark room only the flashlight shows it.
        private void Light(Vector3 at)
        {
            int now = set.Dark(at) ? 0 : 1;
            if (now == lit) return;
            lit = now;
            for (int i = 0; i < copies.Count; i++)
                if (copies[i].HasProperty("_EmissionColor")) copies[i].SetColor("_EmissionColor", now == 0 ? Color.black : glow[i]);
        }

        // The roll in the hand before the eyes: that survivor sees it in a dark room too.
        public void RollInHand(bool before)
        {
            if (before == rollInHand) return;
            rollInHand = before;
            foreach (var look in roll.GetComponentsInChildren<Renderer>(true))
            {
                var looks = look.sharedMaterials;
                for (int m = 0; m < looks.Length; m++)
                {
                    int copy = before ? copies.IndexOf(looks[m]) : -1;
                    if (copy >= 0) glows.SetVector("_EmissionColor", glow[copy]);        // as it is: a material keeps its glow in linear numbers
                    look.SetPropertyBlock(copy >= 0 ? glows : null, m);
                }
            }
        }

        // Where the sheet is at this distance above the bend at the wall's foot (below 0: on the floor, away from the wall).
        private static Vector2 Along(float way, float bend)
        {
            if (way < 0) return new Vector2(StoneSet.LyingY, StoneSet.HangingZ - bend + way);
            float arc = bend * Mathf.PI / 2;
            if (way > arc) return new Vector2(StoneSet.LyingY + bend + way - arc, StoneSet.HangingZ);
            float angle = way / bend;
            return new Vector2(StoneSet.LyingY + bend * (1 - Mathf.Cos(angle)), StoneSet.HangingZ - bend + bend * Mathf.Sin(angle));
        }

        // shown: how much of the sheet is unrolled, from its top edge.
        private void Pose(in StoneBoard board, Transform place, float shown, float p, StoneAct act, Vector3? hands)
        {
            var handsAt = act == StoneAct.Cut && hands.HasValue ? hands.Value : Vector3.zero;
            if (posed && posedUp == up && posedShown == shown && posedP == p && posedAct == act && posedHoles == board.Holes && posedPlace == place &&
                posedA == board.A && posedB == board.B && posedHands == handsAt) return;
            posed = true; posedUp = up; posedShown = shown; posedP = p; posedAct = act; posedHoles = board.Holes; posedPlace = place;
            posedA = board.A; posedB = board.B; posedHands = handsAt;
            float bend = BendMin + BendMore * Mathf.Sin(Mathf.PI * up);
            // The way the top edge has gone: from its place on the floor up to the top of the hanging sheet.
            float top = Mathf.Lerp(0, bend * Mathf.PI / 2 + StoneSet.SheetMiddle + HalfSheet - StoneSet.LyingY - bend, up);
            foreach (var piece in pieces)
            {
                float end = Mathf.Min(piece.Top + piece.Height, shown);
                bool show = piece.Sign ? piece.Top + piece.Height <= shown + 0.001f : end > piece.Top + 0.002f;
                if (piece.Column >= 0 && board.IsCut(piece.Column, piece.Row)) show = false;
                Put(piece.T, show);
                if (!show) continue;
                Vector2 a = Along(top - piece.Top, bend), b = Along(top - end, bend);
                var rise = new Vector3(0, a.x - b.x, a.y - b.y);
                var turn = Quaternion.LookRotation(Vector3.Cross(Vector3.right, rise), rise);
                var at = new Vector3(piece.X, (a.x + b.x) / 2, (a.y + b.y) / 2) + turn * Vector3.forward * piece.Z;
                piece.T.SetPositionAndRotation(place.TransformPoint(at), place.rotation * turn);
                piece.T.localScale = piece.Sign ? Vector3.one : new Vector3(1, rise.magnitude / piece.Height, 1);
            }
            bool rolling = act == StoneAct.LayDown;
            Put(unroll, rolling);
            if (rolling)
            {
                float thick = Mathf.Lerp(1, 0.35f, shown / StoneRules.SheetSize);
                unroll.localScale = new Vector3(1, thick, thick);
                unroll.localPosition = new Vector3(0, HalfSheet - shown, -0.07f * thick);
            }
            for (int i = 0; i < pins.Length; i++)
            {
                // Going up: 0 to 1 while the pin is pushed in. Coming down, they go one after the other.
                float from = PullPart + 0.1f * i, into = act == StoneAct.HangUp ? (p - from) / 0.1f : act == StoneAct.TakeDown ? (p < 0.1f * (i + 1) ? 1 : 0) : up >= 0.999f ? 1 : 0;
                Put(pins[i], into > 0);
                pins[i].SetPositionAndRotation(place.TransformPoint((i == 0 ? -1 : 1) * 0.94f, StoneSet.SheetMiddle + 0.94f, StoneSet.HangingZ - 0.25f * (1 - Smooth(into))), place.rotation);
            }
            Knife(act == StoneAct.Cut ? p : -1, board.A, board.B, hands);
        }

        // Around the square, one side after the other, with a short stop at each corner; then the square lifts out.
        private void Knife(float p, int column, int row, Vector3? hands)
        {
            bool cutting = p >= 0;
            float way = Mathf.Clamp(p / CutPart, 0, 1) * 4;
            for (int i = 0; i < cuts.Length; i++)
            {
                float length = Smooth(way - i) * StoneRules.SquareSize;
                bool show = cutting && length > 0.001f;
                Put(cuts[i], show);
                if (!show) continue;
                Corner(i, column, row, out var from, out var along);
                cuts[i].localPosition = from + Vector3.back * 0.004f;
                cuts[i].localRotation = Quaternion.FromToRotation(Vector3.right, along);
                cuts[i].localScale = new Vector3(length, 1, 1);
            }
            Put(knife, cutting && p < CutPart);
            if (!cutting) return;
            int side = Mathf.Min((int)way, 3);
            Corner(side, column, row, out var start, out var direction);
            float saw = Mathf.Sin(p * 110) * 0.008f;
            knife.localPosition = start + direction * (Smooth(way - side) * StoneRules.SquareSize + saw) + Vector3.back * (0.004f + Mathf.Abs(saw));
            // The grip leans towards the survivor, wherever they stand.
            Vector3 hand = hands.HasValue ? flat.InverseTransformPoint(hands.Value) - knife.localPosition : Vector3.down; hand.z = 0;
            if (hand.sqrMagnitude < 1e-6f) hand = Vector3.down;
            knife.localRotation = Quaternion.FromToRotation(Vector3.up, hand.normalized * 0.8f + Vector3.back * 0.6f);
            float lift = Smooth((p - CutPart) / (1 - CutPart)) * LiftDegrees;
            if (lift <= 0) return;
            var square = squares[column, row].T;
            square.localRotation = Quaternion.Euler(lift, 0, 0);
            square.localPosition = StoneSet.SquareMiddle(column, row) + Vector3.up * HalfSquare + square.localRotation * Vector3.down * HalfSquare;
        }

        private static void Corner(int side, int column, int row, out Vector3 from, out Vector3 along)
        {
            along = side == 0 ? Vector3.right : side == 1 ? Vector3.down : side == 2 ? Vector3.left : Vector3.up;
            var across = side == 0 ? Vector3.up : side == 1 ? Vector3.right : side == 2 ? Vector3.down : Vector3.left;
            from = StoneSet.SquareMiddle(column, row) + (across - along) * HalfSquare;
        }

        private void Toss(Transform place, float dt)
        {
            if (tossed == null) return;
            tossTime += dt;
            float t = Smooth(tossTime / TossSeconds);
            Vector3 from = new Vector3(tossed.X, StoneSet.LyingY, -StoneSet.LyingGap - tossed.Top), to = new Vector3(1.2f, StoneSet.LyingY, -0.6f - 0.35f * tossedTo);
            scraps[tossedTo].SetPositionAndRotation(place.TransformPoint(Vector3.Lerp(from, to, t) + Vector3.up * (0.35f * Mathf.Sin(Mathf.PI * t))),
                place.rotation * Quaternion.Euler(90, 0, 0) * Quaternion.Euler(Mathf.Lerp(LiftDegrees, 0, t), 0, (20 + 25 * tossedTo) * t));
            if (t >= 1) tossed = null;
        }

#if UNITY_EDITOR || DEBUG
        // For the test driver: what this computer shows.
        internal bool Shows(int place, string piece) => wallPieces[place, System.Array.IndexOf(StoneSet.HiddenPieces, piece)].gameObject.activeInHierarchy;
        internal bool RollShown => roll.gameObject.activeInHierarchy;
        internal Vector3 RollAt => roll.position;
        internal bool FlatShown => flat.gameObject.activeInHierarchy;
        internal float Up => up;
        internal bool SquareShown(int column, int row) => flat.Find("Square " + column + " " + row).gameObject.activeInHierarchy;
        internal bool KeyShown(int place) => Shows(place, "Exit key");
#endif
    }
}

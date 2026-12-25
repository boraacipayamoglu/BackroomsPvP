using UnityEngine;

namespace BackroomsPvP
{
    // What a survivor's E would do at the stone puzzle, and the line that says it.
    public struct StoneAim
    {
        public StoneAct Act; public int A, B;
        public StoneThing Thing;         // a thing that a press of E takes
        public int Paper;                // which paper, when Thing is one
        public PipeMouth Knock;          // the end of a pipe that a press of E knocks on
        public int Key;                  // the gate key that a press of E takes, plus one (LanPlayerKeys.cs)
        public int Find;                 // the find that a press of E takes, plus one (LanPlayerFinds.cs)
        public int Put;                  // with a full belt: the find that stays here for it
        public float Distance;           // along the look to a thing that lies there or to the end of a pipe
        public string Line;
        public ushort Wish => StoneRules.Pack(Act, A, B);
    }

    // The pieces of the stone puzzle on a saved floor (Docs/StonePuzzlePlan.md), as FloorOneDraft built them, and where a
    // survivor's look meets them. At a wall place x goes to the right and y up for somebody who looks at the wall, and z
    // goes into the wall. Nothing here has a collider and nothing here knows the deal: the host does (RoomStonePuzzle.cs).
    public sealed partial class StoneSet : MonoBehaviour
    {
        public const float WallHalf = 1.5f, WallTop = 2.4f, SheetMiddle = 1.2f, HangingZ = -0.075f, HoleZ = -0.066f, KeyZ = -0.1f;
        public const float LyingY = 0.012f, LyingGap = 0.2f, PipeX = 1.25f, ExitLook = 2.5f, Slack = 0.3f;
        public const int Scraps = 4;                    // cut-out squares that lie beside the sheet
        public static readonly string[] HiddenPieces = { "Pipe", "Stones", "Rubble", "Stone", "Hole", "Exit key" };

        public Transform[] Places = new Transform[0];   // the five walls
        public string[] PlaceNames = new string[0];     // their rooms, for the host's test key
        public Transform Sheet;                         // Roll, Flat and Scraps
        public Transform Trail;                         // the marks of a cursed hand
        public Vector3[] Spots = new Vector3[0];        // where the glasses and the sheet can lie, in this object's coordinates
        public string[] SpotNames = new string[0];      // their rooms, for the host's test key
        public Mesh[] Symbols = new Mesh[0];
        public Material Red, Blue;
        public Rect[] DarkRooms = new Rect[0];          // x and z in this object's coordinates

        public bool IsValid
        {
            get
            {
                if (Places == null || Places.Length != StonePuzzleDeal.Places || Sheet == null || Trail == null || Spots == null ||
                    Spots.Length != StoneRules.Spots || SpotNames == null || SpotNames.Length != Spots.Length || PlaceNames == null || PlaceNames.Length != Places.Length || Symbols == null || Symbols.Length != StonePuzzleDeal.Symbols || Red == null || Blue == null ||
                    DarkRooms == null || Trail.childCount != StoneRules.TrailSize) return false;
                foreach (var place in Places)
                {
                    if (place == null || !place.IsChildOf(transform)) return false;
                    foreach (string piece in HiddenPieces) if (place.Find(piece) == null) return false;
                }
                foreach (var symbol in Symbols) if (symbol == null) return false;
                // Every piece that StoneView moves.
                var flat = Sheet.Find("Flat");
                if (!Sheet.IsChildOf(transform) || !Trail.IsChildOf(transform) || Sheet.Find("Roll") == null || flat == null) return false;
                foreach (string piece in new[] { "Knife", "Aim", "Unroll", "Strip top", "Cut 0", "Cut 1", "Cut 2", "Cut 3", "Pin 0", "Pin 1" })
                    if (flat.Find(piece) == null) return false;
                for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
                {
                    if (flat.Find("Strip " + i) == null || flat.Find("Column symbol " + i) == null || flat.Find("Row symbol " + i) == null) return false;
                    for (int r = 0; r < StonePuzzleDeal.Symbols; r++) if (flat.Find("Square " + i + " " + r) == null) return false;
                }
                for (int i = 0; i < Scraps; i++) if (Sheet.Find("Scraps/Scrap " + i) == null) return false;
                return RoomsValid;
            }
        }

        public Vector3 Spot(int spot) => transform.TransformPoint(Spots[spot]);

        public bool Dark(Vector3 world)
        {
            var at = transform.InverseTransformPoint(world);
            foreach (var room in DarkRooms) if (room.Contains(new Vector2(at.x, at.z))) return true;
            return false;
        }

        // The middle of a square on the flat sheet, from the sheet's middle: column 0 on the left, row 0 at the top.
        public static Vector3 SquareMiddle(int column, int row) => new Vector3(
            -StoneRules.SheetSize / 2 + StoneRules.StripSize + (column + 0.5f) * StoneRules.SquareSize,
            StoneRules.SheetSize / 2 - StoneRules.StripSize - (row + 0.5f) * StoneRules.SquareSize, 0);

        // Where the flat sheet is: on the floor with its top at the wall, or on the wall over the stones.
        public Pose SheetPose(Transform place, bool hanging) => hanging ?
            new Pose(place.TransformPoint(0, SheetMiddle, HangingZ), place.rotation) :
            new Pose(place.TransformPoint(0, LyingY, -LyingGap - StoneRules.SheetSize / 2), place.rotation * Quaternion.Euler(90, 0, 0));

        // Where the pulled stone's key lies in its hole.
        public Vector3 KeyInWall(Transform place, int column, int row)
        {
            var middle = SquareMiddle(column, row) + Vector3.up * SheetMiddle;
            return place.TransformPoint(middle.x, middle.y, KeyZ);
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // Where the view line meets a plane, in the plane's own coordinates; only from its front (z below 0).
        private static bool Hit(Pose plane, Ray view, out Vector3 at)
        {
            var back = Quaternion.Inverse(plane.rotation);
            Vector3 from = back * (view.origin - plane.position), to = back * view.direction;
            at = default;
            if (from.z >= 0 || to.z < 1e-4f) return false;
            at = from - to * (from.z / to.z);
            return true;
        }

        private static Vector3 Out(Pose plane, Vector3 at) => plane.position + plane.rotation * at;

        // Nothing solid between the eye and a point (the last 3 cm do not count: a point can lie on a wall).
        public static bool Clear(Vector3 eye, Vector3 point)
        {
            var way = point - eye;
            float length = way.magnitude - 0.03f;
            return length <= 0 || !Physics.Raycast(eye, way.normalized, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        // The body within reach of this part of the wall, on its side, and the view line on it.
        private static bool AtWall(Transform wall, float half, float top, Ray view, Vector3 feet, float slack)
        {
            var b = wall.InverseTransformPoint(feet);
            if (b.z >= 0 || new Vector2(Mathf.Max(0, Mathf.Abs(b.x) - half), b.z).magnitude > StoneRules.Reach + slack) return false;
            var plane = new Pose(wall.position, wall.rotation);
            return Hit(plane, view, out var at) && Mathf.Abs(at.x) <= half + slack && at.y >= 0 && at.y <= top + slack && Clear(view.origin, Out(plane, at));
        }

        // While the sheet is rolled out, pulled up or taken down, the eyes may follow it: they stay on the floor in front
        // of the stones or on their wall.
        private static bool AtStones(Transform place, Ray view, Vector3 feet, float slack)
        {
            var b = place.InverseTransformPoint(feet);
            if (b.z >= 0 || b.z < -StoneRules.SheetReach - LyingGap - slack || Mathf.Abs(b.x) > WallHalf + StoneRules.Reach + slack) return false;
            Vector3 from = place.InverseTransformPoint(view.origin), to = place.InverseTransformDirection(view.direction);
            if (to.y < -1e-4f)
            {
                var floor = from - to * (from.y / to.y);
                if (Mathf.Abs(floor.x) <= WallHalf + slack && floor.z <= 0 && floor.z >= -StoneRules.SheetSize - 2 * LyingGap - slack)
                    return Clear(view.origin, place.TransformPoint(floor));
            }
            var plane = new Pose(place.position, place.rotation);
            return Hit(plane, view, out var wall) && Mathf.Abs(wall.x) <= WallHalf + slack && wall.y >= 0 && wall.y <= WallTop + 0.2f + slack &&
                Clear(view.origin, Out(plane, wall));
        }

        // Where the view line meets the flat sheet, from its middle; false beside it, out of reach or behind something.
        private bool OnSheet(in StoneBoard board, Ray view, Vector3 feet, float slack, out Vector3 on)
        {
            on = default;
            if (board.Pipe == 0 || board.Sheet == SheetState.Away) return false;
            var plane = SheetPose(Places[board.Pipe - 1], board.Sheet == SheetState.Hanging);
            float half = StoneRules.SheetSize / 2 + slack;
            return Hit(plane, view, out on) && Mathf.Abs(on.x) <= half && Mathf.Abs(on.y) <= half &&
                Flat(Out(plane, on) - feet) <= StoneRules.SheetReach + slack && Clear(view.origin, Out(plane, on));
        }

        // The view line on the exit door's leaf, from within reach.
        private static bool AtExit(Transform exit, Ray view, Vector3 feet, float slack) =>
            exit != null && exit.gameObject.activeInHierarchy &&
            Physics.Raycast(view, out var hit, ExitLook, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
            hit.collider.transform.IsChildOf(exit) && Flat(hit.point - feet) <= StoneRules.Reach + slack;

        private static Bounds BoundsOf(in StoneBoard board, StoneThing thing, int paper) =>
            thing == StoneThing.Sheet ? new Bounds(board.SheetAt + Vector3.up * 0.4f, new Vector3(0.4f, 0.9f, 0.4f)) :
            thing == StoneThing.Glasses ? new Bounds(board.GlassesAt + Vector3.up * 0.17f, new Vector3(0.42f, 0.4f, 0.42f)) :
            thing == StoneThing.Paper ? new Bounds(board.Papers[paper].At, new Vector3(0.36f, 0.2f, 0.36f)) : new Bounds(board.KeyAt, Vector3.one * 0.32f);

        public static string NameOf(StoneThing thing) => thing == StoneThing.Sheet ? "the rolled sheet" : thing == StoneThing.ExitKey ? "the exit key" :
            thing == StoneThing.Glasses ? "the glasses" : thing == StoneThing.Paper ? "the paper" : "nothing";

        // A thing that a press of E can take, under the view line and within reach; the distance along the line, or -1. It lies
        // somewhere, or it is a paper on the wall over the fire.
        public float Sees(in StoneBoard board, StoneThing thing, Ray view, Vector3 feet, float slack, int paper = 0)
        {
            if (thing == StoneThing.Paper && board.Active && board.Papers[paper].Place == PaperPlace.Wall)
                return AtFire(view, feet, slack, out var on) && OnPaper(paper, on, slack) ? Vector3.Distance(view.origin, Fire.TransformPoint(on)) : -1;
            return board.Lies(thing, paper) ? Under(BoundsOf(board, thing, paper), view, feet, slack) : -1;
        }

        // A small thing under the view line, within reach and with nothing in between; the distance along the line, or -1.
        internal static float Under(Bounds thing, Ray view, Vector3 feet, float slack)
        {
            var wide = thing; wide.Expand(slack * 2);
            return wide.IntersectRay(view, out float distance) && Flat(thing.center - feet) <= StoneRules.Reach + slack && Clear(view.origin, thing.center) ?
                Mathf.Max(0, distance) : -1;
        }

        // How far the view line passes from the middle of a thing. Where dropped things lie close together, the nearest is meant.
        internal static float Off(Ray view, Vector3 middle) => Vector3.Cross(view.direction, middle - view.origin).magnitude;
        internal static float Off(in StoneBoard board, StoneThing thing, int paper, Ray view) => Off(view, BoundsOf(board, thing, paper).center);

        // What E would do for a survivor who looks along this line. holding: the act the survivor's hands are in. exit: the
        // exit door's leaf. now: the host's clock, for the stones that are stuck. hot: the seconds the survivor's hand is hot.
        public StoneAim Aim(in StoneBoard board, StoneThing carrying, StoneAct holding, Ray view, Vector3 feet, Transform exit, double now, double hot = 0)
        {
            if (!board.Active) return default;
            var place = board.Pipe > 0 ? Places[board.Pipe - 1] : null;
            if ((holding == StoneAct.LayDown || holding == StoneAct.HangUp || holding == StoneAct.TakeDown) && place != null && AtStones(place, view, feet, 0))
                return new StoneAim { Act = holding, Line = LineOf(holding) };
            // Things that lie around come first: they are small, and what is behind them is not.
            var best = default(StoneAim); float nearest = float.MaxValue;
            for (var thing = StoneThing.Sheet; thing <= StoneThing.Paper; thing++)
                for (int paper = 0; paper < (thing == StoneThing.Paper ? StonePuzzleDeal.Symbols : 1); paper++)
                {
                    float distance = board.Lies(thing, paper) ? Sees(board, thing, view, feet, 0, paper) : -1;
                    if (distance < 0 || distance >= nearest) continue;
                    nearest = distance;
                    best = TakeAim(thing, paper, carrying); best.Distance = distance;
                }
            // The end of a pipe is as small, and free hands can knock on it.
            if (holding == StoneAct.None)
            {
                var knock = PipeAim(board, view, feet, true, out float metal);
                knock.Distance = metal;
                if (metal < nearest) return knock;
            }
            if (best.Line != null) return best;
            if (board.Sheet != SheetState.Away)
            {
                if (OnSheet(board, view, feet, 0, out var on)) return board.Solved ? default : SheetAim(board, on, now);
            }
            else if (place != null && AtWall(place, WallHalf, WallTop, view, feet, 0))
                return carrying == StoneThing.Sheet ? new StoneAim { Act = StoneAct.LayDown, Line = LineOf(StoneAct.LayDown) } :
                    new StoneAim { Line = "Rough stones. The big sheet belongs here." };
            if (place == null)
                for (int i = 0; i < Places.Length; i++)
                    if (AtWall(Places[i], WallHalf, WallTop, view, feet, 0)) return new StoneAim { Act = StoneAct.Search, A = i, Line = LineOf(StoneAct.Search) };
            var fire = FireAim(board, carrying, view, feet, hot);
            if (fire.Line != null) return fire;
            if (!board.ExitOpen && AtExit(exit, view, feet, 0))
                return carrying == StoneThing.ExitKey ? new StoneAim { Act = StoneAct.OpenExit, Line = LineOf(StoneAct.OpenExit) } :
                    new StoneAim { Line = "The exit door. It needs the exit key." };
            return default;
        }

        public static string LineOf(StoneAct act) =>
            act == StoneAct.Search ? "Hold E to search the wall" : act == StoneAct.LayDown ? "Hold E to lay the sheet down" :
            act == StoneAct.Cut ? "Hold E to cut out this square" : act == StoneAct.HangUp ? "Hold E to hang the sheet up" :
            act == StoneAct.TakeDown ? "Hold E to take the sheet down" : act == StoneAct.Pull ? "Hold E to pull the stone" :
            act == StoneAct.OpenExit ? "Hold E to open the exit" : act == StoneAct.PutPaper ? "Hold E to put the paper into the fire" : "";

        private static StoneAim SheetAim(in StoneBoard board, Vector3 on, double now)
        {
            float half = StoneRules.SheetSize / 2;
            int column = Mathf.FloorToInt((on.x + half - StoneRules.StripSize) / StoneRules.SquareSize);
            int row = Mathf.FloorToInt((half - StoneRules.StripSize - on.y) / StoneRules.SquareSize);
            bool strip = column < 0 || row < 0;
            column = Mathf.Clamp(column, 0, StonePuzzleDeal.Symbols - 1); row = Mathf.Clamp(row, 0, StonePuzzleDeal.Symbols - 1);
            if (board.Sheet == SheetState.OnFloor)
            {
                if (strip) return board.Holes != 0 ? new StoneAim { Act = StoneAct.HangUp, Line = LineOf(StoneAct.HangUp) } :
                    new StoneAim { Line = "The edge of the sheet. Cut out a square first." };
                if (board.CanCut(column, row)) return new StoneAim { Act = StoneAct.Cut, A = column, B = row, Line = LineOf(StoneAct.Cut) };
                return new StoneAim { Line = board.CutThisTime ? "One square at a time. Look at the edge of the sheet to hang it up." : "This square is already cut out." };
            }
            if (strip || !board.IsCut(column, row)) return new StoneAim { Act = StoneAct.TakeDown, Line = LineOf(StoneAct.TakeDown) };
            double stuck = board.StuckUntil - now;
            return stuck > 1e-9 ? new StoneAim { Line = "The stones are stuck for " + Mathf.CeilToInt((float)stuck) + " s." } :
                new StoneAim { Act = StoneAct.Pull, A = column, B = row, Line = LineOf(StoneAct.Pull) };
        }

        // The host's look at a wish: reach, aim and a free line, with a little slack for a body and an eye that the
        // player's own computer shows a moment behind. What the rules allow is the caller's part.
        public bool Reaches(in StoneBoard board, StoneAct act, int a, int b, Ray view, Vector3 feet, Transform exit)
        {
            if (!board.Active) return false;
            var place = board.Pipe > 0 ? Places[board.Pipe - 1] : null;
            switch (act)
            {
                case StoneAct.Search: return a >= 0 && a < Places.Length && AtWall(Places[a], WallHalf, WallTop, view, feet, Slack);
                case StoneAct.LayDown:
                case StoneAct.HangUp:
                // Started with a look at the sheet from within its reach, as the survivor's own computer offers it; while
                // the sheet moves, the eyes may follow it.
                case StoneAct.TakeDown: return place != null && (AtStones(place, view, feet, Slack) || OnSheet(board, view, feet, Slack, out _));
                case StoneAct.Cut:
                case StoneAct.Pull:
                    if (!OnSheet(board, view, feet, Slack, out var on)) return false;
                    var middle = SquareMiddle(a, b);
                    return Mathf.Abs(on.x - middle.x) <= StoneRules.SquareSize && Mathf.Abs(on.y - middle.y) <= StoneRules.SquareSize;
                case StoneAct.OpenExit: return AtExit(exit, view, feet, Slack);
                case StoneAct.PutPaper: return AtFire(view, feet, Slack, out var fire) && InFlames(fire, Slack);
                default: return false;
            }
        }
    }
}

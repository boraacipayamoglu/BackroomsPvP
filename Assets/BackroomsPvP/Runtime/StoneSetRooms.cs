using UnityEngine;

namespace BackroomsPvP
{
    // The fire room, the colour room and the glasses of the stone puzzle on a saved floor (Docs/NewFloorCluesBuildPlan.md). The
    // fire stands at one side of a block and the symbols at another; both have the directions of a wall place: x to the right and
    // y up for somebody who looks at them, z into the block.
    public sealed partial class StoneSet
    {
        // The fire: its middle, how far to the sides somebody stands at it, and how high and wide the flames can be reached.
        public const float FireX = -0.2f, FireY = 0.42f, FireZ = -0.2f, FireHalf = 1.25f, FlamesTop = 0.95f, FlamesHalf = 0.65f, FireLight = 5;
        // The papers: their size, their distance on the wall, and how high a paper and the key lie on the floor.
        public const float PaperSize = 0.3f, PaperStep = 0.4f, PaperLift = 0.012f, KeyLift = 0.03f;
        private const float PaperLook = 0.21f;          // a look this far above or below a paper's middle is on it

        public Transform Fire, Colours;                 // the wall with the fire and the papers, the wall with the symbols
        public Transform Glasses;                       // with their case
        public Transform Hand;                          // a survivor's right hand; its origin is the middle of a paper in it
        public Transform Fist;                          // the left fist that knocks on a pipe; its origin is at the knuckles
        public Mesh[] WallSymbols = new Mesh[0];
        public Material WallWhite, WallRed, WallBlue, PaperWaiting, PaperBurning, PaperGlowing;

        // Every piece that StoneRoomsView and StonePipesView move.
        private bool RoomsValid
        {
            get
            {
                foreach (var part in new[] { Fire, Colours, Glasses, Hand, Fist }) if (part == null || !part.IsChildOf(transform)) return false;
                foreach (var look in new[] { WallWhite, WallRed, WallBlue, PaperWaiting, PaperBurning, PaperGlowing }) if (look == null) return false;
                if (WallSymbols == null || WallSymbols.Length != StonePuzzleDeal.Symbols) return false;
                foreach (var symbol in WallSymbols) if (symbol == null) return false;
                var flames = Fire.Find("Flames"); var light = Fire.Find("Light");
                if (flames == null || flames.childCount == 0 || light == null || light.GetComponent<Light>() == null || Glasses.Find("Case") == null ||
                    Hand.Find("Skin") == null || Hand.Find("Sleeve") == null || Fist.Find("Skin") == null || Fist.Find("Sleeve") == null ||
                    Fire.Find("Pipe") == null || Colours.Find("Pipe in") == null || Colours.Find("Pipe out") == null) return false;
                for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
                    if (Fire.Find("Paper " + i) == null || Colours.Find("Symbol " + i) == null) return false;
                return true;
            }
        }

        // Eight papers in two rows of four over the hearth, in the order of the symbols: the order says nothing.
        public static Vector3 PaperHome(int symbol) => new Vector3(FireX + (symbol % 4 - 1.5f) * PaperStep, symbol < 4 ? 1.72f : 1.3f, -0.015f);
        // Where a paper lies in the fire: beside the others, as several can burn at once.
        public static Vector3 InFire(int symbol) => new Vector3(FireX + (symbol % 4 - 1.5f) * 0.12f, FireY, FireZ - symbol * 0.004f);
        public static Quaternion FireTurn(int symbol) => Quaternion.Euler(0, 0, symbol % 2 == 0 ? 12 : -9);

        private static bool InFlames(Vector3 on, float slack) => on.y < FlamesTop + slack && Mathf.Abs(on.x - FireX) < FlamesHalf + slack;

        private static bool OnPaper(int paper, Vector3 on, float slack)
        {
            var home = PaperHome(paper);
            return Mathf.Abs(on.x - home.x) <= PaperStep / 2 + slack && Mathf.Abs(on.y - home.y) <= PaperLook + slack;
        }

        // The view line on the fire's wall, from within reach.
        private bool AtFire(Ray view, Vector3 feet, float slack, out Vector3 on)
        {
            on = default;
            return AtWall(Fire, FireHalf, WallTop, view, feet, slack) && Hit(new Pose(Fire.position, Fire.rotation), view, out on);
        }

        // Where a carried thing goes when E takes another one: the place of the taken thing, or the floor beside it when that
        // was on a wall or in one. A carried paper that is changed for a paper on the wall hangs in its own place again.
        public Vector3 ChangePlace(in StoneBoard board, StoneThing taken, int paper)
        {
            switch (taken)
            {
                case StoneThing.Sheet: return board.SheetAt;
                case StoneThing.Glasses: return board.GlassesAt;
                case StoneThing.Paper:
                    return board.Papers[paper].Place == PaperPlace.Wall ? Fire.TransformPoint(0.85f, 0, -0.35f) : board.Papers[paper].At - Vector3.up * PaperLift;
                default:
                    if (!board.KeyInWall || board.Pipe == 0) return board.KeyAt - Vector3.up * KeyLift;
                    float stone = Mathf.Clamp(SquareMiddle(board.Column, board.Row).x, -0.8f, 0.8f);     // the stone on the floor
                    return Places[board.Pipe - 1].TransformPoint(stone + (stone > 0 ? -0.7f : 0.7f), 0, -0.5f);
            }
        }

        // hot: the seconds until the survivor's hand has cooled down.
        private StoneAim FireAim(in StoneBoard board, StoneThing carrying, Ray view, Vector3 feet, double hot)
        {
            if (!AtFire(view, feet, 0, out var on)) return default;
            if (InFlames(on, 0))
            {
                if (hot > 0) return new StoneAim { Line = "Your hand is hot. It cools down in " + Mathf.CeilToInt((float)hot) + " s." };
                if (carrying == StoneThing.Paper) return new StoneAim { Act = StoneAct.PutPaper, Line = LineOf(StoneAct.PutPaper) };
                for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
                    if (board.Papers[i].Place <= PaperPlace.Floor) return new StoneAim { Line = "Take a paper first." };
                return default;
            }
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
            {
                if (!OnPaper(i, on, 0)) continue;
                var place = board.Papers[i].Place;
                return place == PaperPlace.Wall ? TakeAim(StoneThing.Paper, i, carrying) :
                    place == PaperPlace.Survived ? new StoneAim { Line = "The fire does not burn this paper." } : default;
            }
            return default;
        }

        // A press of E takes this thing. With full hands the two things change places.
        private static StoneAim TakeAim(StoneThing thing, int paper, StoneThing carrying)
        {
            string name = thing == StoneThing.Paper ? "this paper" : NameOf(thing);
            return new StoneAim { Thing = thing, Paper = paper, Line = carrying == StoneThing.None ? "Press E to take " + name : "Press E to change " + NameOf(carrying) + " for " + name };
        }
    }
}

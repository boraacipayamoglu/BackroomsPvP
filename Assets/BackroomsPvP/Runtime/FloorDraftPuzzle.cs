#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BackroomsPvP
{
    public enum Carried { None, Glasses, Sheet, ExitKey, Paper }

    // The stone puzzle on the new Floor 1 test floor (Docs/StonePuzzlePlan.md), for the Editor only and for one survivor. The deal
    // and the rules are in Rules/; this part looks, holds E, carries things and shows the pieces that FloorOneDraft built.
    // At a wall place local x goes to the right and y up for somebody who looks at the wall, and z goes into the wall.
    public sealed partial class FloorDraftPuzzle : MonoBehaviour
    {
        // How long E is held, in seconds, and from how far: the game's numbers (StoneRules).
        public const float SearchSeconds = StoneRules.SearchSeconds, LayDownSeconds = StoneRules.LayDownSeconds, CutSeconds = StoneRules.CutSeconds, HangUpSeconds = StoneRules.HangUpSeconds,
            TakeDownSeconds = StoneRules.TakeDownSeconds, PullSeconds = StoneRules.PullSeconds, ExitSeconds = StoneRules.ExitSeconds;
        public const float Reach = StoneRules.Reach, SheetReach = StoneRules.SheetReach;
        public const float SquareSize = StoneRules.SquareSize, StripSize = StoneRules.StripSize, SheetSize = StoneRules.SheetSize, PipeX = 1.25f;
        private const float WallHalf = 1.5f, WallTop = 2.4f, DoorHalf = 0.75f, NoteSeconds = 2.5f;
        private const float SheetMiddle = 1.2f, HangingZ = -0.075f, HoleZ = -0.066f, KeyZ = -0.1f, LyingY = 0.012f, LyingGap = 0.2f;
        private const string CursedLine = "Your hand is cursed.";

        // Filled by FloorOneDraft. Spots: the item places reached without a card or a key, where the sheet can lie.
        public FloorDraftWalker Walker; public Transform Root; public Transform[] Spots = new Transform[0]; public string[] PlaceNames = new string[0];
        public Mesh[] Symbols = new Mesh[0]; public Material Red, Blue; public Material[] SheetMaterials = new Material[0]; public Rect[] DarkRooms = new Rect[0];

        public StonePuzzleDeal Deal { get; private set; }
        public StoneWallRules Wall { get; private set; }
        public Carried Carrying { get; private set; }
        public bool HasMap { get; private set; }
        public bool Escaped { get; private set; }
        public double Now { get; private set; }
        public double CurseLeft => curse.Left(Now);
        public bool Cursed => CurseLeft > 0;
        public string Line { get; private set; } = "";
        public float Progress { get; private set; }
        public int PlacesUsed => 2;              // how many item places the puzzle takes
        public bool ShowAnswer;

        private enum Act { None, TakeSheet, TakeKey, TakeGlasses, TakeMap, TakePaper, PutPaper, Search, LayDown, Cut, HangUp, TakeDown, Pull, OpenExit }
        private struct Target
        {
            public Act Act; public int A, B; public float Seconds; public string Line;
            public bool Same(Target o) => Act == o.Act && A == o.A && B == o.B;
        }
        private HandCurse curse;
        private Target held;                     // what E is being held on
        private float heldFor;
        private bool waitRelease;                // a finished action needs E released before the next one
        private bool wasHolding;                 // E in the step before: a thing is taken by pressing E, not by looking at it with E held
        private bool keyInWall;                  // the exit key lies in the hole it was found in
        private string note = ""; private double noteUntil;
        private Color[] glow;                    // of SheetMaterials, in a lit room
        private Transform place, roll, flat, aim, paperMap, exitDoor;

        // The middle of a square on the flat sheet, from the sheet's middle: column 0 on the left, row 0 at the top.
        public static Vector3 SquareMiddle(int column, int row) =>
            new Vector3(-SheetSize / 2 + StripSize + (column + 0.5f) * SquareSize, SheetSize / 2 - StripSize - (row + 0.5f) * SquareSize, 0);

        public void NewGame(int seed)
        {
            Deal = StonePuzzleDeal.Create(seed, Spots.Length);
            Wall = new StoneWallRules(Deal); Fire = new FireRules(Deal);
            curse = default; Carrying = Carried.None; wasHolding = keyInWall = ShowAnswer = false; HasMap = Escaped = false; Now = 0;
            held = default; heldFor = 0; waitRelease = false; note = Line = ""; Progress = 0;
            roll = Root.Find("Sheet/Roll"); flat = Root.Find("Sheet/Flat"); aim = flat.Find("Aim"); exitDoor = Root.Find("Exit door");
            paperMap = Walker.Things.Find("Paper map");
            if (glow == null)
            {
                // Entering Play mode keeps the colour of the glow but drops its keyword (see FloorDraftWalker.RestoreGlow).
                glow = Array.ConvertAll(SheetMaterials, m => m.GetColor("_EmissionColor"));
                foreach (var m in SheetMaterials) m.EnableKeyword("_EMISSION");
            }
            for (int i = 0; i < StonePuzzleDeal.Places; i++)
                foreach (Transform piece in Root.Find("Stone place " + i)) piece.gameObject.SetActive(false);
            place = Root.Find("Stone place " + Deal.Place);
            exitDoor.Find("Panel").gameObject.SetActive(true); exitDoor.Find("Dark").gameObject.SetActive(false);
            if (paperMap != null) paperMap.gameObject.SetActive(true);

            FindPieces(); HideSheet(); NewRooms(); aim.gameObject.SetActive(false);
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
            {
                Draw(flat.Find("Column symbol " + i), Deal.ColumnSymbol(i), Deal.RedIsColumns ? Red : Blue);
                Draw(flat.Find("Row symbol " + i), Deal.RowSymbol(i), Deal.RedIsColumns ? Blue : Red);
            }
            foreach (var spot in Spots) spot.gameObject.SetActive(true);
            Spots[Deal.SheetSpot].gameObject.SetActive(false);
            var at = Spots[Deal.SheetSpot].position;
            PutAt(Carried.Sheet, new Vector3(at.x, 0, at.z));
            Spots[Deal.GlassesSpot].gameObject.SetActive(false);
            at = Spots[Deal.GlassesSpot].position;
            PutAt(Carried.Glasses, new Vector3(at.x, 0, at.z));
        }

        private void Draw(Transform sign, int symbol, Material colour)
        {
            sign.GetComponent<MeshFilter>().sharedMesh = Symbols[symbol];
            sign.GetComponent<Renderer>().sharedMaterial = colour;
        }

        // One step with the state of the E key. True: the puzzle has the key in this step, and no gate may use it.
        public bool Use(bool holding, float dt)
        {
            if (dt > 0 && !float.IsInfinity(dt)) Now += dt; else dt = 0;
            if (!holding) waitRelease = false;
            bool pressed = holding && !wasHolding; wasHolding = holding;
            if (Walker.Monster || Escaped) { held = default; heldFor = 0; Progress = 0; ShowAim(default); Animate(dt); Rooms(dt); if (Walker.Monster) Line = ""; return holding && waitRelease; }
            var target = Look();
            bool can = target.Act != Act.None && !Cursed && (target.Seconds > 0 || pressed), own = holding && (waitRelease || can);
            if (!holding || waitRelease || !can || !target.Same(held)) { held = default; heldFor = 0; Progress = 0; }
            if (holding && !waitRelease && can)
            {
                held = target; heldFor += dt;
                Progress = target.Seconds > 0 ? Mathf.Clamp01(heldFor / target.Seconds) : 1;
                if (heldFor >= target.Seconds - 0.0001f)
                {
                    Do(target);
                    held = default; heldFor = 0; Progress = 0; waitRelease = true;
                    target = Escaped ? default : Look();
                }
            }
            ShowAim(target); Animate(dt); Rooms(dt);
            if (!Escaped) Line = Now < noteUntil && note != "" ? note : target.Act != Act.None && Cursed ? CursedLine : target.Line ?? "";
            return own;
        }

        // G: what is carried goes to the floor (or the table) under the feet.
        public bool PutDown()
        {
            if (Carrying == Carried.None || Walker.Monster) return false;
            PutAt(Carrying, FloorBelow(Walker.transform.position));
            Carrying = Carried.None;
            // What E was doing may have needed the thing.
            held = default; heldFor = 0; Progress = 0; waitRelease = wasHolding;
            return true;
        }

        private Vector3 FloorBelow(Vector3 feet)
        {
            var best = feet; float nearest = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(feet + Vector3.up * 0.5f, Vector3.down, 4, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.gameObject != Walker.gameObject && hit.distance < nearest) { nearest = hit.distance; best = hit.point; }
            return best;
        }

        // For P: everything the missing clues would tell.
        public string Answer()
        {
            string sheet = Carrying == Carried.Sheet ? "you carry the sheet" : Wall.Sheet != SheetState.Away ? "the sheet is at the stones" : "the sheet lies in " + Walker.AreaAt(roll.position);
            sheet += Carrying == Carried.Glasses ? "; you wear the glasses" : "; the glasses lie in " + Walker.AreaAt(glasses.position);
            return $"Answer: the stones are in {PlaceNames[Deal.Place]}; cut column {Deal.Column + 1} from the left, row {Deal.Row + 1} from the top; {sheet}";
        }

        // Where the map marks the stones; only for a survivor who has taken the paper map at Security.
        public bool Mark(out Vector3 at) { at = place != null ? place.position : default; return HasMap && !Walker.Monster && place != null; }

        public static string NameOf(Carried thing) => thing == Carried.Sheet ? "the rolled sheet" : thing == Carried.ExitKey ? "the exit key" : thing == Carried.Glasses ? "the glasses" : thing == Carried.Paper ? "the paper" : "nothing";

        private Transform Thing(Carried thing) => thing == Carried.Sheet ? roll : thing == Carried.Glasses ? glasses : thing == Carried.ExitKey ? place.Find("Exit key") : null;

        private void PutAt(Carried thing, Vector3 floor)
        {
            if (thing == Carried.Paper) { LayPaper(floor); return; }
            var t = Thing(thing);
            t.SetPositionAndRotation(floor + Vector3.up * (thing == Carried.ExitKey ? 0.03f : 0), thing == Carried.ExitKey ? Quaternion.Euler(90, 0, 0) : Quaternion.identity);
            t.gameObject.SetActive(true);
            if (thing == Carried.Sheet) Light(floor);
        }

        // The sheet glows with the light of its room: in a dark room only the flashlight shows it.
        private void Light(Vector3 at)
        {
            bool dark = false;
            foreach (var r in DarkRooms) if (r.Contains(new Vector2(at.x, at.z))) dark = true;
            for (int i = 0; i < SheetMaterials.Length; i++) SheetMaterials[i].SetColor("_EmissionColor", dark ? Color.black : glow[i]);
        }

        // ---- What the survivor looks at ----

        private Target Look()
        {
            var ray = Walker.Look;
            var body = Walker.transform.position;
            if (Following(ray, body)) return held;
            // Things that lie around come first: they are small, and what is behind them is not.
            Target best = default; float nearest = float.MaxValue;
            void Small(Transform t, Vector3 offset, Vector3 size, Act act, string name, int a = 0)
            {
                if (t == null || !t.gameObject.activeInHierarchy) return;
                var bounds = new Bounds(t.position + offset, size);
                if (!bounds.IntersectRay(ray, out float d) || d >= nearest || Flat(bounds.center - body) > Reach || !Clear(ray.origin, bounds.center)) return;
                nearest = d;
                best = new Target { Act = act, A = a, Line = act == Act.TakeMap || Carrying == Carried.None ? "Press E to take " + name : "Press E to change " + NameOf(Carrying) + " for " + name };
            }
            Small(roll, Vector3.up * 0.4f, new Vector3(0.4f, 0.9f, 0.4f), Act.TakeSheet, NameOf(Carried.Sheet));
            Small(glasses, Vector3.up * 0.17f, new Vector3(0.42f, 0.4f, 0.42f), Act.TakeGlasses, NameOf(Carried.Glasses));
            Small(place.Find("Exit key"), Vector3.zero, Vector3.one * 0.32f, Act.TakeKey, NameOf(Carried.ExitKey));
            Small(paperMap, Vector3.zero, Vector3.one * 0.4f, Act.TakeMap, "the paper map");
            for (int i = 0; i < papers.Length; i++) if (lying[i]) Small(papers[i], Vector3.zero, new Vector3(0.36f, 0.2f, 0.36f), Act.TakePaper, "this paper", i);
            if (best.Act != Act.None) return best;

            if (Wall.Sheet != SheetState.Away)
            {
                if (Hit(flat, ray, out var on) && Mathf.Abs(on.x) <= SheetSize / 2 && Mathf.Abs(on.y) <= SheetSize / 2 &&
                    Flat(flat.TransformPoint(on) - body) <= SheetReach && Clear(ray.origin, flat.TransformPoint(on)))
                    return Wall.Solved || Sliding ? default : OnSheet(on);
            }
            else if (Wall.PipeOut && AtWall(place, WallHalf, WallTop, ray, body))
                return Carrying == Carried.Sheet ? new Target { Act = Act.LayDown, Seconds = LayDownSeconds, Line = "Hold E to lay the sheet down" } :
                    new Target { Line = "Rough stones. The big sheet belongs here." };
            if (!Wall.PipeOut)
                for (int i = 0; i < StonePuzzleDeal.Places; i++)
                    if (AtWall(Root.Find("Stone place " + i), WallHalf, WallTop, ray, body)) return new Target { Act = Act.Search, A = i, Seconds = SearchSeconds, Line = "Hold E to search the wall" };
            var paper = AtFire(ray, body);
            if (paper.Line != null) return paper;
            if (AtWall(exitDoor, DoorHalf, WallTop, ray, body))
                return Carrying == Carried.ExitKey ? new Target { Act = Act.OpenExit, Seconds = ExitSeconds, Line = "Hold E to open the exit" } : new Target { Line = "The exit door. It needs the exit key." };
            return default;
        }

        private Target OnSheet(Vector3 on)
        {
            int column = Mathf.FloorToInt((on.x + SheetSize / 2 - StripSize) / SquareSize), row = Mathf.FloorToInt((SheetSize / 2 - StripSize - on.y) / SquareSize);
            bool strip = column < 0 || row < 0;
            column = Mathf.Min(column, StonePuzzleDeal.Symbols - 1); row = Mathf.Min(row, StonePuzzleDeal.Symbols - 1);
            if (Wall.Sheet == SheetState.OnFloor)
            {
                if (strip) return Wall.AnyHole ? new Target { Act = Act.HangUp, Seconds = HangUpSeconds, Line = "Hold E to hang the sheet up" } : new Target { Line = "The edge of the sheet. Cut out a square first." };
                if (Wall.CanCut(column, row)) return new Target { Act = Act.Cut, A = column, B = row, Seconds = CutSeconds, Line = "Hold E to cut out this square" };
                return new Target { Line = Wall.CutThisTime ? "One square at a time. Look at the edge of the sheet to hang it up." : "This square is already cut out." };
            }
            if (strip || !Wall.IsCut(column, row)) return new Target { Act = Act.TakeDown, Seconds = TakeDownSeconds, Line = "Hold E to take the sheet down" };
            double stuck = Wall.StuckLeft(Now);
            return stuck > 1e-9 ? new Target { Line = Cursed ? CursedLine : $"The stones are stuck for {Math.Ceiling(stuck):0} s." } :
                new Target { Act = Act.Pull, A = column, B = row, Seconds = PullSeconds, Line = "Hold E to pull the stone" };
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // Where the view line meets the plane of a piece, in its own coordinates; only from its front.
        private static bool Hit(Transform piece, Ray ray, out Vector3 at)
        {
            Vector3 from = piece.InverseTransformPoint(ray.origin), to = piece.InverseTransformDirection(ray.direction);
            at = default;
            if (from.z >= 0 || to.z < 1e-4f) return false;
            at = from - to * (from.z / to.z);
            return true;
        }

        // The body within reach of this part of the wall, on its side, and the view line on it.
        private bool AtWall(Transform wall, float half, float top, Ray ray, Vector3 body)
        {
            var b = wall.InverseTransformPoint(body);
            if (b.z >= 0 || new Vector2(Mathf.Max(0, Mathf.Abs(b.x) - half), b.z).magnitude > Reach) return false;
            return Hit(wall, ray, out var at) && Mathf.Abs(at.x) <= half && at.y >= 0 && at.y <= top && Clear(ray.origin, wall.TransformPoint(at));
        }

        // Nothing solid between the eye and a point (the last 3 cm do not count: a point can lie on a wall).
        private bool Clear(Vector3 eye, Vector3 point)
        {
            var way = point - eye;
            foreach (var hit in Physics.RaycastAll(eye, way.normalized, Mathf.Max(0, way.magnitude - 0.03f), ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.gameObject != Walker.gameObject) return false;
            return true;
        }

        private void ShowAim(Target target)
        {
            bool show = (target.Act == Act.Cut || target.Act == Act.Pull) && !Cursed && !(heldFor > 0 && held.Act == Act.Cut);   // not over the knife
            aim.gameObject.SetActive(show);
            if (show) aim.localPosition = SquareMiddle(target.A, target.B) + Vector3.back * 0.006f;
        }

        // ---- What E does ----

        private void Say(string text) { note = text; noteUntil = Now + NoteSeconds; }

        private void Do(Target t)
        {
            note = "";
            switch (t.Act)
            {
                case Act.TakeSheet: Take(Carried.Sheet); break;
                case Act.TakeKey: Take(Carried.ExitKey); break;
                case Act.TakeGlasses: Take(Carried.Glasses); break;
                case Act.TakePaper: TakePaper(t.A); break;
                case Act.PutPaper: PutPaperIn(); break;
                case Act.TakeMap:
                    HasMap = true; paperMap.gameObject.SetActive(false);
                    Say("The paper map. Hold M: a blue ring marks the stones.");
                    break;
                case Act.Search:
                    if (!Wall.Search(t.A)) { Say("Nothing here."); break; }
                    foreach (string piece in new[] { "Pipe", "Stones", "Rubble" }) place.Find(piece).gameObject.SetActive(true);
                    Say("The plaster falls off. A pipe comes out of the wall.");
                    break;
                case Act.LayDown:
                    if (!Wall.LayDown()) break;
                    Carrying = Carried.None; flat.gameObject.SetActive(true); Light(place.TransformPoint(0, 0, -1)); Lay();
                    break;
                case Act.Cut:
                    if (Wall.Cut(t.A, t.B)) TossSquare(t.A, t.B);
                    break;
                case Act.HangUp:
                    if (Wall.HangUp()) flat.SetPositionAndRotation(place.TransformPoint(0, SheetMiddle, HangingZ), place.rotation);
                    break;
                case Act.TakeDown: if (Wall.TakeDown()) Lay(); break;
                case Act.Pull: Pull(t.A, t.B); break;
                case Act.OpenExit:
                    Escaped = true; Carrying = Carried.None;
                    exitDoor.Find("Panel").gameObject.SetActive(false); exitDoor.Find("Dark").gameObject.SetActive(true);
                    Line = $"You are out: {(int)Walker.Seconds / 60}:{(int)Walker.Seconds % 60:00}, {Walker.Metres:0} m. Press 1 for a new game.";
                    break;
            }
        }

        // On the floor with its top at the wall, beside the fallen plaster.
        private void Lay() => flat.SetPositionAndRotation(place.TransformPoint(0, LyingY, -LyingGap - SheetSize / 2), place.rotation * Quaternion.Euler(90, 0, 0));

        // One thing at a time: what was carried stays where the taken thing was, or in front of the wall when that was in a wall.
        private void Take(Carried thing)
        {
            var t = Thing(thing);
            var was = t.position; t.gameObject.SetActive(false);
            if (thing == Carried.ExitKey)
            {
                float stone = place.Find("Stone").localPosition.x;
                was = keyInWall ? place.TransformPoint(stone + (stone > 0 ? -0.7f : 0.7f), 0, -0.5f) : was - Vector3.up * 0.03f;
                keyInWall = false;
            }
            if (Carrying != Carried.None) PutAt(Carrying, was);
            Carrying = thing;
        }

        private void Pull(int column, int row)
        {
            var result = Wall.Pull(column, row, Now);
            if (result == PullResult.Wrong) { curse.Start(Now); Say("The stone does not move. Your hand is cursed."); }
            if (result != PullResult.Right) return;
            var middle = SquareMiddle(column, row) + Vector3.up * SheetMiddle;
            var stone = place.Find("Stone"); var hole = place.Find("Hole"); var key = place.Find("Exit key");
            stone.localPosition = new Vector3(Mathf.Clamp(middle.x, -0.8f, 0.8f), 0.09f, -0.45f); stone.localRotation = Quaternion.Euler(0, 25, 0);
            hole.localPosition = new Vector3(middle.x, middle.y, HoleZ);
            key.localPosition = new Vector3(middle.x, middle.y, KeyZ); key.localRotation = Quaternion.Euler(0, 0, -20);
            foreach (var piece in new[] { stone, hole, key }) piece.gameObject.SetActive(true);
            keyInWall = true;
            Say("The stone comes out. A key lies behind it.");
        }
    }
}
#endif

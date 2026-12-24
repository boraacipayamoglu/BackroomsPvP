using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace BackroomsPvP.Editor
{
    // The objects of the stone puzzle on the test floor (Docs/StonePuzzlePlan.md). FloorDraftPuzzle shows, hides and moves them.
    // At a wall, local x goes to the right and y up for somebody who looks at it, and z goes into the wall. Nothing has a collider.
    internal static partial class FloorOneDraft
    {
        internal static readonly Color SymbolRed = new Color(1f, 0.35f, 0.2f), SymbolBlue = new Color(0.35f, 0.65f, 1f);
        private const float Square = FloorDraftPuzzle.SquareSize, Strip = FloorDraftPuzzle.StripSize, HalfSheet = FloorDraftPuzzle.SheetSize / 2;
        private const float SymbolSize = 0.17f, SymbolLine = 0.02f, WallSymbolSize = 0.33f, WallSymbolLine = 0.036f;

        private static void BuildPuzzle(FloorOneMap map, Transform puzzle)
        {
            for (int i = 0; i < map.stones.Length; i++)
            {
                var place = WallPlace(map, puzzle, "Stone place " + i, map.stones[i], out bool dark);
                BuildStonePlace(place, dark, 31 + i);
            }
            foreach (var door in map.exitdoor) BuildExitDoor(WallPlace(map, puzzle, "Exit door", door, out bool dark), dark);
            BuildSheet(puzzle); BuildFire(map, puzzle); BuildColours(map, puzzle); BuildGlasses(puzzle); BuildTrail(puzzle);
        }

        // The game's saved floor: the pieces of the stone puzzle in the game and the list of them. StoneView and StoneRoomsView
        // show, hide and move them.
        private static void BuildGamePuzzle(FloorOneMap map, Transform puzzle)
        {
            var set = puzzle.gameObject.AddComponent<StoneSet>();
            set.Places = new Transform[map.stones.Length];
            for (int i = 0; i < map.stones.Length; i++)
            {
                set.Places[i] = WallPlace(map, puzzle, "Stone place " + i, map.stones[i], out bool dark);
                BuildStonePlace(set.Places[i], dark, 31 + i);
            }
            BuildSheet(puzzle); BuildFire(map, puzzle); BuildColours(map, puzzle); BuildGlasses(puzzle); BuildFist(puzzle); BuildTrail(puzzle);
            set.Sheet = puzzle.Find("Sheet"); set.Trail = puzzle.Find("Trail");
            set.Fire = puzzle.Find("Fire"); set.Colours = puzzle.Find("Colours"); set.Glasses = puzzle.Find("Glasses"); set.Hand = puzzle.Find("Hand"); set.Fist = puzzle.Find("Fist");
            set.WallSymbols = Enumerable.Range(0, StonePuzzleDeal.Symbols).Select(s => SymbolMesh(s, WallSymbolSize, WallSymbolLine)).ToArray();
            set.WallWhite = wallWhite; set.WallRed = wallRed; set.WallBlue = wallBlue;
            set.PaperWaiting = paperWaiting; set.PaperBurning = paperBurning; set.PaperGlowing = paperGlowing;
            set.PlaceNames = map.stones.Select(s => s.n).ToArray();
            set.Spots = map.OpenItems().Select(i => new Vector3(i.at[0], 0, i.at[1])).ToArray();
            set.SpotNames = set.Spots.Select(at => map.RoomAt(FloorOneMap.CellAt(at)).n).ToArray();
            set.Symbols = Enumerable.Range(0, StonePuzzleDeal.Symbols).Select(s => SymbolMesh(s, SymbolSize, SymbolLine)).ToArray();
            set.Red = Paper("Symbol red", SymbolRed, 0.9f); set.Blue = Paper("Symbol blue", SymbolBlue, 0.9f);
            set.DarkRooms = map.rooms.Where(r => r.light == "dark").Select(r => Rect.MinMaxRect(r.r[0], r.r[1], r.r[2], r.r[3])).ToArray();
        }

        private static Transform WallPlace(FloorOneMap map, Transform parent, string name, FloorOneMap.WallPlace p, out bool dark)
        {
            var (foot, into) = map.Wall(p);
            var place = new GameObject(name).transform;
            place.SetParent(parent, false);
            place.SetPositionAndRotation(foot, Quaternion.LookRotation(-into));
            dark = map.RoomAt(FloorOneMap.CellAt(foot + into * 0.25f)).light == "dark";
            return place;
        }

        private static GameObject Hidden(GameObject piece) { piece.SetActive(false); return piece; }

        private static void BuildStonePlace(Transform place, bool dark, int seed)
        {
            float Lit(float glow) => dark ? 0 : glow;
            var random = new System.Random(seed);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var stone = new[] { 0.42f, 0.36f, 0.3f }.Select((v, i) => Plain("Stone " + i, new Color(v * 1.04f, v, v * 0.92f), Lit(0.42f))).ToArray();
            var mortar = Plain("Mortar", new Color(0.09f, 0.085f, 0.081f), Lit(0.2f));
            var black = Plain("Hole", Color.black, 0);
            var metal = Plain("Voice pipe", PipeMetal, Lit(0.45f));
            var plaster = Plain("Fallen plaster", new Color(0.6f, 0.58f, 0.53f), Lit(0.4f));

            Hidden(PipeEnd(place, "Pipe", FloorDraftPuzzle.PipeX, metal, black));

            // Rough stones in rows of different heights, so that nothing shows the squares of the sheet.
            var field = new MeshParts(4);
            const float back = -0.02f, front = -0.06f, gap = 0.012f, bottom = 0.2f, top = 2.2f;
            field.Quad(3, new Vector3(-1, bottom, back), new Vector3(1, bottom, back), new Vector3(1, top, back), new Vector3(-1, top, back), Vector3.back, v => Vector2.zero);
            for (float y = bottom; y < top - 0.001f;)
            {
                float h = R(0.16f, 0.34f); if (top - y - h < 0.16f) h = top - y;
                for (float x = -1; x < 1 - 0.001f;)
                {
                    float w = R(0.18f, 0.46f); if (1 - x - w < 0.18f) w = 1 - x;
                    float z = y == bottom && x == -1 ? front : R(front, back - 0.015f);
                    Vector3 Corner(float u, float v, float inset, float depth) => new Vector3(
                        x + Mathf.Lerp(gap, w - gap, u) + (u < 0.5f ? inset : -inset) * R(0.4f, 1.6f), y + Mathf.Lerp(gap, h - gap, v) + (v < 0.5f ? inset : -inset) * R(0.4f, 1.6f), depth);
                    Vector3 a = Corner(0, 0, 0, back), b = Corner(1, 0, 0, back), c = Corner(1, 1, 0, back), d = Corner(0, 1, 0, back);
                    Vector3 e = Corner(0, 0, 0.025f, z), f = Corner(1, 0, 0.025f, z), g = Corner(1, 1, 0.025f, z), i = Corner(0, 1, 0.025f, z);
                    int look = random.Next(3);
                    void Side(Vector3 p, Vector3 q, Vector3 r, Vector3 s, Vector3 outward) => field.Quad(look, p, q, r, s, (outward + Vector3.back).normalized, v => Vector2.zero);
                    field.Quad(look, e, f, g, i, Vector3.back, v => Vector2.zero);
                    Side(a, b, f, e, Vector3.down); Side(b, c, g, f, Vector3.right); Side(c, d, i, g, Vector3.up); Side(d, a, e, i, Vector3.left);
                    x += w;
                }
                y += h;
            }
            Hidden(Show(place, "Stones", field.ToMesh("Stones"), stone[0], stone[1], stone[2], mortar));

            // The plaster that fell off: small flat pieces along the foot of the wall.
            var rubble = new MeshParts(1);
            for (int i = 0; i < 16; i++)
            {
                var size = new Vector3(R(0.06f, 0.2f), R(0.02f, 0.06f), R(0.05f, 0.09f));
                rubble.Box(new Vector3(R(-1.1f, 1.1f), size.y / 2 + (i % 4 == 0 ? 0.04f : 0), -R(0.05f, 0.13f)), size);
            }
            Hidden(Show(place, "Rubble", rubble.ToMesh("Rubble"), plaster));

            // The stone that comes out, the hole it leaves and the key in it. FloorDraftPuzzle puts them at the right square.
            Hidden(Show(place, "Stone", box, stone[1])).transform.localScale = new Vector3(0.2f, 0.18f, 0.24f);
            var hole = new MeshParts(1);
            const float half = Square / 2 - 0.004f;
            hole.Quad(0, new Vector3(-half, -half, 0), new Vector3(half, -half, 0), new Vector3(half, half, 0), new Vector3(-half, half, 0), Vector3.back, v => Vector2.zero);
            Hidden(Show(place, "Hole", hole.ToMesh("Hole"), black));
            var key = new MeshParts(1);
            key.Beam(new Vector3(-0.06f, 0, 0), new Vector3(0.08f, 0, 0), 0.018f);
            key.Box(new Vector3(0.05f, -0.02f, 0), new Vector3(0.014f, 0.035f, 0.014f)); key.Box(new Vector3(0.075f, -0.025f, 0), new Vector3(0.014f, 0.045f, 0.014f));
            foreach (var (a, b) in new[] { (new Vector2(0, 0), new Vector2(0, 1)), (new Vector2(0, 1), new Vector2(1, 1)), (new Vector2(1, 1), new Vector2(1, 0)), (new Vector2(1, 0), new Vector2(0, 0)) })
                key.Beam(new Vector3(-0.12f + a.x * 0.06f, -0.03f + a.y * 0.06f, 0), new Vector3(-0.12f + b.x * 0.06f, -0.03f + b.y * 0.06f, 0), 0.016f);
            Hidden(Show(place, "Exit key", key.ToMesh("Exit key"), Plain("Exit key", new Color(1f, 0.8f, 0.25f), 0.9f)));
        }

        // A steel door in its frame with a green lamp over it; behind it, when it is open, only darkness.
        private static void BuildExitDoor(Transform place, bool dark)
        {
            float glow = dark ? 0 : 0.4f;
            var steel = Plain("Exit door", new Color(0.33f, 0.36f, 0.35f), glow); var frame = Plain("Exit door frame", new Color(0.12f, 0.12f, 0.13f), glow);
            void Part(Transform parent, string name, Material material, Vector3 at, Vector3 size)
            {
                var part = Show(parent, name, box, material).transform;
                part.localPosition = at; part.localScale = size;
            }
            foreach (float s in new[] { -1f, 1f }) Part(place, "Post", frame, new Vector3(s * 0.69f, 1.1f, -0.06f), new Vector3(0.1f, 2.2f, 0.12f));
            Part(place, "Beam", frame, new Vector3(0, 2.25f, -0.06f), new Vector3(1.48f, 0.1f, 0.12f));
            Part(place, "Lamp", Plain("Exit lamp", new Color(0.15f, 1f, 0.35f), 1.1f), new Vector3(0, 2.42f, -0.06f), new Vector3(0.5f, 0.14f, 0.08f));
            var panel = new GameObject("Panel").transform; panel.SetParent(place, false);
            Part(panel, "Leaf", steel, new Vector3(0, 1.1f, -0.04f), new Vector3(1.28f, 2.2f, 0.06f));
            Part(panel, "Bar", frame, new Vector3(0, 1.05f, -0.1f), new Vector3(0.9f, 0.06f, 0.05f));
            Part(panel, "Lock", Plain("Exit lock", new Color(1f, 0.8f, 0.25f), dark ? 0 : 0.6f), new Vector3(0.48f, 1.2f, -0.08f), new Vector3(0.1f, 0.14f, 0.03f));
            Part(place, "Dark", Plain("Way out", Color.black, 0), new Vector3(0, 1.1f, -0.02f), new Vector3(1.28f, 2.2f, 0.02f));
            Hidden(place.Find("Dark").gameObject);
        }

        // Matt and dark to lamps, as the flashlight (60 at 1 to 2.5 m) burns an ordinary surface to white and takes its colours. In a
        // lit room the glow shows it, as everything else.
        private const float PaperShare = 0.03f;
        private static Material Paper(string name, Color colour, float glow)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")) { name = name };
            var lit = (colour.linear * PaperShare).gamma; lit.a = 1;
            material.SetColor("_BaseColor", lit);
            Glow(material, null, colour, glow);
            return material;
        }

        // The sheet, rolled up and flat. Flat, its middle is the origin: column 0 on the left, row 0 at the top, and a dark strip for
        // the symbols along the top and the left side. FloorDraftPuzzle gives the symbols their drawing and colour.
        private static void BuildSheet(Transform puzzle)
        {
            var sheet = new GameObject("Sheet").transform; sheet.SetParent(puzzle, false);
            var paper = Paper("Sheet paper", new Color(0.82f, 0.77f, 0.62f), 0.5f); var ink = Paper("Sheet strip", new Color(0.07f, 0.065f, 0.06f), 0.4f);
            var line = Paper("Sheet lines", new Color(0.3f, 0.27f, 0.2f), 0.4f); var band = Plain("Sheet band", new Color(0.65f, 0.12f, 0.09f), 0.6f);
            var roll = new GameObject("Roll").transform; roll.SetParent(sheet, false);
            void Upright(string name, float radius, float length, float y, Material material)
            {
                var part = Show(roll, name, Cylinder(radius, length), material).transform;
                part.localPosition = new Vector3(0, y, 0); part.localRotation = Quaternion.Euler(0, 0, 90);
            }
            Upright("Paper", 0.075f, 0.8f, 0.4f, paper); Upright("Band", 0.08f, 0.05f, 0.4f, band);
            Hidden(roll.gameObject);

            var flat = new GameObject("Flat").transform; flat.SetParent(sheet, false);
            void Piece(MeshParts parts, float x0, float y0, float x1, float y1, float z) =>
                parts.Quad(0, new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), Vector3.back, v => Vector2.zero);
            // In pieces, so that the sheet can bend at the wall's foot while it is pulled up (FloorDraftPuzzleSheet).
            var wide = new MeshParts(1); Piece(wide, -HalfSheet, -Strip / 2, HalfSheet, Strip / 2, 0);
            Show(flat, "Strip top", wide.ToMesh("Strip top"), ink).transform.localPosition = new Vector3(0, HalfSheet - Strip / 2, 0);
            var narrow = new MeshParts(1); Piece(narrow, -Strip / 2, -Square / 2, Strip / 2, Square / 2, 0); var side = narrow.ToMesh("Strip");
            for (int r = 0; r < StonePuzzleDeal.Symbols; r++) Show(flat, "Strip " + r, side, ink).transform.localPosition = new Vector3(-HalfSheet + Strip / 2, FloorDraftPuzzle.SquareMiddle(0, r).y, 0);
            // A square is paper with a thin line around it, so that its lines go when it is cut out.
            var paperMesh = new MeshParts(2);
            const float outer = Square / 2, inner = outer - 0.004f;
            void Ring(float x0, float y0, float x1, float y1) => paperMesh.Quad(1, new Vector3(x0, y0, 0), new Vector3(x1, y0, 0), new Vector3(x1, y1, 0), new Vector3(x0, y1, 0), Vector3.back, v => Vector2.zero);
            Piece(paperMesh, -inner, -inner, inner, inner, 0);
            Ring(-outer, inner, outer, outer); Ring(-outer, -outer, outer, -inner); Ring(-outer, -inner, -inner, inner); Ring(inner, -inner, outer, inner);
            var square = paperMesh.ToMesh("Square");
            for (int c = 0; c < StonePuzzleDeal.Symbols; c++)
                for (int r = 0; r < StonePuzzleDeal.Symbols; r++)
                    Show(flat, "Square " + c + " " + r, square, paper, line).transform.localPosition = FloorDraftPuzzle.SquareMiddle(c, r);
            var red = Plain("Symbol red", SymbolRed, 1); var first = SymbolMesh(0, SymbolSize, SymbolLine);
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
            {
                float middle = HalfSheet - Strip / 2;
                Show(flat, "Column symbol " + i, first, red).transform.localPosition = new Vector3(FloorDraftPuzzle.SquareMiddle(i, 0).x, middle, -0.003f);
                Show(flat, "Row symbol " + i, first, red).transform.localPosition = new Vector3(-middle, FloorDraftPuzzle.SquareMiddle(0, i).y, -0.003f);
            }
            // What shows while it is laid down, cut and hung up: the part still rolled, a knife with its tip at the origin, the cut along
            // a side (one metre, scaled), the pins, and the squares that were cut out.
            Hidden(Show(flat, "Unroll", Cylinder(0.07f, FloorDraftPuzzle.SheetSize), paper));
            var blade = new MeshParts(1); blade.Beam(Vector3.zero, new Vector3(0, 0.05f, 0), 0.012f); blade.Box(new Vector3(0, 0.095f, 0), new Vector3(0.026f, 0.11f, 0.008f));
            var grip = new MeshParts(1); grip.Beam(new Vector3(0, 0.15f, 0), new Vector3(0, 0.29f, 0), 0.034f);
            var knife = Show(flat, "Knife", blade.ToMesh("Blade"), Paper("Knife blade", new Color(0.75f, 0.78f, 0.8f), 0.7f));
            Show(knife.transform, "Grip", grip.ToMesh("Grip"), Paper("Knife grip", new Color(0.55f, 0.14f, 0.08f), 0.6f)); Hidden(knife);
            var slit = new MeshParts(1); Piece(slit, 0, -0.008f, 1, 0.008f, 0); var cut = slit.ToMesh("Cut"); var black = Plain("Cut", Color.black, 0);
            for (int i = 0; i < 4; i++) Hidden(Show(flat, "Cut " + i, cut, black));
            var pin = new MeshParts(1); pin.Box(new Vector3(0, 0, -0.012f), new Vector3(0.045f, 0.045f, 0.024f)); var pinMesh = pin.ToMesh("Pin"); var iron = Paper("Pin", new Color(0.65f, 0.12f, 0.08f), 0.8f);
            for (int i = 0; i < 2; i++) Hidden(Show(flat, "Pin " + i, pinMesh, iron));
            var scraps = new GameObject("Scraps").transform; scraps.SetParent(sheet, false);
            for (int i = 0; i < FloorDraftPuzzle.Scraps; i++) Hidden(Show(scraps, "Scrap " + i, square, paper, line));
            foreach (var renderer in scraps.GetComponentsInChildren<Renderer>(true)) renderer.shadowCastingMode = ShadowCastingMode.Off;
            // The frame around the square looked at.
            var aim = new MeshParts(1);
            foreach (var (a, b) in new[] { (new Vector2(-1, -1), new Vector2(-1, 1)), (new Vector2(-1, 1), new Vector2(1, 1)), (new Vector2(1, 1), new Vector2(1, -1)), (new Vector2(1, -1), new Vector2(-1, -1)) })
                aim.Beam(a * (inner - 0.004f), b * (inner - 0.004f), 0.012f);
            Hidden(Show(flat, "Aim", aim.ToMesh("Aim"), Paper("Aim", new Color(0.1f, 0.95f, 0.5f), 1)));
            foreach (var renderer in flat.GetComponentsInChildren<Renderer>(true)) renderer.shadowCastingMode = ShadowCastingMode.Off;
            Hidden(flat.gameObject);
        }

        // The part of the walker that plays the puzzle, with everything it needs as saved references (Play mode loads the scene anew).
        private static FloorDraftPuzzle AddPuzzle(FloorOneMap map, Transform root, FloorDraftWalker walker)
        {
            var puzzle = walker.gameObject.AddComponent<FloorDraftPuzzle>();
            puzzle.Walker = walker; puzzle.Root = root.Find("Puzzle");
            puzzle.PlaceNames = map.stones.Select(s => s.n).ToArray();
            puzzle.Spots = map.OpenItems().Select(i => walker.Things.GetChild(System.Array.IndexOf(map.items, i))).ToArray();
            puzzle.Symbols = Enumerable.Range(0, StonePuzzleDeal.Symbols).Select(s => SymbolMesh(s, SymbolSize, SymbolLine)).ToArray();
            puzzle.Red = Paper("Symbol red", SymbolRed, 0.9f); puzzle.Blue = Paper("Symbol blue", SymbolBlue, 0.9f);
            puzzle.SheetMaterials = puzzle.Root.Find("Sheet").GetComponentsInChildren<Renderer>(true).Where(r => r.name != "Aim" && !r.name.Contains(" symbol "))
                .SelectMany(r => r.sharedMaterials).Concat(new[] { puzzle.Red, puzzle.Blue }).Distinct().ToArray();
            puzzle.WallSymbols = Enumerable.Range(0, StonePuzzleDeal.Symbols).Select(s => SymbolMesh(s, 0.33f, 0.036f)).ToArray();
            puzzle.WallWhite = wallWhite; puzzle.WallRed = wallRed; puzzle.WallBlue = wallBlue;
            puzzle.PaperWaiting = paperWaiting; puzzle.PaperBurning = paperBurning; puzzle.PaperGlowing = paperGlowing;
            puzzle.DarkRooms = map.rooms.Where(r => r.light == "dark").Select(r => Rect.MinMaxRect(r.r[0], r.r[1], r.r[2], r.r[3])).ToArray();
            return puzzle;
        }

        // One symbol as flat lines of this width in a square of this size, facing local -z.
        private static Mesh SymbolMesh(int symbol, float size, float width)
        {
            var parts = new MeshParts(1);
            float inside = size - width;
            Vector3 Point(float[] line, int k) => new Vector3((line[k] - 0.5f) * inside, (line[k + 1] - 0.5f) * inside, 0);
            foreach (var line in StoneSymbols.Lines(symbol))
                for (int k = 2; k < line.Length; k += 2)
                {
                    Vector3 a = Point(line, k - 2), b = Point(line, k), along = (b - a).normalized * width / 2, across = new Vector3(-along.y, along.x, 0);
                    // Half a line longer at both ends, so that the corners close.
                    parts.Quad(0, a - along - across, b + along - across, b + along + across, a - along + across, Vector3.back, v => Vector2.zero);
                }
            return parts.ToMesh("Symbol " + symbol);
        }
    }
}

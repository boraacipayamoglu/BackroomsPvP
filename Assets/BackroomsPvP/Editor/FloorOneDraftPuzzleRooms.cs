using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace BackroomsPvP.Editor
{
    // The fire room, the colour room, the glasses and the marks of the trail, on the test floor and on the game's saved floor.
    // FloorDraftPuzzleRooms moves them there and StoneRoomsView here.
    internal static partial class FloorOneDraft
    {
        private static FloorOneMap.Block StationBlock(FloorOneMap map, string station)
        {
            var room = map.rooms.First(r => r.n == station).r;
            return map.solids.FirstOrDefault(s => !s.full && s.r[0] > room[0] && s.r[1] > room[1] && s.r[2] < room[2] && s.r[3] < room[3]);
        }

        private static Vector3 BlockIn(FloorOneMap map, string station)
        {
            var block = StationBlock(map, station);
            return block == null ? map.Middle(station) : new Vector3((block.r[0] + block.r[2]) / 2, 0, (block.r[1] + block.r[3]) / 2);
        }

        // A side of the block that stands free in the middle of a station, with the directions of a wall place.
        private static Transform BlockSide(FloorOneMap map, Transform parent, string name, string station, Vector3 into)
        {
            var block = StationBlock(map, station).r;
            var side = new GameObject(name).transform; side.SetParent(parent, false);
            side.SetPositionAndRotation(new Vector3(into.x > 0 ? block[0] : block[2], 0, (block[1] + block[3]) / 2), Quaternion.LookRotation(into));
            return side;
        }

        // The end of a pipe at the height of a mouth, with a wider rim.
        private static GameObject PipeEnd(Transform parent, string name, float x, Material metal, Material black)
        {
            var pipe = new GameObject(name).transform; pipe.SetParent(parent, false); pipe.localPosition = new Vector3(x, 1.45f, 0);
            foreach (var (part, radius, length, z, look) in new[] { ("Tube", 0.06f, 0.26f, -0.13f, metal), ("Rim", 0.095f, 0.05f, -0.265f, metal), ("Opening", 0.07f, 0.004f, -0.293f, black) })
            {
                var t = Show(pipe, part, Cylinder(radius, length), look).transform;
                t.localPosition = new Vector3(0, 0, z); t.localRotation = Quaternion.Euler(0, 90, 0);
            }
            return pipe.gameObject;
        }

        private static Mesh Panel(string name, float width, float height, bool backToo = false)
        {
            var parts = new MeshParts(1); float w = width / 2, h = height / 2;
            parts.Quad(0, new Vector3(-w, -h, 0), new Vector3(w, -h, 0), new Vector3(w, h, 0), new Vector3(-w, h, 0), Vector3.back, v => Vector2.zero);
            if (backToo) parts.Quad(0, new Vector3(w, -h, 0), new Vector3(-w, -h, 0), new Vector3(-w, h, 0), new Vector3(w, h, 0), Vector3.forward, v => Vector2.zero);
            return parts.ToMesh(name);
        }

        private static readonly Color PipeMetal = new Color(0.5f, 0.34f, 0.2f);
        private static Material paperWaiting, paperBurning, paperGlowing, wallWhite, wallRed, wallBlue;

        // The room is dark: the fire is its light, and the papers glow only as much as paper beside a fire would.
        private static void BuildFire(FloorOneMap map, Transform puzzle)
        {
            var fire = BlockSide(map, puzzle, "Fire", "Station 3", Vector3.right);
            var brick = Plain("Hearth", new Color(0.3f, 0.2f, 0.16f), 0); var black = Plain("Hearth opening", Color.black, 0);
            void Part(string name, Material look, Vector3 at, Vector3 size) { var t = Show(fire, name, box, look).transform; t.localPosition = at; t.localScale = size; }
            const float x = FloorDraftPuzzle.FireX;
            foreach (float s in new[] { -1f, 1f }) Part("Hearth side", brick, new Vector3(x + s * 0.66f, 0.46f, -0.09f), new Vector3(0.22f, 0.92f, 0.18f));
            Part("Hearth top", brick, new Vector3(x, 0.99f, -0.11f), new Vector3(1.66f, 0.14f, 0.22f));
            Part("Hearth floor", brick, new Vector3(x, 0.04f, -0.15f), new Vector3(1.54f, 0.08f, 0.3f));
            Show(fire, "Opening", Panel("Hearth opening", 1.1f, 0.84f), black).transform.localPosition = new Vector3(x, 0.5f, -0.008f);
            var logs = new MeshParts(1);
            logs.Beam(new Vector3(x - 0.38f, 0.12f, -0.14f), new Vector3(x + 0.36f, 0.14f, -0.1f), 0.09f); logs.Beam(new Vector3(x - 0.3f, 0.2f, -0.07f), new Vector3(x + 0.4f, 0.17f, -0.16f), 0.08f);
            Show(fire, "Logs", logs.ToMesh("Logs"), Plain("Logs", new Color(0.12f, 0.06f, 0.03f), 0));

            // Flames: pointed shapes with the foot at the origin, the yellow ones in front.
            var flames = new GameObject("Flames").transform; flames.SetParent(fire, false); flames.localPosition = new Vector3(x, 0.14f, 0);
            var flame = new MeshParts(1);
            flame.Quad(0, new Vector3(0, 0, 0), new Vector3(0.5f, 0.3f, 0), new Vector3(0, 1, 0), new Vector3(-0.5f, 0.3f, 0), Vector3.back, v => Vector2.zero);
            var shape = flame.ToMesh("Flame"); var orange = Paper("Flame orange", new Color(1, 0.36f, 0.05f), 1.15f); var yellow = Paper("Flame yellow", new Color(1, 0.72f, 0.2f), 1.1f);
            foreach (var (at, wide, high, hot) in new[] { (-0.34f, 0.24f, 0.42f, false), (-0.16f, 0.3f, 0.62f, false), (0.06f, 0.32f, 0.7f, false), (0.27f, 0.28f, 0.5f, false), (0.4f, 0.18f, 0.34f, false), (-0.2f, 0.16f, 0.34f, true), (0.03f, 0.19f, 0.42f, true), (0.24f, 0.15f, 0.28f, true) })
            {
                var t = Show(flames, hot ? "Yellow" : "Orange", shape, hot ? yellow : orange); t.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                t.transform.localPosition = new Vector3(at, 0, hot ? -0.17f : -0.13f); t.transform.localScale = new Vector3(wide, high, 1);
            }
            PointLight(fire, new Color(1, 0.55f, 0.22f), 0.8f);
            var light = fire.Find("Light").GetComponent<Light>(); light.transform.localPosition = new Vector3(x, 0.8f, -0.8f); light.intensity = FloorDraftPuzzle.FireLight; light.range = 9;

            paperWaiting = Paper("Fire paper", new Color(0.8f, 0.66f, 0.45f), 0.55f); paperBurning = Paper("Fire paper burning", new Color(0.8f, 0.66f, 0.45f), 0.55f);
            paperGlowing = Paper("Fire paper glowing", new Color(1, 0.83f, 0.4f), 1.15f);
            var ink = Paper("Fire ink", new Color(0.03f, 0.02f, 0.02f), 0.2f);
            var sheet = Panel("Fire paper", FloorDraftPuzzle.PaperSize, FloorDraftPuzzle.PaperSize, true);     // in a hand, others see its back
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
            {
                var paper = Show(fire, "Paper " + i, sheet, paperWaiting); paper.transform.localPosition = FloorDraftPuzzle.PaperHome(i);
                var sign = Show(paper, "Sign", SymbolMesh(i, 0.23f, 0.026f), ink); sign.transform.localPosition = new Vector3(0, 0, -0.003f);
                foreach (var renderer in paper.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            PipeEnd(fire, "Pipe", 0.98f, Plain("Voice pipe fire", PipeMetal, 0), black);
            BuildHand(puzzle);
        }

        // The survivor's right hand, seen by its owner: the origin is the middle of the paper, with the thumb before it and the fingers behind.
        private static void BuildHand(Transform puzzle)
        {
            var hand = new GameObject("Hand").transform; hand.SetParent(puzzle, false);
            var skin = new MeshParts(1); var wrist = new Vector3(0.05f, -0.33f, -0.03f);
            skin.Beam(wrist, new Vector3(0.02f, -0.19f, 0.02f), 0.085f);
            skin.Beam(new Vector3(-0.02f, -0.25f, -0.03f), new Vector3(-0.035f, -0.1f, -0.025f), 0.028f);
            for (int i = 0; i < 4; i++) skin.Beam(new Vector3(-0.012f + i * 0.025f, -0.2f, 0.025f), new Vector3(-0.025f + i * 0.03f, i == 3 ? -0.1f : -0.07f, 0.022f), 0.022f);
            var sleeve = new MeshParts(1); sleeve.Beam(new Vector3(0.16f, -0.62f, -1.2f), wrist, 0.11f);
            foreach (var look in new[] { Show(hand, "Skin", skin.ToMesh("Hand"), Paper("Hand skin", new Color(0.72f, 0.5f, 0.38f), 0.45f)), Show(hand, "Sleeve", sleeve.ToMesh("Sleeve"), Paper("Hand sleeve", new Color(0.16f, 0.2f, 0.24f), 0.45f)) })
                look.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            hand.gameObject.SetActive(false);
        }

        // The left fist that knocks on a pipe (StonePipesView), seen by its owner: the origin is where the knuckles touch, and the
        // arm comes from behind them. It has the looks of the hand.
        private static void BuildFist(Transform puzzle)
        {
            var fist = new GameObject("Fist").transform; fist.SetParent(puzzle, false);
            var skin = new MeshParts(1); var wrist = new Vector3(0, -0.02f, -0.21f);
            skin.Beam(wrist, new Vector3(0, -0.012f, -0.1f), 0.05f);
            skin.Beam(new Vector3(0, -0.016f, -0.125f), new Vector3(0, -0.016f, -0.04f), 0.066f);
            for (int i = 0; i < 4; i++)
            {
                // Over the back of the hand to a knuckle, down the front of the fist and back into the palm.
                float x = -0.037f + i * 0.0245f, high = i == 0 || i == 3 ? 0.01f : 0.018f;
                skin.Beam(new Vector3(x * 0.7f, high - 0.012f, -0.13f), new Vector3(x, high, -0.013f), 0.022f);
                skin.Beam(new Vector3(x, high, -0.013f), new Vector3(x, high - 0.05f, -0.018f), 0.0225f);
                skin.Beam(new Vector3(x, high - 0.05f, -0.018f), new Vector3(x, high - 0.05f, -0.07f), 0.021f);
            }
            skin.Beam(new Vector3(0.04f, -0.006f, -0.13f), new Vector3(0.056f, -0.018f, -0.06f), 0.028f);     // the thumb
            skin.Beam(new Vector3(0.056f, -0.018f, -0.06f), new Vector3(0.02f, -0.044f, -0.02f), 0.024f);
            var sleeve = new MeshParts(1); sleeve.Beam(new Vector3(-0.05f, -0.3f, -1.25f), wrist + Vector3.forward * 0.03f, 0.085f);
            foreach (var (part, mesh) in new[] { ("Skin", skin.ToMesh("Fist")), ("Sleeve", sleeve.ToMesh("Fist sleeve")) })
                Show(fist, part, mesh, puzzle.Find("Hand/" + part).GetComponent<Renderer>().sharedMaterial).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            fist.gameObject.SetActive(false);
        }

        // Eight white symbols on a dark board, between the pipe from the fire and the pipe to the stones.
        private static void BuildColours(FloorOneMap map, Transform puzzle)
        {
            var wall = BlockSide(map, puzzle, "Colours", "Station 1", Vector3.left);
            Show(wall, "Board", Panel("Board", 1.6f, 0.95f), Paper("Colour board", new Color(0.07f, 0.07f, 0.075f), 0.4f)).transform.localPosition = new Vector3(0, 1.5f, -0.008f);
            wallWhite = Paper("Wall symbol white", new Color(0.92f, 0.92f, 0.88f), 0.95f); wallRed = Paper("Wall symbol red", SymbolRed, 1); wallBlue = Paper("Wall symbol blue", SymbolBlue, 1);
            for (int slot = 0; slot < StonePuzzleDeal.Symbols; slot++)
                Show(wall, "Symbol " + slot, SymbolMesh(slot, WallSymbolSize, WallSymbolLine), wallWhite).transform.localPosition = new Vector3((slot % 4 - 1.5f) * 0.385f, slot < 4 ? 1.72f : 1.28f, -0.014f);
            foreach (var renderer in wall.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;
            var metal = Plain("Voice pipe colours", PipeMetal, 0.45f); var black = Plain("Pipe opening", Color.black, 0);
            PipeEnd(wall, "Pipe in", -0.89f, metal, black); PipeEnd(wall, "Pipe out", 0.89f, metal, black);
        }

        // The glasses on their wooden case, so that they show from a few metres: one red and one blue glass.
        private static void BuildGlasses(Transform puzzle)
        {
            var all = new GameObject("Glasses").transform; all.SetParent(puzzle, false);
            var frame = Plain("Glasses frame", new Color(0.12f, 0.1f, 0.09f), 0.5f); var wood = Plain("Glasses case", new Color(0.42f, 0.27f, 0.14f), 0.25f);
            var body = Show(all, "Case", box, wood).transform; body.localPosition = new Vector3(0, 0.09f, 0); body.localScale = new Vector3(0.36f, 0.18f, 0.24f);
            var parts = new MeshParts(1);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 c = new Vector3(s * 0.085f, 0.265f, -0.04f); const float e = 0.06f;
                var corner = new[] { new Vector3(-e, -e), new Vector3(e, -e), new Vector3(e, e), new Vector3(-e, e) };
                for (int i = 0; i < 4; i++) parts.Beam(c + corner[i], c + corner[(i + 1) % 4], 0.016f);
                parts.Beam(c + new Vector3(s * e, 0.03f, 0), c + new Vector3(s * e, 0, 0.16f), 0.013f);
                var lens = Show(all, s < 0 ? "Red glass" : "Blue glass", box, Plain(s < 0 ? "Red glass" : "Blue glass", s < 0 ? SymbolRed : SymbolBlue, 0.8f)).transform;
                lens.localPosition = c; lens.localScale = new Vector3(0.11f, 0.11f, 0.006f);
            }
            parts.Beam(new Vector3(-0.03f, 0.275f, -0.04f), new Vector3(0.03f, 0.275f, -0.04f), 0.014f);
            Show(all, "Frame", parts.ToMesh("Glasses frame"), frame);
            Hidden(all.gameObject);
        }

        // Flat faint green patches that also show in the dark.
        private static void BuildTrail(Transform puzzle)
        {
            var trail = new GameObject("Trail").transform; trail.SetParent(puzzle, false);
            var parts = new MeshParts(1); const int sides = 10;
            for (int i = 0; i < sides; i += 2)
            {
                Vector3 At(int k) { float a = k * Mathf.PI * 2 / sides, r = 0.15f * (k % 3 == 0 ? 0.8f : 1); return new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); }
                parts.Quad(0, Vector3.zero, At(i), At(i + 1), At(i + 2), Vector3.up, v => Vector2.zero);
            }
            var mesh = parts.ToMesh("Trail mark"); var green = Paper("Trail", new Color(0.35f, 0.6f, 0.2f), 0.6f);
            for (int i = 0; i < FloorDraftPuzzle.TrailSize; i++)
            {
                var mark = Show(trail, "Mark " + i, mesh, green); mark.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Hidden(mark);
            }
        }
    }
}

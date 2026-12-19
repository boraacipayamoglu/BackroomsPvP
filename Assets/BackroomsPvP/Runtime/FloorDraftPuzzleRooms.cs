#if UNITY_EDITOR
using System;
using UnityEngine;

namespace BackroomsPvP
{
    // The fire room, the colour room and the trail of the cursed hand. The fire stands at the west side of the block in Station 3
    // and the symbols hang on the east side of the block in Station 1; both have the directions of a wall place.
    public sealed partial class FloorDraftPuzzle
    {
        public const float PutSeconds = 1;
        public const float FireX = -0.2f, FireY = 0.42f, FireZ = -0.2f, PaperSize = 0.3f, PaperStep = 0.4f;
        public const int TrailSize = 60;                                        // 10 s of sprinting leave about 55 marks
        private const float TrailMetres = 1, TrailSeconds = 10, TrailFade = 3, BackSeconds = 0.6f, CrumbleSeconds = 0.8f, FireHalf = 1.25f;

        // Filled by FloorOneDraft.
        public Mesh[] WallSymbols = new Mesh[0];
        public Material WallWhite, WallRed, WallBlue, PaperWaiting, PaperBurning, PaperGlowing;

        public FireRules Fire { get; private set; }
        public bool ShowTrail = true;                                           // T

        private Transform fire, colours, glasses;
        private Transform[] papers, flames, marks; private float[] toFire; private Vector3[] flameSize; private Light fireLight;
        private double[] markUntil; private int nextMark; private Vector3 lastBody; private float sinceMark; private bool hadGlasses;
        private Color paperColour, paperGlow;

        // Eight papers in two rows of four, in the order of the symbols: the order says nothing.
        public static Vector3 PaperHome(int symbol) => new Vector3(FireX + (symbol % 4 - 1.5f) * PaperStep, symbol < 4 ? 1.72f : 1.3f, -0.015f);

        // The colour of a symbol on the wall of the colour room, as it is drawn now.
        public SymbolColour Seen(int symbol) => Carrying == Carried.Glasses && !Walker.Monster ? Deal.Colour(symbol) : SymbolColour.White;

        public int TrailMarks { get { int n = 0; foreach (double until in markUntil) if (until > Now) n++; return n; } }

        private void NewRooms()
        {
            fire = Root.Find("Fire"); colours = Root.Find("Colours"); glasses = Root.Find("Glasses");
            if (papers == null)
            {
                papers = new Transform[StonePuzzleDeal.Symbols];
                for (int i = 0; i < papers.Length; i++) papers[i] = fire.Find("Paper " + i);
                var burning = fire.Find("Flames"); flames = new Transform[burning.childCount]; flameSize = new Vector3[flames.Length];
                for (int i = 0; i < flames.Length; i++) { flames[i] = burning.GetChild(i); flameSize[i] = flames[i].localScale; }
                fireLight = fire.GetComponentInChildren<Light>();
                var trail = Root.Find("Trail"); marks = new Transform[trail.childCount];
                for (int i = 0; i < marks.Length; i++) marks[i] = trail.GetChild(i);
                paperColour = PaperWaiting.GetColor("_BaseColor"); paperGlow = PaperWaiting.GetColor("_EmissionColor");
                // Nothing shows these yet, so FloorDraftWalker.RestoreGlow has not reached them.
                foreach (var m in new[] { WallWhite, WallRed, WallBlue, PaperWaiting, PaperBurning, PaperGlowing }) m.EnableKeyword("_EMISSION");
            }
            toFire = new float[papers.Length];
            markUntil = new double[marks.Length]; nextMark = 0; sinceMark = 0; lastBody = Walker.transform.position;
            for (int slot = 0; slot < StonePuzzleDeal.Symbols; slot++) colours.Find("Symbol " + slot).GetComponent<MeshFilter>().sharedMesh = WallSymbols[Deal.WallSymbol(slot)];
            hadGlasses = true; ShowColours();
            AnimateFire(0); AnimateTrail();
        }

        private void Rooms(float dt) { ShowColours(); AnimateFire(dt); LeaveTrail(); AnimateTrail(); }

        private void ShowColours()
        {
            bool worn = Carrying == Carried.Glasses && !Walker.Monster;
            if (worn == hadGlasses) return;
            hadGlasses = worn;
            for (int slot = 0; slot < StonePuzzleDeal.Symbols; slot++)
            {
                var seen = Seen(Deal.WallSymbol(slot));
                colours.Find("Symbol " + slot).GetComponent<Renderer>().sharedMaterial = seen == SymbolColour.Red ? WallRed : seen == SymbolColour.Blue ? WallBlue : WallWhite;
            }
        }

        // A paper goes to the fire while E is held, burns for 3 s, and then crumbles or comes back glowing. Until then nothing tells which.
        private void AnimateFire(float dt)
        {
            for (int i = 0; i < papers.Length; i++)
            {
                var paper = papers[i]; var state = Fire.State(i, Now); float since = (float)Fire.Since(i, Now);
                bool going = heldFor > 0 && held.Act == Act.PutPaper && held.A == i;
                toFire[i] = going ? Smooth(Progress) : state == PaperState.Burning || state == PaperState.Burned ? 1 : Mathf.MoveTowards(toFire[i], 0, dt / BackSeconds);
                float gone = state == PaperState.Burned ? (since - (float)FireRules.BurnSeconds) / CrumbleSeconds : 0;
                if (paper.gameObject.activeSelf != gone < 1) paper.gameObject.SetActive(gone < 1);
                if (gone >= 1) continue;
                float t = toFire[i];
                var at = Vector3.Lerp(PaperHome(i), new Vector3(FireX, FireY, FireZ), t) + Vector3.back * (0.25f * Mathf.Sin(Mathf.PI * t));
                if (state == PaperState.Burning) at += new Vector3(Mathf.Sin(since * 9) * 0.012f, Mathf.Sin(since * 13) * 0.01f, 0);
                paper.localPosition = at - Vector3.up * (PaperSize / 2 * gone); paper.localRotation = Quaternion.Euler(0, 0, 12 * t);
                paper.localScale = new Vector3(1, Mathf.Max(0.01f, 1 - gone), 1);
                paper.GetComponent<Renderer>().sharedMaterial = state == PaperState.Burning || state == PaperState.Burned ? PaperBurning : state == PaperState.Survived ? PaperGlowing : PaperWaiting;
                if (state != PaperState.Burning && state != PaperState.Burned) continue;
                float heat = Mathf.Clamp01(since / (float)FireRules.BurnSeconds);
                PaperBurning.SetColor("_BaseColor", Color.Lerp(paperColour, Color.black, heat));
                PaperBurning.SetColor("_EmissionColor", Color.Lerp(Color.Lerp(paperGlow, new Color(1, 0.35f, 0.06f), heat * 1.5f), Color.black, gone));
            }
            float now = (float)(Now % 1000);
            for (int i = 0; i < flames.Length; i++)
            {
                float high = 0.75f + 0.5f * Mathf.PerlinNoise(now * 3.1f, i * 7.3f), wide = 0.85f + 0.3f * Mathf.PerlinNoise(now * 2.3f, i * 5.1f + 40);
                flames[i].localScale = Vector3.Scale(flameSize[i], new Vector3(wide, high, 1));
                flames[i].localRotation = Quaternion.Euler(0, 0, (Mathf.PerlinNoise(now * 2.7f, i * 3.7f + 80) - 0.5f) * 22);
            }
            if (fireLight != null) fireLight.intensity = FireLight * (0.85f + 0.3f * Mathf.PerlinNoise(now * 4, 0.5f));
        }
        public const float FireLight = 5;

        private Target AtFire(Ray ray, Vector3 body)
        {
            if (!AtWall(fire, FireHalf, WallTop, ray, body) || !Hit(fire, ray, out var on)) return default;
            for (int i = 0; i < papers.Length; i++)
            {
                var home = PaperHome(i);
                if (Mathf.Abs(on.x - home.x) > PaperStep / 2 || Mathf.Abs(on.y - home.y) > 0.21f) continue;
                var state = Fire.State(i, Now);
                if (state == PaperState.Survived) return new Target { Line = "The fire does not burn this paper." };
                if (state != PaperState.Waiting) return default;
                return Fire.Busy(Now) ? new Target { Line = "One paper at a time." } : new Target { Act = Act.PutPaper, A = i, Seconds = PutSeconds, Line = "Hold E to put the paper on the fire" };
            }
            return default;
        }

        // Every metre the cursed hand leaves a mark. A jump in the place (a new start) is not a way.
        private void LeaveTrail()
        {
            var body = Walker.transform.position; float way = Flat(body - lastBody); lastBody = body;
            if (!Cursed || Walker.Monster) { sinceMark = 0; return; }
            if (way > 2) return;
            sinceMark += way;
            if (sinceMark < TrailMetres) return;
            sinceMark -= TrailMetres;
            marks[nextMark].position = FloorBelow(body) + Vector3.up * 0.015f;
            markUntil[nextMark] = Now + TrailSeconds;
            nextMark = (nextMark + 1) % marks.Length;
        }

        private void AnimateTrail()
        {
            for (int i = 0; i < marks.Length; i++)
            {
                float left = (float)(markUntil[i] - Now); bool show = ShowTrail && left > 0;
                if (marks[i].gameObject.activeSelf != show) marks[i].gameObject.SetActive(show);
                if (show) marks[i].localScale = Vector3.one * Mathf.Clamp01(left / TrailFade);
            }
        }
    }
}
#endif

#if UNITY_EDITOR
using System;
using UnityEngine;

namespace BackroomsPvP
{
    // The fire room, the colour room and the trail of the cursed hand. The fire stands at the west side of the block in Station 3
    // and the symbols hang on the east side of the block in Station 1; both have the directions of a wall place.
    public sealed partial class FloorDraftPuzzle
    {
        public const float PutSeconds = 0.7f, TakeSeconds = 0.25f;
        public double HotLeft => heat.HotLeft(Now);
        public int HeldPaper { get; private set; } = -1;
        public const float FireX = -0.2f, FireY = 0.42f, FireZ = -0.2f, PaperSize = 0.3f, PaperStep = 0.4f;
        public const int TrailSize = 60;                                        // 10 s of sprinting leave about 55 marks
        private const float TrailMetres = 1, TrailSeconds = 10, TrailFade = 3, BackSeconds = 0.6f, CrumbleSeconds = 0.8f, FireHalf = 1.25f, OnFloor = 0.012f;
        // What is in the hand stands here in the view, drawn at half its size and distance: it looks the same and never goes into a wall.
        private static readonly Vector3 InView = new Vector3(0.27f, -0.2f, 0.62f); private const float InViewSize = 0.5f;

        // Filled by FloorOneDraft.
        public Mesh[] WallSymbols = new Mesh[0];
        public Material WallWhite, WallRed, WallBlue, PaperWaiting, PaperBurning, PaperGlowing;

        public FireRules Fire { get; private set; }
        public bool ShowTrail = true;                                           // T

        private Transform fire, colours, glasses, hand; private Renderer skin; private Color skinColour, skinGlow;
        private Transform[] papers, flames, marks; private float[] toFire; private Vector3[] flameSize; private Light fireLight;
        private double[] markUntil; private int nextMark; private Vector3 lastBody; private float sinceMark; private bool hadGlasses;
        private Color paperColour, paperGlow; private MaterialPropertyBlock tint;
        private bool[] lying;                                                   // put down somewhere, not on its wall
        private HandHeat heat; private float reach, taken = 1; private Vector3 takenAt; private Quaternion takenTurn;

        // Eight papers in two rows of four, in the order of the symbols: the order says nothing.
        public static Vector3 PaperHome(int symbol) => new Vector3(FireX + (symbol % 4 - 1.5f) * PaperStep, symbol < 4 ? 1.72f : 1.3f, -0.015f);

        // The colour of a symbol on the wall of the colour room, as it is drawn now.
        public SymbolColour Seen(int symbol) => Carrying == Carried.Glasses && !Walker.Monster ? Deal.Colour(symbol) : SymbolColour.White;

        public int TrailMarks { get { int n = 0; foreach (double until in markUntil) if (until > Now) n++; return n; } }

        private void NewRooms()
        {
            fire = Root.Find("Fire"); colours = Root.Find("Colours"); glasses = Root.Find("Glasses"); hand = Root.Find("Hand");
            if (papers == null)
            {
                papers = new Transform[StonePuzzleDeal.Symbols];
                for (int i = 0; i < papers.Length; i++) papers[i] = fire.Find("Paper " + i);
                var burning = fire.Find("Flames"); flames = new Transform[burning.childCount]; flameSize = new Vector3[flames.Length];
                for (int i = 0; i < flames.Length; i++) { flames[i] = burning.GetChild(i); flameSize[i] = flames[i].localScale; }
                fireLight = fire.GetComponentInChildren<Light>();
                var trail = Root.Find("Trail"); marks = new Transform[trail.childCount];
                for (int i = 0; i < marks.Length; i++) marks[i] = trail.GetChild(i);
                paperColour = PaperWaiting.GetColor("_BaseColor"); paperGlow = PaperWaiting.GetColor("_EmissionColor"); tint = new MaterialPropertyBlock();
                skin = hand.Find("Skin").GetComponent<Renderer>(); skinColour = skin.sharedMaterial.GetColor("_BaseColor"); skinGlow = skin.sharedMaterial.GetColor("_EmissionColor");
                // Nothing shows these yet, so FloorDraftWalker.RestoreGlow has not reached them.
                foreach (var m in new[] { WallWhite, WallRed, WallBlue, PaperWaiting, PaperBurning, PaperGlowing, skin.sharedMaterial, hand.Find("Sleeve").GetComponent<Renderer>().sharedMaterial }) m.EnableKeyword("_EMISSION");
            }
            toFire = new float[papers.Length]; lying = new bool[papers.Length]; HeldPaper = -1; heat = default; reach = 0; taken = 1;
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

        // Where a paper lies in the fire: beside the others, as several can burn at once.
        private static Vector3 InFire(int i) => new Vector3(FireX + (i % 4 - 1.5f) * 0.12f, FireY, FireZ - i * 0.004f);
        private static Quaternion FireTurn(int i) => Quaternion.Euler(0, 0, i % 2 == 0 ? 12 : -9);

        // A paper in the fire burns, and then crumbles or comes back to its wall, glowing. Until then nothing tells which.
        private void AnimateFire(float dt)
        {
            bool going = heldFor > 0 && held.Act == Act.PutPaper;
            reach = going ? Smooth(Progress) : Mathf.MoveTowards(reach, 0, dt / BackSeconds); taken = Mathf.MoveTowards(taken, 1, dt / TakeSeconds);
            for (int i = 0; i < papers.Length; i++)
            {
                if (i == HeldPaper || lying[i]) continue;
                var paper = papers[i]; var state = Fire.State(i, Now); float since = (float)Fire.Since(i, Now);
                bool inside = state == PaperState.Burning || state == PaperState.Burned;
                toFire[i] = inside ? 1 : Mathf.MoveTowards(toFire[i], 0, dt / BackSeconds);
                float gone = state == PaperState.Burned ? (since - (float)FireRules.BurnSeconds) / CrumbleSeconds : 0;
                if (paper.gameObject.activeSelf != gone < 1) paper.gameObject.SetActive(gone < 1);
                if (gone >= 1) continue;
                float t = toFire[i];
                var at = Vector3.Lerp(PaperHome(i), InFire(i), t) + Vector3.back * (0.25f * Mathf.Sin(Mathf.PI * t));
                if (state == PaperState.Burning) at += new Vector3(Mathf.Sin(since * 9) * 0.012f, Mathf.Sin(since * 13) * 0.01f, 0);
                paper.localPosition = at - Vector3.up * (PaperSize / 2 * gone); paper.localRotation = Quaternion.Slerp(Quaternion.identity, FireTurn(i), t);
                paper.localScale = new Vector3(1, Mathf.Max(0.01f, 1 - gone), 1);
                var look = paper.GetComponent<Renderer>(); look.sharedMaterial = inside ? PaperBurning : state == PaperState.Survived ? PaperGlowing : PaperWaiting;
                if (!inside) { look.SetPropertyBlock(null); continue; }
                float burnt = Mathf.Clamp01(since / (float)FireRules.BurnSeconds);
                Tint(look, Color.Lerp(paperColour, Color.black, burnt), Color.Lerp(Color.Lerp(paperGlow, new Color(1, 0.35f, 0.06f), burnt * 1.5f), Color.black, gone));
            }
            HoldHand();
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

        private void Tint(Renderer look, Color colour, Color glowing)
        {
            tint.SetColor("_BaseColor", colour); tint.SetColor("_EmissionColor", glowing); look.SetPropertyBlock(tint);
        }

        // The hand with its paper: in front of the eye, and at the flames while E is held there. A hot hand is red, shakes and cools.
        // Called again after every move of the eye.
        public void HoldHand()
        {
            if (hand == null || Fire == null) return;
            float hot = (float)(HotLeft / HandHeat.HotSeconds);
            bool show = !Walker.Monster && !Escaped && (HeldPaper >= 0 || reach > 0 || hot > 0);
            if (hand.gameObject.activeSelf != show) hand.gameObject.SetActive(show);
            if (!show) return;
            var eye = Walker.Look; var view = Quaternion.LookRotation(eye.direction); var turn = view;
            var at = eye.origin + view * (InView * InViewSize); float size = InViewSize, t = Smooth(taken);
            if (HeldPaper >= 0) { at = Vector3.Lerp(takenAt, at, t); turn = Quaternion.Slerp(takenTurn, view, t); size = Mathf.Lerp(1, size, t); }
            int paper = Mathf.Max(0, HeldPaper);
            at = Vector3.Lerp(at, fire.TransformPoint(InFire(paper)), reach); turn = Quaternion.Slerp(turn, fire.rotation * FireTurn(paper), reach); size = Mathf.Lerp(size, 1, reach);
            if (hot > 0) at += view * new Vector3(Mathf.Sin((float)(Now % 1000) * 41), Mathf.Sin((float)(Now % 1000) * 53), 0) * (0.004f * hot);
            hand.SetPositionAndRotation(at, view); hand.localScale = Vector3.one * size;
            Tint(skin, Color.Lerp(skinColour, new Color(0.9f, 0.08f, 0.03f), hot), Color.Lerp(skinGlow, new Color(0.7f, 0.06f, 0.02f), hot));
            if (HeldPaper < 0) return;
            papers[HeldPaper].SetPositionAndRotation(at, turn); papers[HeldPaper].localScale = Vector3.one * size;
        }

        // From its wall or from the floor. What was carried stays there; a paper changed at the wall hangs in its own place again.
        private void TakePaper(int i)
        {
            var t = papers[i]; takenAt = t.position; takenTurn = t.rotation; taken = 0; reach = 0;
            if (lying[i]) { if (Carrying != Carried.None) PutAt(Carrying, t.position - Vector3.up * OnFloor); }
            else if (Carrying != Carried.None && Carrying != Carried.Paper) PutAt(Carrying, FloorBelow(fire.TransformPoint(0.85f, 0.1f, -0.35f)));
            lying[i] = false; HeldPaper = i; Carrying = Carried.Paper;
        }

        private void LayPaper(Vector3 floor)
        {
            var t = papers[HeldPaper]; lying[HeldPaper] = true; HeldPaper = -1;
            t.SetPositionAndRotation(floor + Vector3.up * OnFloor, Quaternion.Euler(90, Walker.transform.eulerAngles.y, 0)); t.localScale = Vector3.one;
        }

        private void PutPaperIn()
        {
            if (!Fire.Put(HeldPaper, Now)) return;
            heat.Reach(Now); HeldPaper = -1; Carrying = Carried.None;
        }

        private Target AtFire(Ray ray, Vector3 body)
        {
            if (!AtWall(fire, FireHalf, WallTop, ray, body) || !Hit(fire, ray, out var on)) return default;
            if (on.y < 0.95f && Mathf.Abs(on.x - FireX) < 0.65f)
            {
                if (HotLeft > 0) return new Target { Line = $"Your hand is hot. It cools down in {Math.Ceiling(HotLeft):0} s." };
                if (Carrying == Carried.Paper) return new Target { Act = Act.PutPaper, A = HeldPaper, Seconds = PutSeconds, Line = "Hold E to put the paper into the fire" };
                for (int i = 0; i < papers.Length; i++) if (Fire.State(i, Now) == PaperState.Waiting) return new Target { Line = "Take a paper first." };
                return default;
            }
            for (int i = 0; i < papers.Length; i++)
            {
                var home = PaperHome(i);
                if (i == HeldPaper || lying[i] || Mathf.Abs(on.x - home.x) > PaperStep / 2 || Mathf.Abs(on.y - home.y) > 0.21f) continue;
                var state = Fire.State(i, Now);
                if (state == PaperState.Survived) return new Target { Line = "The fire does not burn this paper." };
                return state != PaperState.Waiting ? default : new Target { Act = Act.TakePaper, A = i, Line = Carrying == Carried.None ? "Press E to take this paper" : "Press E to change " + NameOf(Carrying) + " for this paper" };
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

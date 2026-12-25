using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP
{
    // The stun gun's bolt and the sparks on the monster, on one computer (decision 137). Only looks: jagged lines that glow, and one lamp.
    public sealed class StunView
    {
        private const float BoltSeconds = 0.25f, Step = 0.05f, SparkStep = 0.08f;      // how long the bolt shows, and how often the lines jump
        private const int BoltPoints = 12, SparkPoints = 5, Sparks = 6;
        private const float BodyRound = 0.43f, SparkLong = 0.7f;
        private static readonly Color Glow = new Color(1, 1.7f, 2.6f), Shine = new Color(0.5f, 0.72f, 1);

        private readonly Transform root; private readonly LineRenderer bolt; private readonly LineRenderer[] sparks = new LineRenderer[Sparks];
        private readonly Light lamp;
        private Vector3 from, at; private Transform target; private float boltLeft, clock;

        public StunView(FindSet set)
        {
            root = new GameObject("Stun gun's bolt").transform; root.SetParent(set.transform, false);
            // The look of the gun's prongs, as light.
            var looks = set.Piece(FindKind.StunGun).GetComponent<Renderer>().sharedMaterials; var look = looks[looks.Length - 1];
            bolt = Line("Bolt", BoltPoints, 0.022f, look); bolt.widthCurve = AnimationCurve.Linear(0, 0.2f, 0.4f, 1);     // thin where it leaves the gun, close to the eye
            for (int i = 0; i < Sparks; i++) sparks[i] = Line("Spark " + i, SparkPoints, 0.02f, look);
            lamp = new GameObject("Lamp").AddComponent<Light>(); lamp.transform.SetParent(root, false);
            lamp.type = LightType.Point; lamp.color = Shine; lamp.range = 6; lamp.shadows = LightShadows.None; lamp.enabled = false;
        }

        private LineRenderer Line(string name, int points, float wide, Material look)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>(); line.transform.SetParent(root, false);
            line.useWorldSpace = true; line.positionCount = points; line.widthMultiplier = wide; line.sharedMaterial = look; line.enabled = false;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false;
            var tint = new MaterialPropertyBlock(); tint.SetColor("_BaseColor", Color.black); tint.SetColor("_EmissionColor", Glow); line.SetPropertyBlock(tint);
            return line;
        }

        // The bolt goes from the gun to a place in the world, or to a place at the body of the one who took it.
        public void Shoot(Vector3 muzzle, Transform body, Vector3 end) { from = muzzle; target = body; at = end; boltLeft = BoltSeconds; }

        // Every frame. body: the monster that the gun holds, or null; left: for how long still.
        public void Show(float dt, Transform body, float left)
        {
            clock += dt; boltLeft = Mathf.Max(0, boltLeft - dt);
            bool shoots = boltLeft > 0, sparkles = body != null && left > 0;
            if (bolt.enabled != shoots) bolt.enabled = shoots;
            Vector3 end = target != null ? target.position + at : at;
            if (shoots)
            {
                int seed = (int)(clock / Step) * 97; Vector3 way = end - from; float jag = Mathf.Min(0.09f, way.magnitude * 0.06f);
                for (int i = 0; i < BoltPoints; i++)
                {
                    float t = i / (BoltPoints - 1f), loose = Mathf.Min(1, Mathf.Min(i, BoltPoints - 1 - i));
                    bolt.SetPosition(i, from + way * t + Off(seed + i * 3) * (jag * loose));
                }
            }
            for (int s = 0; s < Sparks; s++)
            {
                // They jump one after another, and in the last second there are fewer.
                bool shows = sparkles && s < Mathf.CeilToInt(Mathf.Clamp01(left) * Sparks);
                if (sparks[s].enabled != shows) sparks[s].enabled = shows;
                if (!shows) continue;
                int seed = (int)(clock / SparkStep + s * 0.37f) * 131 + s * 17;
                float turn = Any(seed) * 2 * Mathf.PI, high = 0.35f + Any(seed + 1) * 1.35f; Vector3 middle = body.position + Vector3.up * high, side = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                Vector3 along = (Vector3.Cross(side, Vector3.up) * (Any(seed + 2) - 0.5f) + Vector3.up * (Any(seed + 3) - 0.5f)).normalized;
                for (int i = 0; i < SparkPoints; i++)
                {
                    Vector3 point = side * BodyRound + along * ((i / (SparkPoints - 1f) - 0.5f) * SparkLong) + Off(seed + 5 + i * 3) * 0.05f; float high2 = point.y; point.y = 0;
                    sparks[s].SetPosition(i, middle + point.normalized * Mathf.Max(BodyRound, point.magnitude) + Vector3.up * high2);        // on the skin, never in the body
                }
            }
            bool lit = shoots || sparkles;
            if (lamp.enabled != lit) lamp.enabled = lit;
            if (!lit) return;
            lamp.transform.position = sparkles ? body.position + Vector3.up * 1.1f + body.forward * 0.8f : end - (end - from).normalized * 0.3f;
            lamp.intensity = shoots ? 6 * boltLeft / BoltSeconds + 1.5f : 1.2f + 0.6f * Any((int)(clock / 0.2f));
        }

        private static float Any(int seed)
        {
            uint h = unchecked((uint)seed * 2654435761u); h ^= h >> 15; h = unchecked(h * 0x85EBCA6Bu); h ^= h >> 13;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
        private static Vector3 Off(int seed) => new Vector3(Any(seed) - 0.5f, Any(seed + 1) - 0.5f, Any(seed + 2) - 0.5f) * 2;

        public void Dispose() => GateView.Remove(root.gameObject);

#if UNITY_EDITOR || DEBUG
        internal bool BoltShown => bolt.enabled;
        internal (Vector3 From, Vector3 To) BoltEnds => (bolt.GetPosition(0), bolt.GetPosition(BoltPoints - 1));
        internal int SparksShown { get { int n = 0; foreach (var spark in sparks) if (spark.enabled) n++; return n; } }
        internal Vector3 SparkAt => sparks[0].GetPosition(SparkPoints / 2);
#endif
    }
}

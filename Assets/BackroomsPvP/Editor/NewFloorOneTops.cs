using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // What a survivor climbs on the new Floor 1, and that none of it is a safe place (decision 136, Docs/NewFloorMovingBuildPlan.md, task 12).
    // The monster neither jumps nor crouches. So its hit must reach whoever stands up there, and no block may be so big that a
    // survivor who hops over it is for ever quicker than the monster on its way around.
    public static partial class NewFloorOneAssets
    {
        private static void CheckTops(RoomTestRun run, JourneyFloorLayout floor, FloorOneMap map, Action<bool, string> check)
        {
            // The chase itself, first around two blocks whose answers are known.
            var hall = new Rect(0, 0, 8, 8.5f);
            ClimbChase.Block One(float width, float depth) => new ClimbChase.Block(new[] { 3f, 3f, 3 + width, 3 + depth }, 0.9f, true);
            check(ClimbChase.Play(new[] { One(1, 2) }, hall).safe > 0, "the chase does not see that a survivor dodges for ever around a block of 1.0 x 2.0 m");
            check(ClimbChase.Play(new[] { One(1, 1.5f) }, hall).safe == 0, "the chase finds a safe place around a block of 1.0 x 1.5 m, where there is none");
            var rooms = ClimbChase.Rooms(map);
            check(rooms.Count >= 3, "only " + rooms.Count + " rooms have something to climb: " + string.Join(", ", rooms));
            var tops = new List<(ClimbChase.Block block, string room)>();
            foreach (string room in rooms)
            {
                var blocks = ClimbChase.In(map, room, out var box);
                var (safe, open, where) = ClimbChase.Play(blocks, box);
                check(safe == 0, "in " + room + " a survivor who hops over the blocks dodges the monster for ever, from " + safe + " of " + open + " pairs of places, " + where);
                tops.AddRange(blocks.Where(b => b.Top).Select(b => (b, room)));
            }

            HandheldMapAssets.OnLayout(floor, () =>
            {
                const int bodies = ~0;
                int views = Physics.DefaultRaycastLayers;
                // Every top, for a body that crouches there: from some place on the floor the monster's hit reaches it.
                foreach (var (block, room) in tops)
                {
                    int places = 0; string safe = null;
                    float feet = block.Height + BodyRules.Skin, r = 0.35f - 0.02f;
                    for (float x = block.X0 - 0.125f; x <= block.X1 + 0.13f; x += 0.125f)
                        for (float z = block.Z0 - 0.125f; z <= block.Z1 + 0.13f; z += 0.125f)
                        {
                            var at = new Vector3(x, feet, z);
                            if (Physics.CheckCapsule(at + Vector3.up * 0.36f, at + Vector3.up * (BodyRules.CrouchHeight - 0.35f), r, bodies, QueryTriggerInteraction.Ignore)) continue;
                            places++;
                            if (safe == null && !StruckFromTheFloor(map, at, views)) safe = at.ToString("F2");
                        }
                    check(places > 0, "nobody fits on the " + block.Height + " m block at " + block + " in " + room);
                    check(safe == null, "the monster's hit does not reach a survivor on the " + block.Height + " m block at " + block + " in " + room + ", who crouches at " + safe);
                }

                // Nothing else on the floor is there to stand on: where the drawing has free floor a body finds the floor, and on a block its top.
                var openings = new HashSet<Vector2Int>(map.bars.Select(b => b.r).Concat(map.doors.Select(d => d.r)).Concat(map.doorways.Select(d => d.r)).Concat(map.gates.Select(g => g.r)).SelectMany(FloorOneMap.Cells));
                var others = new SortedDictionary<string, int>(); int looked = 0; var leaf = run.Exit.DoorLeaf.transform;
                foreach (var cell in map.CarvedCells)
                {
                    float ceiling = map.Ceiling(cell), top = map.IsFree(cell) ? 0 : map.BlockTop(cell);
                    if (openings.Contains(cell) || map.IsGrate(cell) || top > ceiling - 0.1f) continue;
                    foreach (var off in new[] { new Vector3(-0.125f, 0, -0.125f), new Vector3(0.125f, 0, -0.125f), new Vector3(-0.125f, 0, 0.125f), new Vector3(0.125f, 0, 0.125f) })
                    {
                        var from = FloorOneMap.Centre(cell) + off + Vector3.up * (ceiling - 0.05f); looked++;
                        if (Physics.Raycast(from, Vector3.down, out var hit, ceiling + 1, bodies, QueryTriggerInteraction.Ignore) && (Mathf.Abs(hit.point.y - top) <= 0.03f || hit.collider.transform.IsChildOf(leaf))) continue;
                        string what = hit.collider == null ? "a hole" : hit.collider.name + " at " + hit.point.y.ToString("0.0") + " m";
                        others.TryGetValue(what, out int count); others[what] = count + 1;
                    }
                }
                check(looked > 10000 && others.Count == 0, "a survivor finds something to stand on that the drawing does not have: " + string.Join(", ", others.Select(o => o.Key + " (" + o.Value + ")")));
            });
        }

        // The host's own steps of a jump (BodyMotion), from the floor all around every block of up to 1.5 m: walking, sprinting, upright and
        // tucked up. A block of up to 1.0 m is climbed from some place, a higher one from none, and nobody hangs on an edge.
        private static void CheckJumps(JourneyFloorLayout floor, FloorOneMap map, Action<bool, string> check)
        {
            const float step = 0.02f; int jumps = 0, low = 0, high = 0;
            HandheldMapAssets.OnLayout(floor, () =>
            {
                var jumper = new GameObject("Jump check") { hideFlags = HideFlags.DontSave };
                try
                {
                    var body = jumper.AddComponent<CharacterController>();
                    body.radius = 0.35f; body.skinWidth = BodyRules.Skin; body.slopeLimit = 45; body.height = BodyRules.StandHeight; body.center = Vector3.up * (BodyRules.StandHeight / 2);
                    foreach (var block in map.solids.Where(b => !b.full && b.h >= 0.5f && b.h <= 1.5f))
                    {
                        float[] r = block.r; string wrong = null; int climbed = 0; float width = (r[2] - r[0]) / 2, depth = (r[3] - r[1]) / 2;
                        for (int turn = 0; turn < 24; turn++)
                            for (int far = 0; far < 6; far++)
                                foreach (var (speed, tuck) in new[] { (4f, 9f), (5.5f, 9f), (4f, 0.16f), (5.5f, 0.3f) })
                                {
                                    Vector3 way = Quaternion.Euler(0, turn * 15, 0) * Vector3.forward;
                                    float edge = Mathf.Min(width / Mathf.Max(0.001f, Mathf.Abs(way.x)), depth / Mathf.Max(0.001f, Mathf.Abs(way.z))) + 0.44f + far * 0.25f;
                                    Vector3 feet = new Vector3(r[0] + width, far % 2 == 0 ? BodyRules.Skin + 0.01f : 0, r[1] + depth) - way * edge;   // or put right on the floor
                                    body.enabled = false;
                                    if (!map.IsFree(FloorOneMap.CellAt(feet)) || Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.64f, 0.34f, ~0, QueryTriggerInteraction.Ignore)) continue;
                                    jumper.transform.position = feet; BodyMotion.SetHeight(body, false); body.enabled = true; Physics.SyncTransforms();
                                    float rising = 0; bool ground = true, stood = false; jumps++;
                                    for (int i = -3; i < 100 && (i < 5 || !ground); i++)
                                    {
                                        ground = BodyMotion.Grounded(body);
                                        if (i == 0) { rising = BodyRules.JumpSpeed; stood = ground; }
                                        bool tucked = i * step >= tuck; if (tucked) BodyMotion.SetHeight(body, true);
                                        BodyMotion.Step(body, i < 0 ? Vector3.zero : way * (tucked ? BodyRules.CrouchSpeed : speed), ref rising, i != 0 && ground, step);
                                    }
                                    Vector3 end = jumper.transform.position; bool up = end.y > 0.4f; if (up && ground) climbed++;
                                    if (!stood) wrong = "from " + feet.ToString("F2") + ", where the body is not on the ground";
                                    else if (!ground || up && block.h > BodyRules.JumpApex + 0.001f) wrong = "from " + feet.ToString("F2") + " at " + speed + " m/s to " + end.ToString("F2") + (ground ? "" : ", where the body hangs");
                                }
                        check(wrong == null, "a jump at the " + block.h + " m block at " + string.Join(", ", r) + " goes " + wrong);
                        if (block.h > BodyRules.JumpApex + 0.001f) { high++; continue; }
                        low++; check(climbed > 0, "no jump gets onto the " + block.h + " m block at " + string.Join(", ", r));
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(jumper); }
            });
            check(low >= 10 && high >= 5 && jumps > 5000, "only " + jumps + " jumps at " + low + " low and " + high + " high blocks");
        }

        // Whether the monster, from some free place on the floor within its reach, has a free line to a body that crouches with its feet there.
        private static bool StruckFromTheFloor(FloorOneMap map, Vector3 feet, int views)
        {
            const float reach = 2f;
            for (int ring = 4; ring <= 7; ring++)
                for (int turn = 0; turn < 24; turn++)
                {
                    var from = Quaternion.Euler(0, turn * 15, 0) * Vector3.forward * (ring * reach / 7.2f) + new Vector3(feet.x, 0.1f, feet.z);
                    if (!map.IsFree(FloorOneMap.CellAt(from)) || Physics.CheckCapsule(from + Vector3.up * 0.4f, from + Vector3.up * 1.6f, 0.34f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var eye = new Vector3(from.x, BodyRules.Skin + BodyRules.StandEye, from.z);
                    foreach (float height in new[] { 0.3f, 0.6f, 0.9f })
                        if (!Physics.Linecast(eye, feet + Vector3.up * height, views, QueryTriggerInteraction.Ignore)) return true;
                }
            return false;
        }
    }

    // The chase in one room of the drawing, played to the end for every pair of places. The survivor goes over the blocks that a jump gets
    // onto and never misses one; the monster stays on the floor and goes around them. Both know where the other is. The survivor is lost
    // when the monster stands within the reach of its hit and no high block is between them. Solved backwards from the lost pairs, so each
    // pair is handled once. A grid of 0.125 m gives the same answers for this floor's rooms. In 48 other arrangements of blocks this grid
    // missed no safe place, and found three where the finer one has none: among desks of 1.5 m (2026-12-25). The monster has the slower
    // of its two speeds here; 5.0 m/s only makes it easier for it. 4.25 m/s is what a survivor averages who sprints whenever the bar allows it.
    // They do not follow ChaseSettings, so a try of other speeds never stops a build.
    internal sealed class ClimbChase
    {
        private const float Grid = 0.25f, Turn = 0.3125f, Monster = 4.8f, Survivor = 4.25f, JumpRun = 5.5f, Reach = 2f, Hides = 1.73f;
        private const float BlockGap = 0.43f, WallGap = 0.39f, Over = 0.2f, Around = 3f;    // a body's middle: from a block, from a wall, beside the top it stands on; the room looked at around the blocks
        private const float LongerWays = 1.028f;                                             // the grid makes a way so much longer; the survivor gets that back

        internal readonly struct Block
        {
            public readonly float X0, Z0, X1, Z1, Height; public readonly bool Top;           // Top: a survivor gets onto it
            public Block(float[] r, float height, bool top) { X0 = r[0]; Z0 = r[1]; X1 = r[2]; Z1 = r[3]; Height = height; Top = top; }
            public Block Climbed(bool top) => new Block(new[] { X0, Z0, X1, Z1 }, Height, top);
            public float Off(float x, float z) => Length(Mathf.Max(X0 - x, x - X1, 0), Mathf.Max(Z0 - z, z - Z1, 0));
            public float Gap(Block b) => Length(Mathf.Max(X0 - b.X1, b.X0 - X1, 0), Mathf.Max(Z0 - b.Z1, b.Z0 - Z1, 0));
            // Whether the straight line between two places goes through it.
            public bool Between(float x, float z, float u, float v)
            {
                float from = 0, to = 1;
                return Slab(x, u - x, X0, X1, ref from, ref to) && Slab(z, v - z, Z0, Z1, ref from, ref to) && to > from + 1e-5f;
            }
            private static bool Slab(float at, float way, float low, float high, ref float from, ref float to)
            {
                if (Mathf.Abs(way) < 1e-6f) return at > low && at < high;
                float a = (low - at) / way, b = (high - at) / way;
                from = Mathf.Max(from, Mathf.Min(a, b)); to = Mathf.Min(to, Mathf.Max(a, b));
                return true;
            }
            public override string ToString() => "(" + X0 + ", " + Z0 + ", " + X1 + ", " + Z1 + ")";
        }

        private static float Length(float a, float b) => Mathf.Sqrt(a * a + b * b);
        // How far a sprinting jump carries onto something this much higher.
        private static float JumpWay(float rise) => BodyRules.AirSeconds(rise) * JumpRun;

        private static Block Of(FloorOneMap map, FloorOneMap.Block b) => new Block(b.r, map.Top(b), false);
        private static bool Low(FloorOneMap.Block b) => !b.full && b.h <= BodyRules.JumpApex + 0.001f;

        // The rooms with a block that a jump gets onto from the floor.
        internal static List<string> Rooms(FloorOneMap map) =>
            map.solids.Where(Low).Select(b => map.RoomAt(FloorOneMap.Cells(b.r).First()).n).Distinct().ToList();

        // The part of a room around its low blocks: every block in it, and what is not this room as a wall.
        internal static List<Block> In(FloorOneMap map, string room, out Rect box)
        {
            bool Here(FloorOneMap.Block b) => FloorOneMap.Cells(b.r).Any(c => map.RoomAt(c) != null && map.RoomAt(c).n == room);
            var rects = map.rooms.Where(r => r.n == room).Select(r => r.r).ToArray(); var low = map.solids.Where(b => Low(b) && Here(b)).Select(b => b.r).ToArray();
            box = Rect.MinMaxRect(Mathf.Max(rects.Min(r => r[0]), low.Min(r => r[0]) - Around), Mathf.Max(rects.Min(r => r[1]), low.Min(r => r[1]) - Around),
                Mathf.Min(rects.Max(r => r[2]), low.Max(r => r[2]) + Around), Mathf.Min(rects.Max(r => r[3]), low.Max(r => r[3]) + Around));
            var area = box;
            var blocks = map.solids.Concat(map.mesh).Where(b => b.r[0] < area.xMax && b.r[2] > area.xMin && b.r[1] < area.yMax && b.r[3] > area.yMin).Select(b => Of(map, b)).ToList();
            float ceiling = map.rooms.Where(r => r.n == room).Min(r => r.h);
            for (bool more = true; more;)
            {
                more = false;
                for (int i = 0; i < blocks.Count; i++)
                {
                    var b = blocks[i];
                    if (b.Top || b.Height + BodyRules.CrouchHeight + BodyRules.Skin > ceiling) continue;
                    if (b.Height > BodyRules.JumpApex + 0.001f && !blocks.Any(from => from.Top && Climbs(from, b))) continue;
                    blocks[i] = b.Climbed(true); more = true;
                }
            }
            for (float x = box.xMin; x < box.xMax; x += FloorOneMap.Cell)
                for (float z = box.yMin; z < box.yMax; z += FloorOneMap.Cell)
                {
                    var other = map.RoomAt(FloorOneMap.CellAt(new Vector3(x + 0.1f, 0, z + 0.1f)));
                    if (other == null || other.n != room) blocks.Add(new Block(new[] { x, z, x + FloorOneMap.Cell, z + FloorOneMap.Cell }, FloorOneMap.MaxCeiling, false));
                }
            return blocks;
        }

        // One jump from the top of a block onto another one. A body stands with its middle up to 0.17 m beside the edge.
        private static bool Climbs(Block from, Block to) => to.Height - from.Height <= BodyRules.JumpApex + 0.001f && from.Gap(to) <= JumpWay(to.Height - from.Height) + 0.35f;

        // How many pairs of places (monster, survivor) the survivor can hold out from for ever, of all pairs where it is not lost at once.
        internal static (int safe, int open, string where) Play(IReadOnlyList<Block> blocks, Rect box) => new ClimbChase(blocks, box).Solve();

        private readonly IReadOnlyList<Block> blocks; private readonly Rect box; private readonly int nx, nz;
        // What a body stands on at each place of the grid: 0 the floor, else the highest block it would touch; -1 nobody.
        private readonly float[] level;
        private ClimbChase(IReadOnlyList<Block> blocks, Rect box)
        {
            this.blocks = blocks; this.box = box; nx = Mathf.RoundToInt(box.width / Grid) + 1; nz = Mathf.RoundToInt(box.height / Grid) + 1;
            level = new float[nx * nz];
            for (int c = 0; c < level.Length; c++)
            {
                float x = X(c), z = Z(c);
                if (Mathf.Min(Mathf.Min(x - box.xMin, box.xMax - x), Mathf.Min(z - box.yMin, box.yMax - z)) < WallGap) { level[c] = -1; continue; }
                foreach (var b in blocks)
                    if (level[c] >= 0 && b.Off(x, z) < BlockGap - 0.0001f) level[c] = b.Top ? Mathf.Max(level[c], b.Height) : -1;
            }
        }
        private float X(int c) => box.xMin + c / nz * Grid;
        private float Z(int c) => box.yMin + c % nz * Grid;
        private static bool Up(float from, float to) => to >= 0 && to - from <= BodyRules.JumpApex + 0.001f;

        private static readonly (int x, int z)[] Steps = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1), (2, 1), (2, -1), (-2, 1), (-2, -1), (1, 2), (1, -2), (-1, 2), (-1, -2) };
        private float[] way; private readonly List<int> near = new List<int>();

        // The places within one turn's way of a place, over the floor and, for the survivor, over the blocks.
        private void Near(int from, bool climbs, float far)
        {
            near.Clear(); near.Add(from); way[from] = 0;
            for (bool more = true; more;)
            {
                more = false;
                for (int h = 0, all = near.Count; h < all; h++)
                {
                    int a = near[h], ax = a / nz, az = a % nz;
                    for (int s = 0; s < Steps.Length; s++)
                    {
                        int x = ax + Steps[s].x, z = az + Steps[s].z;
                        if (x < 0 || z < 0 || x >= nx || z >= nz) continue;
                        int b = x * nz + z, one = b, two = b;       // the two places beside a slanted step; one of them must be open
                        if (s >= 8) { int hx = Steps[s].x / 2, hz = Steps[s].z / 2; one = (ax + hx) * nz + az + hz; two = (x - hx) * nz + z - hz; }
                        else if (s >= 4) { one = ax * nz + z; two = x * nz + az; }
                        if (climbs ? !(Up(level[a], level[b]) && (Up(level[a], level[one]) && Up(level[one], level[b]) || Up(level[a], level[two]) && Up(level[two], level[b])))
                            : !(level[b] == 0 && (level[one] == 0 || level[two] == 0))) continue;
                        float length = way[a] + (s < 4 ? 1 : s < 8 ? 1.41421356f : 2.23606798f);
                        if (length > far + 0.0001f || length >= way[b] - 0.0001f) continue;
                        if (way[b] == float.MaxValue) near.Add(b);
                        way[b] = length; more = true;
                    }
                }
            }
            if (climbs && level[from] > 0)
                foreach (var p in blocks)
                {
                    if (!p.Top || p.Height != level[from] || p.Off(X(from), Z(from)) > Over) continue;
                    foreach (var q in blocks)
                    {
                        if (!q.Top || q.Height - p.Height > BodyRules.JumpApex + 0.001f || p.Gap(q) == 0 && q.Height == p.Height) continue;
                        float jump = JumpWay(q.Height - p.Height) + 0.05f;
                        for (int c = 0; c < level.Length; c++)
                            if (level[c] == q.Height && way[c] == float.MaxValue && q.Off(X(c), Z(c)) <= Over && Length(X(c) - X(from), Z(c) - Z(from)) <= jump) { near.Add(c); way[c] = 0; }
                    }
                }
            foreach (int c in near) way[c] = float.MaxValue;
        }

        private (int safe, int open, string where) Solve()
        {
            way = Enumerable.Repeat(float.MaxValue, level.Length).ToArray();
            int[] floor = Enumerable.Range(0, level.Length).Where(c => level[c] == 0).ToArray(), all = Enumerable.Range(0, level.Length).Where(c => level[c] >= 0).ToArray();
            int nm = floor.Length, ns = all.Length;
            if ((long)nm * ns > 60000000) throw new InvalidOperationException("The chase is too big: " + nm + " places for the monster and " + ns + " for the survivor.");
            var indexM = new int[level.Length]; var indexS = new int[level.Length];
            for (int i = 0; i < nm; i++) indexM[floor[i]] = i;
            for (int i = 0; i < ns; i++) indexS[all[i]] = i;
            // Where the monster gets in a turn, from where the survivor gets to a place, and how many places the survivor can go to.
            var goes = new int[nm][]; var comes = new List<int>[ns]; var moves = new int[ns];
            for (int i = 0; i < nm; i++) { Near(floor[i], false, Monster * Turn / Grid); goes[i] = near.Select(c => indexM[c]).ToArray(); }
            for (int i = 0; i < ns; i++) comes[i] = new List<int>();
            for (int i = 0; i < ns; i++) { Near(all[i], true, Survivor * Turn / Grid * LongerWays); moves[i] = near.Count; foreach (int c in near) comes[indexS[c]].Add(i); }
            var from = comes.Select(l => l.ToArray()).ToArray();

            var free = new bool[nm * ns]; var lost = new bool[nm * ns]; var taken = new bool[nm * ns];     // lost: it is the survivor's turn; taken: the monster's
            var left = new ushort[nm * ns]; var queue = new int[nm * ns]; int head = 0, tail = 0, open = 0;
            for (int m = 0; m < nm; m++)
                for (int s = 0; s < ns; s++)
                {
                    int at = m * ns + s;
                    free[at] = !Strikes(floor[m], all[s]); left[at] = (ushort)moves[s];
                    if (free[at]) open++; else { lost[at] = true; queue[tail++] = at; }
                }
            while (head < tail)
            {
                int at = queue[head++], m = at / ns, s = at % ns;
                // The survivor is lost here on its own turn: so it is when the monster, whose turn it is, can come here, or is here and in reach.
                foreach (int before in goes[m]) Take(before, s);
                if (!free[at]) Take(m, s);
            }
            void Take(int m, int s)
            {
                int at = m * ns + s;
                if (taken[at]) return;
                taken[at] = true;
                foreach (int before in from[s])
                {
                    int state = m * ns + before;
                    if (lost[state] || --left[state] > 0) continue;
                    lost[state] = true; queue[tail++] = state;
                }
            }
            int safe = 0, first = -1;
            for (int at = 0; at < lost.Length; at++) if (!lost[at]) { safe++; if (first < 0) first = at; }
            return (safe, open, first < 0 ? "" : "for example with the monster at (" + X(floor[first / ns]) + ", " + Z(floor[first / ns]) + ") and the survivor at (" + X(all[first % ns]) + ", " + Z(all[first % ns]) + ")");
        }

        // The monster at one place hits a survivor at the other. A high block hides whoever is behind it, not whoever is on it.
        private bool Strikes(int monster, int survivor)
        {
            float x = X(monster), z = Z(monster), u = X(survivor), v = Z(survivor);
            if (Length(x - u, z - v) > Reach) return false;
            foreach (var b in blocks)
                if (b.Height >= Hides && !(b.Top && b.Off(u, v) < BlockGap - 0.0001f) && b.Between(x, z, u, v)) return false;
            return true;
        }
    }
}

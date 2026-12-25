using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // The things to find on the game's saved floor (Docs/NewFloorFindsBuildPlan.md): a model of each kind and the drawn places.
    // FindView shows and moves them.
    internal static partial class FloorOneDraft
    {
        private static void BuildFinds(FloorOneMap map, Transform finds)
        {
            var set = finds.gameObject.AddComponent<FindSet>();
            Material Look(string name, float r, float g, float b, float glow) => Plain(name, new Color(r, g, b), glow);
            var can = Look("Can", 0.62f, 0.9f, 0.1f, 0.5f); var tin = Look("Can tin", 0.6f, 0.62f, 0.64f, 0.35f); var label = Look("Can label", 0.1f, 0.12f, 0.1f, 0.3f);
            var cloth = Look("Bandage", 0.9f, 0.88f, 0.82f, 0.55f); var cross = Look("Bandage cross", 0.8f, 0.09f, 0.07f, 0.6f);
            var wood = Look("Wedge", 0.75f, 0.47f, 0.2f, 0.5f);
            var yellow = Look("Stun gun", 0.95f, 0.75f, 0.06f, 0.5f); var black = Look("Stun gun grip", 0.07f, 0.07f, 0.09f, 0.2f); var copper = Look("Stun gun prongs", 0.85f, 0.45f, 0.2f, 0.6f);
            GameObject Piece(FindKind kind, Mesh mesh, params Material[] looks) => Hidden(Show(finds, "Find " + kind, mesh, looks));
            set.Pieces = new[]
            {
                Piece(FindKind.Drink, Can(), can, tin, label), Piece(FindKind.Bandage, Roll(), cloth, cross),
                Piece(FindKind.Wedge, WedgeMesh(), wood), Piece(FindKind.StunGun, StunGun(), yellow, black, copper),
            }.Select(p => p.transform).ToArray();

            // The monster's punches in a wedge: one more crack with raw splinters for each.
            var raw = Look("Wedge splinters", 0.95f, 0.78f, 0.5f, 0.6f);
            for (int hit = 1; hit <= GateRules.Punches; hit++) Hidden(Show(set.Piece(FindKind.Wedge), "Hit " + hit, Splinters(hit), raw, black));

            Vector3 At(FloorOneMap.Spot spot) => new Vector3(spot.at[0], 0, spot.at[1]);
            string Room(FloorOneMap.Spot spot) => map.RoomAt(FloorOneMap.CellAt(At(spot))).n;
            // The item places of the stone puzzle first, then the other drawn ones: two in the Supplies, one in each of two locked nooks, and
            // in the third one the place of the stun gun, for the rounds in which the gun lies elsewhere.
            var open = map.OpenItems(); var guns = map.items.Where(i => i.n == "Stun gun spot").ToArray();
            var places = open.Concat(map.items.Where(i => i.n == "Item" && !open.Contains(i))).Concat(guns.Where(g => LockedNook(map, g))).ToArray();
            set.Places = places.Select(At).ToArray(); set.PlaceNames = places.Select(Room).ToArray();
            set.Sure = Enumerable.Range(0, places.Length).Where(i => LockedNook(map, places[i])).ToArray();
            set.GunPlaces = guns.Select(At).ToArray(); set.GunPlaceNames = guns.Select(Room).ToArray();
        }

        // Whether nobody comes to this place while the locked gates are shut. The old card doors are plain doorways in the game.
        internal static bool LockedNook(FloorOneMap map, FloorOneMap.Spot spot) =>
            map.Way(map.Middle("Start"), new Vector3(spot.at[0], 0, spot.at[1]), true, true).Count == 0;

        private static Mesh Can()
        {
            var parts = new MeshParts(3); const float h = FindSet.CanHeight / 2, r = FindSet.CanRadius;
            parts.Round(0, Vector3.down * (h - 0.012f), Vector3.up * (h - 0.02f), r, r, 12);
            parts.Round(1, Vector3.down * h, Vector3.down * (h - 0.012f), r * 0.8f, r, 12, true); parts.Round(1, Vector3.up * (h - 0.02f), Vector3.up * h, r, r * 0.78f, 12, true);
            parts.Round(2, Vector3.down * 0.028f, Vector3.up * 0.03f, r + 0.001f, r + 0.001f, 12);
            parts.Beam(new Vector3(0, h + 0.003f, -0.004f), new Vector3(0, h + 0.003f, 0.022f), 0.007f, 1);      // the tab
            return parts.ToMesh("Can");
        }

        private static Mesh Roll()
        {
            var parts = new MeshParts(2); const float w = FindSet.RollWidth / 2, r = FindSet.RollRadius;
            parts.Round(0, Vector3.left * w, Vector3.right * w, r, r, 14, true);
            // The loose end, and a red cross on it.
            parts.Beam(new Vector3(0, -r + 0.006f, 0), new Vector3(0, -r + 0.006f, 0.1f), FindSet.RollWidth, 0, 0.008f);
            parts.Beam(new Vector3(0, -r + 0.012f, 0.052f), new Vector3(0, -r + 0.012f, 0.094f), 0.014f, 1, 0.005f); parts.Beam(new Vector3(-0.021f, -r + 0.012f, 0.073f), new Vector3(0.021f, -r + 0.012f, 0.073f), 0.014f, 1, 0.005f);
            // And one on each flat side.
            foreach (float s in new[] { -1f, 1f })
                foreach (var way in new[] { Vector3.up, Vector3.forward })
                    parts.Beam(new Vector3(s * (w + 0.001f), 0, 0) - way * 0.028f, new Vector3(s * (w + 0.001f), 0, 0) + way * 0.028f, 0.014f, 1);
            return parts.ToMesh("Bandage roll");
        }

        // A wooden wedge: high at its back end, thin at the front.
        private static Mesh WedgeMesh()
        {
            var parts = new MeshParts(1); const float l = FindSet.WedgeLength / 2, h = FindSet.WedgeHeight / 2, w = FindSet.WedgeWidth / 2, thin = 0.008f;
            Vector3 Corner(float x, bool top, bool front) => new Vector3(x * w, top ? front ? -h + thin : h : -h, front ? l : -l);
            Vector2 Zero(Vector3 v) => Vector2.zero;
            foreach (float s in new[] { -1f, 1f }) parts.Quad(0, Corner(s, false, false), Corner(s, false, true), Corner(s, true, true), Corner(s, true, false), Vector3.right * s, Zero);
            parts.Quad(0, Corner(-1, true, false), Corner(1, true, false), Corner(1, true, true), Corner(-1, true, true), new Vector3(0, 2 * l, 2 * h - thin).normalized, Zero);
            parts.Quad(0, Corner(-1, false, false), Corner(1, false, false), Corner(1, false, true), Corner(-1, false, true), Vector3.down, Zero);
            parts.Quad(0, Corner(-1, false, false), Corner(1, false, false), Corner(1, true, false), Corner(-1, true, false), Vector3.back, Zero);
            parts.Quad(0, Corner(-1, false, true), Corner(1, false, true), Corner(1, true, true), Corner(-1, true, true), Vector3.forward, Zero);
            return parts.ToMesh("Wedge");
        }

        // A crack across the wedge, and splinters that stand out of it on all sides.
        private static Mesh Splinters(int hit)
        {
            var parts = new MeshParts(2); float z = hit == 1 ? -0.085f : hit == 2 ? 0.045f : -0.02f, w = FindSet.WedgeWidth / 2 + 0.001f, h = FindSet.WedgeHeight / 2;
            float top = Mathf.Lerp(h, -h + 0.008f, z / FindSet.WedgeLength + 0.5f);
            foreach (float s in new[] { -1f, 1f }) parts.Beam(new Vector3(s * w, -h, z - 0.012f), new Vector3(s * w, top, z + 0.014f), 0.006f, 1);
            parts.Beam(new Vector3(-w, top, z + 0.014f), new Vector3(w, top + 0.002f, z - 0.006f), 0.006f, 1);
            for (int i = 0; i < 5; i++)
            {
                float a = (i * 73 + hit * 40) * Mathf.Deg2Rad, along = z + (i - 2) * 0.014f; var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), i % 2 == 0 ? 0.9f : -0.9f).normalized;
                var from = new Vector3(Mathf.Clamp(way.x * 0.05f, -w, w), Mathf.Clamp(way.y * 0.05f, -h, top), along);
                parts.Beam(from, from + way * (0.03f + 0.006f * hit), 0.007f);
            }
            return parts.ToMesh("Wedge hit " + hit);
        }

        // The stun gun: its origin is where the hand holds the grip, and it points along z.
        private static Mesh StunGun()
        {
            var parts = new MeshParts(3);
            parts.Beam(new Vector3(0, 0.045f, -0.06f), new Vector3(0, 0.045f, 0.12f), 0.046f, 0, 0.056f);        // the body
            parts.Beam(new Vector3(0, 0.045f, 0.12f), new Vector3(0, 0.045f, 0.15f), 0.05f, 1, 0.06f);          // the black muzzle
            parts.Beam(new Vector3(0, 0.025f, -0.02f), new Vector3(0, -0.085f, -0.055f), 0.05f, 1, 0.036f);     // the grip
            parts.Beam(new Vector3(0, 0.018f, 0.03f), new Vector3(0, -0.02f, 0.032f), 0.01f, 1); parts.Beam(new Vector3(0, -0.02f, 0.034f), new Vector3(0, -0.02f, -0.03f), 0.01f, 1);
            foreach (float s in new[] { -1f, 1f }) parts.Beam(new Vector3(s * 0.015f, 0.045f, 0.15f), new Vector3(s * 0.015f, 0.045f, 0.18f), 0.008f, 2);
            return parts.ToMesh("Stun gun");
        }
    }
}

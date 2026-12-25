using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // Where the four gate keys lie in a round (decision 136): in allowed places that nothing else uses, one in every sector,
    // and elsewhere in another round.
    public static class GateKeyChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Gate Key Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string name) { if (!value) throw new InvalidOperationException("Gate keys: " + name); checks++; }

            // The places of the new floor: 0 = no key may lie here, else the sector.
            var sectors = new byte[] { 0, 0, 1, 3, 2, 1, 2, 1, 3, 3, 2, 1, 2, 1, 3 };
            int places = sectors.Length, deals = 0;
            var seen = new int[places]; var first = new int[GateRules.Keys, places];
            var different = new HashSet<string>();
            for (int a = 0; a < places; a++)
                for (int b = 0; b < places; b++)
                {
                    if (a == b) continue;
                    for (int n = 0; n < 20; n++)
                    {
                        ulong seed = unchecked((ulong)(a * 7919 + b * 104729 + n) * 0x9E3779B97F4A7C15UL);
                        var keys = GateKeyDeal.Create(seed, sectors, a, b);
                        string what = "seed " + seed + " beside " + a + " and " + b + ": " + string.Join(", ", keys);
                        Check(keys.Length == GateRules.Keys && keys.Distinct().Count() == keys.Length, "four different places, " + what);
                        Check(keys.All(k => k >= 0 && k < places && sectors[k] != 0 && k != a && k != b), "only free, allowed places, " + what);
                        Check(new byte[] { 1, 2, 3 }.All(s => keys.Any(k => sectors[k] == s)), "a key in every sector, " + what);
                        Check(keys.SequenceEqual(GateKeyDeal.Create(seed, sectors, a, b)), "the same seed gives the same places, " + what);
                        for (int k = 0; k < keys.Length; k++) { seen[keys[k]]++; first[k, keys[k]]++; }
                        different.Add(string.Join(",", keys.OrderBy(k => k))); deals++;
                    }
                }
            for (int i = 0; i < places; i++) Check(seen[i] == 0 == (sectors[i] == 0), "place " + i + " got " + seen[i] + " keys in " + deals + " deals");
            Check(different.Count > 200, "the keys lie elsewhere in another round: " + different.Count + " different sets");
            // The number of a key does not tell its sector.
            for (int k = 0; k < GateRules.Keys; k++)
                Check(new[] { 1, 2, 3 }.All(s => Enumerable.Range(0, places).Where(i => sectors[i] == s).Sum(i => first[k, i]) > deals / 8), "key " + k + " lies in every sector in some rounds");

            // A floor that cannot take four keys has no deal: the round must not start with fewer.
            void Refused(byte[] list, int a, int b, string name)
            {
                bool refused = false;
                try { GateKeyDeal.Create(1, list, a, b); } catch (ArgumentException) { refused = true; }
                Check(refused, name);
            }
            Refused(null, 0, 1, "no list of places is refused");
            Refused(new byte[] { 1, 2, 3 }, -1, -1, "three places are refused");
            Refused(new byte[] { 1, 1, 2, 3, 3 }, 2, 0, "a sector whose only place is taken is refused");
            Refused(new byte[] { 1, 1, 1, 3, 3 }, -1, -1, "a missing sector between two others is refused");
            Check(GateKeyDeal.Create(1, new byte[] { 1, 2, 3, 3 }, -1, -1).OrderBy(k => k).SequenceEqual(new[] { 0, 1, 2, 3 }), "four places take four keys");

            // Fits says beforehand whether every pair of the two other things leaves room for the keys.
            foreach (var list in new[] { sectors, new byte[] { 1, 1, 1, 2, 2, 2 }, new byte[] { 1, 1, 1, 2, 2 }, new byte[] { 1, 1, 1, 1, 1, 1 }, new byte[] { 1, 1, 1, 1, 1 },
                new byte[] { 1, 1, 2, 2, 2, 2, 2 }, new byte[] { 0, 0, 0, 0 }, new byte[0], new byte[] { 1, 1, 1, 3, 3, 3 }, new byte[] { 1, 1, 1, 2, 2, 2, 3, 3, 3, 0, 0 } })
            {
                bool always = list.Length > 0;
                for (int a = 0; a < list.Length; a++)
                    for (int b = 0; b < list.Length; b++)
                        if (a != b) try { GateKeyDeal.Create(5, list, a, b); } catch (ArgumentException) { always = false; }
                Check(GateKeyDeal.Fits(list) == always, "places " + string.Join(", ", list) + (always ? " always take the keys" : " do not always take the keys"));
            }
            Check(!GateKeyDeal.Fits(null), "no list of places takes no keys");

            Debug.Log("[BPVP-GATE-KEYS] PASS checks=" + checks);
        }
    }
}

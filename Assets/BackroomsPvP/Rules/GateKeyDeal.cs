using System;
using System.Collections.Generic;

namespace BackroomsPvP
{
    // Where a round's gate keys lie (decision 136): in item places that nothing else uses, at least one in every sector.
    public static class GateKeyDeal
    {
        // Whether every round finds its keys' places, wherever the round's other two things lie: both can take a place from
        // the same sector.
        public static bool Fits(byte[] sectors)
        {
            if (sectors == null) return false;
            int last = 0, open = 0;
            foreach (byte sector in sectors) { last = Math.Max(last, sector); if (sector != 0) open++; }
            if (last == 0 || last > GateRules.Keys || open < GateRules.Keys + 2) return false;
            for (int sector = 1; sector <= last; sector++)
            {
                int here = 0;
                foreach (byte s in sectors) if (s == sector) here++;
                if (here < 3) return false;
            }
            return true;
        }

        // sectors: for each item place its sector from 1 up, or 0 where no key may lie. notHere, norHere: the places of the
        // round's other two things, or -1. The answer: one place for each key, all different.
        public static int[] Create(ulong seed, byte[] sectors, int notHere, int norHere)
        {
            if (sectors == null) throw new ArgumentNullException(nameof(sectors));
            var dice = new SeedDice(seed);
            var left = new List<int>(); int last = 0;
            for (int i = 0; i < sectors.Length; i++)
            {
                last = Math.Max(last, sectors[i]);
                if (sectors[i] != 0 && i != notHere && i != norHere) left.Add(i);
            }
            var keys = new List<int>(GateRules.Keys);
            for (int sector = 1; sector <= last; sector++)
            {
                var here = left.FindAll(i => sectors[i] == sector);
                if (here.Count == 0) throw new ArgumentException("No place for a gate key in sector " + sector + ".", nameof(sectors));
                Take(here[dice.Below(here.Count)]);
            }
            while (keys.Count < GateRules.Keys && left.Count > 0) Take(left[dice.Below(left.Count)]);
            if (keys.Count != GateRules.Keys) throw new ArgumentException("No places for " + GateRules.Keys + " gate keys.", nameof(sectors));
            // In any order, so that a key's number does not tell its sector.
            var order = dice.Shuffled(keys.Count); var places = new int[keys.Count];
            for (int i = 0; i < places.Length; i++) places[i] = keys[order[i]];
            return places;
            void Take(int place) { keys.Add(place); left.Remove(place); }
        }
    }
}

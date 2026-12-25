using System;
using System.Collections.Generic;

namespace BackroomsPvP
{
    // Where a round's finds lie: in item places that nothing else uses this round. The places behind locked gates always hold
    // something better than an energy drink, so that a gate key spent there is not spent for nothing. The stun gun has places of its
    // own; one of them is a place of the other finds too.
    public static class FindDeal
    {
        // Whether every round finds its places: in each one `taken` of the first `spots` places hold something else, and the gun may lie in
        // one more. sure: the places that always hold a find; they lie behind those first ones.
        public static bool Fits(int finds, int weak, int places, int[] sure, int spots, int taken, int[] guns)
        {
            if (sure == null || guns == null || finds < 1 || weak < 0 || weak > finds || finds < sure.Length || spots < taken || places < spots) return false;
            foreach (int place in sure) if (place < spots || place >= places) return false;
            for (int i = 0; i < sure.Length; i++) if (Array.IndexOf(sure, sure[i]) != i) return false;
            int shared = 0;
            foreach (int place in guns) if (place >= 0) { if (place < spots || place >= places) return false; shared = 1; }
            return finds <= places - taken - shared;
        }

        // The answer: one place for each find, all different. weak: the first ones, which lie in no sure place as long as there are others.
        // taken: the places that hold something else. guns: for each place of the gun the find place that it is too, or -1.
        // gun: which of its places the gun has; -1 without any.
        public static int[] Create(ulong seed, int finds, int weak, int places, int[] sure, int[] taken, int[] guns, out int gun)
        {
            if (sure == null) throw new ArgumentNullException(nameof(sure));
            if (taken == null) throw new ArgumentNullException(nameof(taken));
            if (guns == null) throw new ArgumentNullException(nameof(guns));
            var dice = new SeedDice(seed);
            gun = guns.Length > 0 ? dice.Below(guns.Length) : -1;
            int gunPlace = gun >= 0 ? guns[gun] : -1;
            var left = new List<int>(places);
            for (int i = 0; i < places; i++) if (i != gunPlace && Array.IndexOf(taken, i) < 0) left.Add(i);
            var first = new List<int>(sure.Length);
            foreach (int place in sure)
            {
                if (place == gunPlace) continue;
                if (!left.Remove(place)) throw new ArgumentException("Place " + place + " cannot hold a find in every round.", nameof(sure));
                first.Add(place);
            }
            if (finds < sure.Length || finds > first.Count + left.Count) throw new ArgumentException("No places for " + finds + " finds.", nameof(finds));
            // The others first, then the weak ones, each kind in any order: the sure places go to the first of them.
            var order = new List<int>(finds);
            foreach (int find in dice.Shuffled(finds - weak)) order.Add(weak + find);
            foreach (int find in dice.Shuffled(weak)) order.Add(find);
            var at = new int[finds];
            for (int i = 0; i < finds; i++)
            {
                var from = i < sure.Length && first.Count > 0 ? first : left;
                int chosen = dice.Below(from.Count);
                at[order[i]] = from[chosen]; from.RemoveAt(chosen);
            }
            return at;
        }
    }
}

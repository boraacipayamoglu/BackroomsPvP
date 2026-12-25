using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // The things to find on the new Floor 1 (decision 137): how many of each lie on the floor, and where in a round.
    public static class FindChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Find Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string name) { if (!value) throw new InvalidOperationException("Finds: " + name); checks++; }

            // The kinds follow each other, and there is a number for each find. Later builds deal more kinds.
            int total = 0;
            foreach (FindKind kind in Enum.GetValues(typeof(FindKind)))
            {
                int dealt = FindRules.Dealt(kind);
                Check(dealt >= 0 && (kind != FindKind.None || dealt == 0), kind + " lies " + dealt + " times on the floor");
                for (int i = 0; i < dealt; i++) Check(FindRules.KindOf(total + i) == kind, "find " + (total + i) + " is " + FindRules.KindOf(total + i) + ", not " + kind);
                total += dealt;
            }
            Check(FindRules.Total == total && total <= FindRules.MaxFinds && total > 0, "there are " + FindRules.Total + " finds, counted " + total);
            Check(FindRules.KindOf(-1) == FindKind.None && FindRules.KindOf(total) == FindKind.None && FindRules.KindOf(FindRules.MaxFinds) == FindKind.None, "a number without a find has a kind");
            Check(FindRules.Dealt(FindKind.Drink) == 4 && FindRules.Dealt(FindKind.Bandage) == 4 && FindRules.Dealt(FindKind.Wedge) == 3 && FindRules.Dealt(FindKind.StunGun) == 1 && total == 12,
                "four energy drinks, four bandages, three wedges and one stun gun lie on the floor");
            Check(FindRules.DrinkSeconds == 1.5f && FindRules.QuietMetres == BodyRules.CrouchStepsHeard, "a drink takes 1.5 s and is heard like a crouched step");

            // The new floor: 15 places of the puzzle's things, of which six are taken, and five of the finds alone. The last three lie
            // behind locked gates; the last one is also one of the stun gun's four places.
            const int spots = 15, places = 20, taken = 6;
            var sure = new[] { 17, 18, 19 }; var guns = new[] { -1, -1, -1, 19 };
            var dice = new System.Random(20261225);
            foreach (var (finds, weak, gunPlaces) in new[] { (4, 4, new int[0]), (8, 4, new int[0]), (11, 4, new int[0]), (11, 4, guns), (13, 4, guns) })
            {
                string round = finds + " finds" + (gunPlaces.Length > 0 ? " and a gun" : "");
                Check(FindDeal.Fits(finds, weak, places, sure, spots, taken, gunPlaces), round + " fit in 20 places");
                var seen = new int[finds, places]; var gunSeen = new int[guns.Length]; var different = new HashSet<string>();
                const int deals = 4000;
                for (int n = 0; n < deals; n++)
                {
                    ulong seed = unchecked((ulong)(n + 1) * 0x9E3779B97F4A7C15UL);
                    var others = Enumerable.Range(0, spots).OrderBy(_ => dice.Next()).Take(taken).ToArray();
                    var at = FindDeal.Create(seed, finds, weak, places, sure, others, gunPlaces, out int gun);
                    string what = round + ", seed " + seed + " beside " + string.Join(",", others) + ": " + string.Join(", ", at) + ", gun " + gun;
                    Check(at.Length == finds && at.Distinct().Count() == finds, "every find has a place of its own, " + what);
                    Check(at.All(p => p >= 0 && p < places && !others.Contains(p)), "only free places, " + what);
                    Check(gunPlaces.Length == 0 ? gun == -1 : gun >= 0 && gun < gunPlaces.Length, "the gun has a place, " + what);
                    bool gunSure = gun >= 0 && gunPlaces[gun] >= 0;
                    Check(sure.All(p => at.Contains(p) != (gunSure && p == gunPlaces[gun])), "a place behind a locked gate holds one thing, a find or the gun, " + what);
                    Check(finds - weak < sure.Length || Enumerable.Range(0, weak).All(i => !sure.Contains(at[i])), "no energy drink lies behind a locked gate, " + what);
                    Check(at.SequenceEqual(FindDeal.Create(seed, finds, weak, places, sure, others, gunPlaces, out int again)) && again == gun, "the same seed gives the same places, " + what);
                    for (int i = 0; i < finds; i++) seen[i, at[i]]++;
                    if (gun >= 0) gunSeen[gun]++;
                    different.Add(string.Join(",", at));
                }
                for (int i = 0; i < finds; i++)
                    for (int p = 0; p < places; p++)
                        Check(i < weak && weak < finds && sure.Contains(p) ? seen[i, p] == 0 : seen[i, p] > deals / 200, round + ": find " + i + " lies " + seen[i, p] + " times in place " + p);
                Check(gunPlaces.Length == 0 || gunSeen.All(g => g > deals / 5), "the gun lies in its places " + string.Join(", ", gunSeen) + " times");
                // Four finds, of which three lie behind locked gates, have only 17 free places for the fourth one.
                Check(different.Count > (finds > 4 ? deals / 3 : 300), "only " + different.Count + " different rounds");
            }

            // A floor that cannot take its finds is refused before a round.
            void Refused(string name, int finds, int all, int[] always, int[] others, int[] gunPlaces = null)
            {
                bool refused = false;
                try { FindDeal.Create(1, finds, 0, all, always, others, gunPlaces ?? guns, out _); } catch (ArgumentException) { refused = true; }
                Check(refused, name + " is refused");
            }
            Refused("no list of sure places", 4, places, null, new int[0]);
            Refused("no list of taken places", 4, places, sure, null);
            Refused("more finds than free places", 15, places, sure, new[] { 0, 1, 2, 3, 4, 5 });
            Refused("fewer finds than sure places", 1, places, sure, new int[0]);
            Refused("a sure place that is taken", 4, places, sure, new[] { 17 });
            Refused("a sure place that does not exist", 4, places, new[] { 20 }, new int[0]);
            Refused("the same sure place twice", 4, places, new[] { 17, 17 }, new int[0]);
            bool Fits(int finds, int all, int[] always, int[] gunPlaces) => FindDeal.Fits(finds, 4, all, always, spots, taken, gunPlaces);
            Check(!Fits(14, places, sure, guns) && !Fits(2, places, sure, guns) && !Fits(4, places, null, guns) && !Fits(4, places, sure, null) && !Fits(4, places, new[] { 14 }, guns) &&
                !Fits(4, places, new[] { 20 }, guns) && !Fits(4, places, new[] { 17, 17 }, guns) && !Fits(4, 10, new int[0], guns) && !Fits(0, places, new int[0], guns) && !Fits(4, places, sure, new[] { 3 }) &&
                !Fits(4, places, sure, new[] { 20 }), "a floor that does not take the finds does not fit");

            // One press of the button is one use (UsePress). The click that captures the mouse is none, however long it is held.
            var press = default(UsePress);
            Check(!press.Step(false, true, true) && !press.Step(true, false, true) && !press.Step(true, false, true), "the click that captures the mouse uses something");
            Check(!press.Step(true, false, false) && press.Step(true, true, true) && press.Step(true, false, true), "a press with the captured mouse is held");
            Check(!press.Step(false, false, true) && !press.Step(true, false, true), "a press goes on after the mouse was let go in between");
            press = default;
            Check(press.Step(true, true, false) && !press.Step(true, false, false), "a click that goes down and up within one frame counts for that frame");
            Check(press.Step(true, true, true) && !press.Step(true, false, false) && !press.Step(true, false, true), "a press goes on after the button was up");
            press.Step(true, false, false); press.Step(true, true, true); press.Clear();
            Check(!press.Step(true, false, true), "a press goes on after it was cleared");

            // The belt's line fits one row of the round's panel, which is 340 wide.
            foreach (FindKind kind in Enum.GetValues(typeof(FindKind)))
                for (int i = 0; i < 4 && kind != FindKind.None; i++)
                { string line = LanPlayer.BeltLine(kind, i % 2 == 1, i > 1); Check(line.Length <= 48 && !line.Contains("the "), "the line of the belt is too long: " + line); }
            // The stun gun's hand (GunPress): up with the button, and it fires when the button is let go, but not before it is up.
            const double frame = 1 / 60.0;
            double Fires(GunPress gun, double held, Func<double, bool> may, Func<double, bool> lower, out double shown)
            {
                shown = 0;
                for (int i = 0; i < 120; i++)
                {
                    double at = i * frame;
                    if (gun.Step(100 + at, i == 0, at < held, may(at), lower(at))) return at;
                    if (gun.Up) { shown = at; Check(Math.Abs(gun.Seconds(100 + at) - at) < 0.001, "the gun is up for " + gun.Seconds(100 + at) + " s, not " + at); }
                }
                return -1;
            }
            bool Always(double at) => true; bool Never(double at) => false;
            Check(FindRules.RaiseSeconds == 0.25f && FindRules.StunSeconds == 3 && FindRules.ShotMetres == 4, "the gun is up after 0.25 s, reaches 4 m and stops the monster for 3 s");
            Check(FindRules.PastSeconds == 0.6 && FindRules.ShotSlack == 0.35f, "the host looks back 0.6 s, and an aim 0.35 m beside the monster still counts");
            foreach (double held in new[] { 0, 0.05, 0.2, 0.26, 0.5, 1.3 })
            {
                double at = Fires(default, held, Always, Never, out _), wanted = Math.Max(held, FindRules.RaiseSeconds);
                Check(at >= wanted - 0.001 && at < wanted + 2 * frame, "a button held for " + held + " s fires at " + at);
            }
            Check(Fires(default, 5, Always, Never, out double up) < 0 && up > 1.9, "a gun that is held up does not fire");
            Check(Fires(default, 0.5, Always, at => at > 0.3 && at < 0.32, out up) < 0 && up < 0.31, "E lowers it without a shot");
            Check(Fires(default, 0.1, Always, at => at > 0.15, out _) < 0, "E lowers it after a short click too");
            Check(Fires(default, 0.5, at => at < 0.3, Never, out up) < 0 && up < 0.31, "busy hands lower it");
            Check(Fires(default, 0.5, at => at > 0.1, Never, out up) < 0 && up == 0, "hands that become free later do not raise it");
            var hand = default(GunPress);
            Check(!hand.Step(1, true, true, true, false) && hand.Up && !hand.Step(1.1, false, true, true, true) && !hand.Up && !hand.Step(1.2, false, true, true, false) && !hand.Up, "the same press raises it hand");
            Check(!hand.Step(1.4, true, false, true, false) && hand.Up && !hand.Step(1.5, false, false, true, false) && hand.Step(1.7, false, false, true, false), "a click within one frame fires when the gun is up");
            hand.Step(2, true, true, true, false); hand.Clear();
            Check(!hand.Up && !hand.Step(3, false, false, true, false), "a gun that was put away fires");
            // Every sound of the finds and the gates is there, and can be heard. The four-player test windows are silent and never ask for one.
            void Sounds(string name, AudioClip clip)
            {
                var samples = new float[clip == null ? 1 : clip.samples];
                if (clip != null) clip.GetData(samples, 0);
                float peak = samples.Max(s => Mathf.Abs(s));
                Check(clip != null && clip.length > 0.05f && peak > 0.05f && peak <= 1 && !samples.Any(float.IsNaN), "the sound " + name + " has a peak of " + peak);
            }
            foreach (FindSound sound in Enum.GetValues(typeof(FindSound))) if (sound != FindSound.None) Sounds(sound.ToString(), ChaseSounds.OfFind(sound));
            foreach (GateSound sound in Enum.GetValues(typeof(GateSound))) if (sound != GateSound.None) Sounds(sound.ToString(), ChaseSounds.OfGate(sound));
            Sounds("growl", ChaseSounds.Growl); Sounds("footstep", ChaseSounds.Footstep); Sounds("alarm", ChaseSounds.Alarm); Sounds("knock", ChaseSounds.Knock);

            Debug.Log("[BPVP-FINDS] PASS checks=" + checks);
        }
    }
}

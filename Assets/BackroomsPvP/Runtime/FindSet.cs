using System;
using UnityEngine;

namespace BackroomsPvP
{
    // The things to find on a saved floor (decision 137), as FloorOneDraft built them: a model of each kind and the places where
    // a round may lay them. Nothing here has a collider and nothing here knows the deal: the host does (RoomFinds.cs).
    public sealed class FindSet : MonoBehaviour
    {
        public const int Kinds = (int)FindKind.StunGun;

        // One model for each kind, hidden: the can, the bandage, the wedge and the stun gun. The origin is the middle of the can, of
        // the roll and of the wedge, and the grip of the gun. The can and the roll stand along their y and x; the wedge's thin end and
        // the gun point along z.
        public Transform[] Pieces = new Transform[0];
        // Where a find can lie, in this object's coordinates, with the rooms: first the item places of the stone puzzle
        // (StoneSet.Spots) in their order, then those of the finds alone.
        public Vector3[] Places = new Vector3[0];
        public string[] PlaceNames = new string[0];
        public int[] Sure = new int[0];                  // the places behind locked gates: they always hold something
        public Vector3[] GunPlaces = new Vector3[0];     // the stun gun lies in one of these; one behind a locked gate is in Places too
        public string[] GunPlaceNames = new string[0];

        public bool IsValid
        {
            get
            {
                if (Pieces == null || Pieces.Length != Kinds || Places == null || PlaceNames == null || PlaceNames.Length != Places.Length ||
                    GunPlaces == null || GunPlaces.Length == 0 || GunPlaceNames == null || GunPlaceNames.Length != GunPlaces.Length) return false;
                foreach (var piece in Pieces) if (piece == null || piece == transform || !piece.IsChildOf(transform) || piece.GetComponent<Renderer>() == null) return false;
                foreach (var list in new[] { Places, GunPlaces }) foreach (var at in list) if (!float.IsFinite(at.x) || !float.IsFinite(at.y) || !float.IsFinite(at.z)) return false;
                // In each round the glasses, the rolled sheet and the gate keys take their places first.
                return FindDeal.Fits(InPlaces, FindRules.Dealt(FindKind.Drink), Places.Length, Sure, StoneRules.Spots, 2 + GateRules.Keys, GunsShare);
            }
        }

        // The finds that lie in the item places: all but the gun.
        public static int InPlaces => FindRules.Total - FindRules.Dealt(FindKind.StunGun);

        // For each place of the gun the find place that it is too, or -1. Without a gun in the round: none.
        public int[] GunsShare
        {
            get
            {
                if (FindRules.Dealt(FindKind.StunGun) == 0) return new int[0];
                return Array.ConvertAll(GunPlaces, at => Array.FindIndex(Places, place => (place - at).sqrMagnitude < 0.0001f));
            }
        }

        // The first places are the stone puzzle's, so that a taken one has the same number here.
        public bool Continues(StoneSet stones)
        {
            if (stones == null || stones.Spots.Length > Places.Length) return false;
            for (int i = 0; i < stones.Spots.Length; i++) if ((stones.Spot(i) - Place(i)).sqrMagnitude > 0.0001f) return false;
            return true;
        }

        public Transform Piece(FindKind kind) => Pieces[(int)kind - 1];
        public Vector3 Place(int place) => transform.TransformPoint(Places[place]);
        public Vector3 GunPlace(int place) => transform.TransformPoint(GunPlaces[place]);

        // A find that lies at this place, under the view line and within reach; the distance along the line, or -1.
        public const float Lift = 0.05f;
        public static float Sees(Vector3 at, Ray view, Vector3 feet, float slack) =>
            StoneSet.Under(new Bounds(at + Vector3.up * Lift, Vector3.one * 0.32f), view, feet, slack);

        // What a find is called: with "the", for the lines on the screen.
        public static string NameOf(FindKind kind) => kind switch
        {
            FindKind.Drink => "the energy drink", FindKind.Bandage => "the bandage", FindKind.Wedge => "the wedge", FindKind.StunGun => "the stun gun",
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        // How a find lies on the floor: the can stands, the gun lies on its side.
        public static Pose OnFloor(FindKind kind, Vector3 at, float turn)
        {
            float high = kind switch { FindKind.Drink => CanHeight / 2, FindKind.Bandage => RollRadius, FindKind.Wedge => WedgeHeight / 2, _ => 0.03f };
            return new Pose(at + Vector3.up * high, Quaternion.Euler(0, turn, 0) * (kind == FindKind.StunGun ? Quaternion.Euler(0, 0, 90) : Quaternion.identity));
        }
        public const float CanHeight = 0.17f, CanRadius = 0.04f, RollRadius = 0.05f, RollWidth = 0.1f, WedgeHeight = 0.07f, WedgeLength = 0.26f, WedgeWidth = 0.05f;
    }
}

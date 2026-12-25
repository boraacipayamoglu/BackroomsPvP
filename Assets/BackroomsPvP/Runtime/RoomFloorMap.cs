using System;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    internal struct MapLocation : INetworkSerializable, IEquatable<MapLocation>
    {
        public ulong Carrier;
        public Vector3 Position;
        public MapLocation(ulong carrier, Vector3 position) { Carrier = carrier; Position = position; }
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Carrier);
            serializer.SerializeValue(ref Position);
        }
        public bool Equals(MapLocation other) => Carrier == other.Carrier && Position.Equals(other.Position);
    }

    public sealed partial class RoomTestRun
    {
        private readonly NetworkVariable<MapLocation> floorMap = new(new MapLocation(ulong.MaxValue, default));
        internal BoxCollider MapPickup { get; private set; }
        // The printed sheet for each floor, drawn from its walls by HandheldMapAssets.
        public FloorMapSheet FloorOneMap, FloorTwoMap, NewFloorMap;
        // The number a layout's sheet carries: 1 for today's Floor 1, 2 for Floor 2, 3 for the new Floor 1.
        internal static int SheetOf(int layout) => layout == FloorLayouts.Ventilation ? 2 : layout == FloorLayouts.NewFloorOne ? 3 : 1;
        internal FloorMapSheet MapSheet => Lobby.Layout == FloorLayouts.Ventilation ? FloorTwoMap :
            Lobby.Layout == FloorLayouts.NewFloorOne ? NewFloorMap : FloorOneMap;
        public bool HasMapSheets => FloorOneMap != null && FloorOneMap.IsFor(1) &&
            (Session == null || Session.Rooms == null || Session.Rooms.FloorTwoLayout == null ||
                FloorTwoMap != null && FloorTwoMap.IsFor(2)) &&
            (Session == null || Session.Rooms == null || Session.Rooms.NewFloorLayout == null ||
                NewFloorMap != null && NewFloorMap.IsFor(3));
        public bool HasFloorMap(ulong id) => PvpRunning && id != ulong.MaxValue && floorMap.Value.Carrier == id;
        private SecurityFloorMap MapAnchor => Session?.Rooms?.Level?.Facility?.SecurityMap;

        private GameObject mapRack;
        // Where the map lies at the start of a round, and how its shelf is turned.
        private Pose MapHome(int layout)
        {
            // A layout with its own place for the map (the new Floor 1: the drawn spot in Security).
            var own = Session.Rooms.LayoutFor(layout);
            if (own != null && own.MapHome != null) return new Pose(own.MapHome.position, own.MapHome.rotation);
            // Floor 2 keeps the map beside its CCTV station.
            if (layout != FloorLayouts.Base)
                return new Pose(CctvStationPosition + Devices.CctvPose.right * 1.05f + CctvStationFront * 0.18f, Devices.CctvPose.rotation);
            return new Pose(MapAnchor.transform.position - MapAnchor.transform.forward * 0.20f - Vector3.up * 0.35f, MapAnchor.transform.rotation);
        }

        private void SpawnFloorMap()
        {
            if (MapAnchor == null) return;
            if (!HasMapSheets) Debug.LogError("[BPVP-FIELD-MAP] Missing or invalid floor map sheet; round start is blocked.");
            var paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paper.name = "Folded sector map";
            paper.transform.SetParent(transform, true);
            paper.transform.localScale = new Vector3(0.48f, 0.035f, 0.29f);
            MapPickup = paper.GetComponent<BoxCollider>();
            var renderer = paper.GetComponent<Renderer>();
            renderer.sharedMaterial = Panel.Indicator.sharedMaterial;
            var ink = new MaterialPropertyBlock();
            ink.SetColor("_BaseColor", new Color(0.96f,0.84f,0.53f));
            renderer.SetPropertyBlock(ink);
            var label = Instantiate(Panel.Label, paper.transform);
            label.name = "Map cover"; label.text = "SECTOR MAP"; label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center; label.color = Color.black;
            label.transform.localPosition = new Vector3(0,0.58f,0);
            label.transform.rotation = Quaternion.Euler(90,180,0);
            label.transform.localScale = new Vector3(0.5f,0.6f,1);
            label.fontSize = 48; label.characterSize = 0.04f;
            mapRack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mapRack.name = "Security map shelf";
            mapRack.transform.SetParent(transform, true);
            mapRack.transform.localScale = new Vector3(0.56f,0.055f,0.36f);
            var shelfCollider = mapRack.GetComponent<Collider>();
            shelfCollider.enabled = false;
            Destroy(shelfCollider);
            mapRack.GetComponent<Renderer>().sharedMaterial = Security.Doors[0].GetComponent<Renderer>().sharedMaterial;
            floorMap.OnValueChanged += FloorMapChanged;
            ResetFloorMap(FloorLayouts.Base);
            DrawFloorMap();
        }

        private void ResetFloorMap(int layout)
        {
            if (!IsServer || MapPickup == null) return;
            floorMap.Value = new MapLocation(ulong.MaxValue, MapHome(layout).position);
        }

        private void FloorMapChanged(MapLocation before, MapLocation after) => DrawFloorMap();
        private void DrawFloorMap()
        {
            if (MapPickup == null) return;
            var home = MapHome(Lobby.Layout);
            mapRack.transform.SetPositionAndRotation(home.position - Vector3.up * 0.045f, home.rotation);
            mapRack.SetActive(PvpRunning);
            MapPickup.transform.position = floorMap.Value.Position;
            MapPickup.gameObject.SetActive(PvpRunning && floorMap.Value.Carrier == ulong.MaxValue);
        }

        internal void DropCarriedItemsOnServer(ulong owner, Vector3 feet)
        {
            if (!IsServer || NetworkManager.ShutdownInProgress) return;
            DropSecurityCardOnServer(owner, feet);
            int side = 0;
            bool fell = DropStoneThingOnServer(owner, feet) | DropGateKeysOnServer(owner, feet, ref side) | DropFindsOnServer(owner, feet, ref side);
            if (floorMap.Value.Carrier == owner && owner != ulong.MaxValue)
                floorMap.Value = new MapLocation(ulong.MaxValue, (fell ? MapBeside(feet) : feet) + Vector3.up * 0.04f);
        }

        // Half a metre from there or a little farther, on the first of eight sides with free floor: the map must not cover a paper, a key or a
        // find that fell with it.
        private Vector3 MapBeside(Vector3 feet)
        {
            var keys = gateKeys.Value; var things = finds.Value;
            for (int turn = 0; turn < 8 * 3; turn++)
            {
                var at = feet + Quaternion.Euler(0, turn * 45, 0) * Vector3.forward * (0.5f + 0.2f * (turn / 8)); var over = at + Vector3.up * 0.3f;
                bool covers = false;
                bool Under(Vector3 thing) => Mathf.Abs(thing.x - at.x) < 0.44f && Mathf.Abs(thing.z - at.z) < 0.345f;
                for (int key = 0; key < GateRules.Keys; key++) covers |= keys.Lies(key) && Under(keys[key].At);
                for (int find = 0; find < FindRules.Total; find++) covers |= things.Lies(find) && Under(things[find].At);
                if (covers || Physics.Linecast(feet + Vector3.up * 0.3f, over, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    !Physics.Raycast(over, Vector3.down, 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                bool free = true;
                foreach (var hit in Physics.OverlapBox(over, new Vector3(0.24f, 0.2f, 0.15f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    free &= hit.GetComponentInParent<LanPlayer>() != null;
                if (free) return at;
            }
            return feet;
        }

        private void DespawnFloorMap()
        {
            floorMap.OnValueChanged -= FloorMapChanged;
            if (MapPickup != null) { MapPickup.gameObject.SetActive(false); Destroy(MapPickup.gameObject); }
            if (mapRack != null) { mapRack.SetActive(false); Destroy(mapRack); }
            MapPickup = null;
        }
    }
}

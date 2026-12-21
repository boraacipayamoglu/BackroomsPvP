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
        public FloorMapSheet FloorOneMap, FloorTwoMap;
        internal FloorMapSheet MapSheet => Lobby.Layout == FloorLayouts.Ventilation ? FloorTwoMap : FloorOneMap;
        public bool HasMapSheets => FloorOneMap != null && FloorOneMap.IsFor(1) &&
            (Session == null || Session.Rooms == null || Session.Rooms.FloorTwoLayout == null ||
                FloorTwoMap != null && FloorTwoMap.IsFor(2));
        public bool HasFloorMap(ulong id) => PvpRunning && id != ulong.MaxValue && floorMap.Value.Carrier == id;
        private SecurityFloorMap MapAnchor => Session?.Rooms?.Level?.Facility?.SecurityMap;

        private GameObject mapRack;
        private Vector3 MapHome(int layout)
        {
            // Floor 2 and the new Floor 1 keep the map beside their CCTV station.
            if (layout != FloorLayouts.Base)
                return CctvStationPosition + Devices.CctvPose.right * 1.05f + CctvStationFront * 0.18f;
            return MapAnchor.transform.position - MapAnchor.transform.forward * 0.20f - Vector3.up * 0.35f;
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
            Vector3 home = MapHome(layout);
            floorMap.Value = new MapLocation(ulong.MaxValue, home);
        }

        private void FloorMapChanged(MapLocation before, MapLocation after) => DrawFloorMap();
        private void DrawFloorMap()
        {
            if (MapPickup == null) return;
            bool second = Lobby.Layout == FloorLayouts.Ventilation;
            mapRack.transform.SetPositionAndRotation(MapHome(Lobby.Layout) - Vector3.up * 0.045f,
                second ? Devices.CctvPose.rotation : MapAnchor.transform.rotation);
            mapRack.SetActive(PvpRunning);
            MapPickup.transform.position = floorMap.Value.Position;
            MapPickup.gameObject.SetActive(PvpRunning && floorMap.Value.Carrier == ulong.MaxValue);
        }

        internal void DropCarriedItemsOnServer(ulong owner, Vector3 feet)
        {
            if (!IsServer || NetworkManager.ShutdownInProgress) return;
            DropSecurityCardOnServer(owner, feet);
            if (floorMap.Value.Carrier == owner && owner != ulong.MaxValue)
                floorMap.Value = new MapLocation(ulong.MaxValue, feet + Vector3.up * 0.04f);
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

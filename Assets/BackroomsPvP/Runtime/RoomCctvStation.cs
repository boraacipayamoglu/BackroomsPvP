using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        public static readonly Vector3 CctvStationPosition = new Vector3(-14.7f, 1.45f, -1.5f);
        public static readonly Vector3 CctvStationUsePosition = new Vector3(-12.5f, 0.1f, -1.5f);
        public static readonly Vector3 CctvStationFront = Vector3.right;
        public const float CctvStationFacingYaw = 270;
        private readonly NetworkVariable<CctvStationState> station = new NetworkVariable<CctvStationState>(CctvStationState.Empty,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public CctvStationState Station => station.Value;
        private GameObject stationRoot;
        private TextMesh stationText;
        private Renderer stationScreen;
        private MaterialPropertyBlock stationColors;
        internal bool TakeCctvStationOnServer(LanPlayer player)
        {
            if (!IsServer || !CctvReady || Station.Occupied || player == null || !player.IsSpawned ||
                !CctvRules.Allowed(true, true, PvpRunning, AssignedRole(player.OwnerClientId), player.Life.Condition, true)) return false;
            station.Value = Station.Change(player.OwnerClientId); return true;
        }
        internal void ReleaseCctvStationOnServer(ulong owner)
        {
            if (IsServer && Station.Occupied && Station.Operator == owner) station.Value = Station.Change(ulong.MaxValue);
        }
        private void CreateCctvStation()
        {
            if (IsServer) station.Value = Station.Change(ulong.MaxValue);
            if (stationRoot != null || Panel == null || Panel.Label == null || Panel.Indicator == null) return;
            stationRoot = new GameObject("Survivor CCTV station"); stationRoot.transform.SetParent(transform, false);
            var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            screen.name = "CCTV station monitor"; screen.transform.SetParent(stationRoot.transform, false);
            screen.transform.position = CctvStationPosition; screen.transform.localScale = new Vector3(1.5f, 1.25f, 0.3f);
            screen.transform.rotation = Quaternion.Euler(0, 90, 0);
            screen.AddComponent<CctvStationTarget>().Run = this;
            stationScreen = screen.GetComponent<Renderer>(); stationScreen.sharedMaterial = Panel.Indicator.sharedMaterial;
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pedestal.name = "CCTV station pedestal"; pedestal.transform.SetParent(stationRoot.transform, false);
            pedestal.transform.position = new Vector3(CctvStationPosition.x, 0.4f, CctvStationPosition.z);
            pedestal.transform.localScale = new Vector3(0.8f, 0.8f, 0.4f); pedestal.transform.rotation = Quaternion.Euler(0, 90, 0);
            pedestal.GetComponent<Renderer>().sharedMaterial = Panel.Indicator.sharedMaterial;
            stationText = Instantiate(Panel.Label, stationRoot.transform);
            stationText.name = "CCTV station label"; stationText.characterSize = 0.025f;
            stationText.transform.SetPositionAndRotation(CctvStationPosition + CctvStationFront * 0.17f, Quaternion.Euler(0, CctvStationFacingYaw, 0));
            stationColors = new MaterialPropertyBlock(); UpdateCctvStation(); Physics.SyncTransforms();
        }
        private void UpdateCctvStation()
        {
            if (IsServer && Station.Occupied)
            {
                LanPlayer player = null;
                if (NetworkManager.ConnectedClients.TryGetValue(Station.Operator, out var client) && client.PlayerObject != null)
                    player = client.PlayerObject.GetComponent<LanPlayer>();
                if (!PvpRunning || !CctvReady || player == null || !player.IsSpawned || !player.Life.IsFree ||
                    AssignedRole(Station.Operator) != VoiceRole.Survivor ||
                    stationScreen == null || Vector3.Distance(player.PhysicalEye, stationScreen.bounds.ClosestPoint(player.PhysicalEye)) > LanPlayer.InteractionReach + 0.01f)
                    station.Value = Station.Change(ulong.MaxValue);
            }
            if (stationRoot == null) return;
            stationRoot.SetActive(PvpEnabled);
            stationText.text = "CCTV STATION\n" + (!PvpRunning ? "WAITING" : Station.Occupied ? "IN USE" : "E: USE");
            stationColors.SetColor("_BaseColor", Station.Occupied ? new Color(0.8f, 0.5f, 0.1f) : new Color(0.05f, 0.35f, 0.6f));
            stationScreen.SetPropertyBlock(stationColors);
        }
        private void DestroyCctvStation()
        { if (stationRoot != null) { stationRoot.SetActive(false); Destroy(stationRoot); } }
    }
}

using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        public DefensePresentation DefensePrefab;
        private readonly NetworkVariable<DefenseState> defense = new NetworkVariable<DefenseState>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public DefenseState Defense => defense.Value;
        private DefensePresentation defenseView;
        public bool HasDefensePresentation => HasDeviceLayout && DefensePrefab!=null && DefensePrefab.HasBindings &&
            defenseView!=null && defenseView.IsBoundTo(this);
        public bool DefenseActive => HasDefensePresentation && PvpRunning && Defense.Active(NetworkManager.ServerTime.Time);
        public float DefenseSpeed(LanPlayer player) => HasDefensePresentation && PvpRunning ? Defense.Speed(NetworkManager.ServerTime.Time,
            defenseView.Area.ContainsFeet(player.transform.position), AssignedRole(player.OwnerClientId) == VoiceRole.Monster) : 1;
        internal bool ActivateDefenseOnServer()
        {
            if (!IsServer || !PvpRunning || !HasDefensePresentation || !Defense.TryActivate(NetworkManager.ServerTime.Time, out var next)) return false;
            defense.Value = next; return true;
        }
        internal bool BreakDefenseOnServer()
        {
            if (!IsServer || !PvpRunning || !HasDefensePresentation || !Defense.TryBreak(out var next)) return false;
            defense.Value = next; return true;
        }
        internal bool RepairDefenseOnServer(uint epoch)
        {
            if (!IsServer || !PvpRunning || !HasDefensePresentation || !Defense.TryRepair(epoch, out var next)) return false;
            defense.Value = next; return true;
        }
        private void CreateDefense()
        {
            if (IsServer) defense.Value = Defense.Reset();
            if (defenseView!=null) return;
            if (!HasDeviceLayout || DefensePrefab==null || !DefensePrefab.HasBindings)
            { Debug.LogError("[BPVP-DEFENSE-VIEW] Missing/invalid defense prefab; PvP start is blocked."); return; }
            defenseView=Instantiate(DefensePrefab,transform,false);
            defenseView.name="Prototype electrical defense";
            PlaceDefense();
            if (!defenseView.Bind(this))
            {
                Destroy(defenseView.gameObject);defenseView=null;
                Debug.LogError("[BPVP-DEFENSE-VIEW] Defense prefab could not bind to this run.");return;
            }
            UpdateDefenseView();Physics.SyncTransforms();
        }
        private void PlaceDefense()
        {
            var floor = Session.Rooms.FloorTwoLayout;
            defenseView.transform.localPosition = Vector3.zero;
            if (floor != null && floor.Showing)
                defenseView.transform.position += floor.DefenseZone.position - defenseView.Zone.transform.position;
            Place(defenseView.SwitchTarget.transform, defenseView.SwitchText.transform, Devices.DefenseSwitch,
                DefensePrefab.SwitchTarget.transform, DefensePrefab.SwitchText.transform);
            Place(defenseView.FuseTarget.transform, defenseView.FuseText.transform, Devices.DefenseFuse,
                DefensePrefab.FuseTarget.transform, DefensePrefab.FuseText.transform);

            void Place(Transform body, Transform label, Transform anchor, Transform authoredBody, Transform authoredLabel)
            {
                var prefabRotation = Quaternion.Inverse(DefensePrefab.transform.rotation);
                var rotation = anchor.rotation * prefabRotation;
                body.SetPositionAndRotation(anchor.position, rotation * authoredBody.rotation);
                label.SetPositionAndRotation(anchor.position + rotation * (authoredLabel.position - authoredBody.position),
                    rotation * authoredLabel.rotation);
            }
        }
        private void UpdateDefenseView()
        {
            if (defenseView!=null) defenseView.Render(Defense,PvpEnabled,PvpRunning,
                NetworkManager.ServerTime.Time,Time.realtimeSinceStartupAsDouble);
        }
        private void DestroyDefense()
        {
            if (defenseView==null)return;
            defenseView.Release();Destroy(defenseView.gameObject);defenseView=null;
        }
    }
}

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
        public bool HasDefensePresentation => DefensePrefab!=null && DefensePrefab.HasBindings && DefensePrefab.HasFixedFrame &&
            defenseView!=null && defenseView.IsBoundTo(this);
        public bool DefenseActive => HasDefensePresentation && PvpRunning && Defense.Active(NetworkManager.ServerTime.Time);
        public float DefenseSpeed(LanPlayer player) => HasDefensePresentation && PvpRunning ? Defense.Speed(NetworkManager.ServerTime.Time,
            player.transform.position, AssignedRole(player.OwnerClientId) == VoiceRole.Monster) : 1;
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
            if (DefensePrefab==null || !DefensePrefab.HasBindings || !DefensePrefab.HasFixedFrame)
            { Debug.LogError("[BPVP-DEFENSE-VIEW] Missing/invalid defense prefab; PvP start is blocked."); return; }
            defenseView=Instantiate(DefensePrefab,transform,false);
            defenseView.name="Prototype electrical defense";
            if (!defenseView.Bind(this))
            {
                Destroy(defenseView.gameObject);defenseView=null;
                Debug.LogError("[BPVP-DEFENSE-VIEW] Defense prefab could not bind to this run.");return;
            }
            UpdateDefenseView();Physics.SyncTransforms();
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

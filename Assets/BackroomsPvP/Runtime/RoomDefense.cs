using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        public static readonly Vector3 DefenseSwitchPosition = new Vector3(-13.7f, 1.55f, -4.75f);
        public static readonly Vector3 DefenseFusePosition = new Vector3(3, 1.55f, -4.75f);
        private readonly NetworkVariable<DefenseState> defense = new NetworkVariable<DefenseState>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public DefenseState Defense => defense.Value;
        private GameObject defenseRoot;
        private Renderer defenseZone, defenseSwitch, defenseFuse;
        private TextMesh switchText, fuseText;
        private MaterialPropertyBlock defenseColors;
        private double nextDefenseView;
        public bool DefenseActive => PvpRunning && Defense.Active(NetworkManager.ServerTime.Time);
        public float DefenseSpeed(LanPlayer player) => PvpRunning ? Defense.Speed(NetworkManager.ServerTime.Time,
            player.transform.position, AssignedRole(player.OwnerClientId) == VoiceRole.Monster) : 1;
        internal bool ActivateDefenseOnServer()
        {
            if (!IsServer || !PvpRunning || !Defense.TryActivate(NetworkManager.ServerTime.Time, out var next)) return false;
            defense.Value = next; return true;
        }
        internal bool BreakDefenseOnServer()
        {
            if (!IsServer || !PvpRunning || !Defense.TryBreak(out var next)) return false;
            defense.Value = next; return true;
        }
        internal bool RepairDefenseOnServer(uint epoch)
        {
            if (!IsServer || !PvpRunning || !Defense.TryRepair(epoch, out var next)) return false;
            defense.Value = next; return true;
        }
        private void CreateDefense()
        {
            if (IsServer) defense.Value = Defense.Reset();
            if (defenseRoot != null || Panel == null || Panel.Label == null || Panel.Indicator == null) return;
            defenseRoot = new GameObject("Prototype electrical defense");
            defenseColors = new MaterialPropertyBlock();
            defenseRoot.transform.SetParent(transform, false);
            defenseSwitch = MakeDefenseTarget("Room 1 slow-zone switch", DefenseSwitchPosition, DefenseTargetKind.Switch, out switchText);
            defenseFuse = MakeDefenseTarget("Room 2 defense fuse", DefenseFusePosition, DefenseTargetKind.Fuse, out fuseText);
            var zone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            zone.name = "Room 3 slow zone (no collision)";
            zone.transform.SetParent(defenseRoot.transform, false);
            zone.transform.position = new Vector3(10, 0.015f, -2.5f);
            zone.transform.localScale = new Vector3(5, 0.02f, 4);
            zone.GetComponent<Collider>().enabled = false;
            defenseZone = zone.GetComponent<Renderer>();
            defenseZone.sharedMaterial = Panel.Indicator.sharedMaterial;
            UpdateDefenseView();
            Physics.SyncTransforms();
        }
        private Renderer MakeDefenseTarget(string name, Vector3 position, DefenseTargetKind kind, out TextMesh label)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = name; body.transform.SetParent(defenseRoot.transform, false);
            body.transform.position = position; body.transform.localScale = new Vector3(1.3f, 1.1f, 0.2f);
            var target = body.AddComponent<DefenseTarget>(); target.Kind = kind; target.Run = this;
            var renderer = body.GetComponent<Renderer>(); renderer.sharedMaterial = Panel.Indicator.sharedMaterial;
            label = Instantiate(Panel.Label, defenseRoot.transform);
            label.name = name + " label"; label.transform.position = position + Vector3.forward * 0.13f;
            label.transform.rotation = Quaternion.Euler(0, 180, 0); label.characterSize = 0.025f;
            return renderer;
        }
        private void DefenseColor(Renderer renderer, Color color)
        {
            defenseColors.SetColor("_BaseColor", color); renderer.SetPropertyBlock(defenseColors);
        }
        private void UpdateDefenseView()
        {
            if (defenseRoot == null) return;
            defenseRoot.SetActive(PvpEnabled);
            if (!PvpEnabled || Time.realtimeSinceStartupAsDouble < nextDefenseView) return;
            nextDefenseView = Time.realtimeSinceStartupAsDouble + 0.1;
            double now = NetworkManager.ServerTime.Time;
            bool active = DefenseActive;
            Color color = Defense.Broken ? new Color(0.7f, 0.1f, 0.08f) : active ? new Color(0.1f, 0.8f, 1) : new Color(0.3f, 0.35f, 0.4f);
            DefenseColor(defenseZone, color); DefenseColor(defenseSwitch, color);
            DefenseColor(defenseFuse, Defense.Broken ? new Color(0.8f, 0.1f, 0.05f) : new Color(0.1f, 0.8f, 0.2f));
            switchText.text = "SLOW ZONE\n" + (Defense.Broken ? "FUSE BROKEN" : !PvpRunning ? "WAITING" : active ?
                "ACTIVE " + Mathf.CeilToInt((float)(Defense.ActiveUntil - now)) + " s" : Defense.Ready(now) ? "E: ACTIVATE" :
                "READY IN " + Mathf.CeilToInt((float)(Defense.ReadyAt - now)) + " s");
            fuseText.text = "DEFENSE FUSE\n" + (Defense.Broken ? "BROKEN\nHold E: repair" : "ONLINE\nMonster: attack");
        }
        private void DestroyDefense()
        {
            if (defenseRoot != null) { defenseRoot.SetActive(false); Destroy(defenseRoot); }
        }
    }
}

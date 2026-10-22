using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    [RequireComponent(typeof(NetworkObject))]
    public sealed class RoomSwitch : NetworkBehaviour
    {
        public Renderer Indicator;
        public TextMesh Label;
        private readonly NetworkVariable<bool> active = new NetworkVariable<bool>(false,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private MaterialPropertyBlock colors;
        public bool IsOn => active.Value;

        public override void OnNetworkSpawn()
        {
            if (IsServer) active.Value = false;
            active.OnValueChanged += Changed;
            Refresh();
        }

        public override void OnNetworkDespawn()
        {
            active.OnValueChanged -= Changed;
            // Scene objects can survive a stop/rehost; don't leave stale visual state visible.
            Show(false);
        }

        internal void ToggleOnServer()
        {
            if (IsServer && IsSpawned) active.Value = !active.Value;
        }

        private void Changed(bool previous, bool current) => Refresh();

        internal void ResetOnServer()
        {
            if (IsServer && IsSpawned) { active.Value = false; Refresh(); }
        }
        private void Refresh() => Show(IsSpawned && active.Value);

        private void Show(bool on)
        {
            if (Label != null) Label.text = "TEST PANEL\n" + (on ? "ON" : "OFF");
            if (Indicator == null) return;
            if (colors == null) colors = new MaterialPropertyBlock();
            colors.SetColor("_BaseColor", on ? new Color(0.15f, 1, 0.25f) : new Color(0.55f, 0.12f, 0.08f));
            Indicator.SetPropertyBlock(colors);
        }
    }
}

using UnityEngine;

namespace BackroomsPvP
{
    // Geometry derives from the terminal's replicated state; no second state or client unlock RPC.
    public sealed class RoomExitDoor : MonoBehaviour
    {
        public RoomCodeTerminal Terminal;
        public GameObject DoorLeaf;
        public TextMesh Label;
        public Renderer Indicator;
        public ExitLandingVolume Landing;
        public bool HasValidLanding => Landing != null && Landing.IsValid &&
            (Landing.transform == transform || Landing.transform.IsChildOf(transform));
        public bool ContainsLanding(Vector3 feet) => HasValidLanding && Landing.ContainsFeet(feet);
        public bool IsOpen { get; private set; }
        private MaterialPropertyBlock colors;

        private void OnEnable()
        {
            if (Terminal != null) Terminal.SolvedStateChanged += Refresh;
            Refresh(Terminal != null && Terminal.IsSpawned && Terminal.IsSolved);
        }

        private void OnDisable()
        {
            if (Terminal != null) Terminal.SolvedStateChanged -= Refresh;
            Refresh(false);
        }

        private void Refresh(bool solved)
        {
            IsOpen = solved && Terminal != null && Terminal.IsSpawned;
            // Deactivate only the leaf: both its renderer and blocking collider leave the doorway.
            if (DoorLeaf != null) DoorLeaf.SetActive(!IsOpen);
            if (Label != null) Label.text = IsOpen ? "EXIT - OPEN" : "EXIT - LOCKED";
            if (Indicator == null) return;
            if (colors == null) colors = new MaterialPropertyBlock();
            colors.SetColor("_BaseColor", IsOpen ? new Color(0.15f, 1, 0.25f) : new Color(0.8f, 0.15f, 0.05f));
            Indicator.SetPropertyBlock(colors);
        }
    }
}

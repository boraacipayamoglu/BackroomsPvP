using UnityEngine;

namespace BackroomsPvP
{
    // Geometry consumes coordinated floor progress; no second solved state or client unlock RPC.
    public sealed class RoomExitDoor : MonoBehaviour
    {
        public RoomCodeTerminal Terminal;
        public RoomTestRun Run;
        public GameObject DoorLeaf;
        public TextMesh Label;
        public Renderer Indicator;
        public ExitLandingVolume Landing;
        public bool HasValidLanding => Landing != null && Landing.IsValid &&
            (Landing.transform == transform || Landing.transform.IsChildOf(transform));
        public bool ContainsLanding(Vector3 feet) => HasValidLanding && Landing.ContainsFeet(feet);
        public bool IsOpen { get; private set; }
        private MaterialPropertyBlock colors;
        private RoomTestRun subscribedRun;

        private void OnEnable()
        {
            subscribedRun = Run;
            if (subscribedRun != null) subscribedRun.FloorProgressChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (subscribedRun != null) subscribedRun.FloorProgressChanged -= Refresh;
            subscribedRun = null;
            Apply(false);
        }

        private void Update()
        {
            bool ready = Run != null && Run.Exit == this && Run.FloorExitReady;
            if (ready != IsOpen) Apply(ready);
        }
        private void Refresh() => Apply(Run != null && Run.Exit == this && Run.FloorExitReady);
        private void Apply(bool ready)
        {
            IsOpen = ready;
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

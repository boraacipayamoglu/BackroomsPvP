using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BackroomsPvP
{
    // Shared scene objects keep their network identity. Each peer applies the same authored poses.
    public sealed class JourneyFloorLayout : MonoBehaviour
    {
        [Serializable]
        public struct Placement
        {
            public Transform Target, Pose;
        }

        public GameObject BaseGeometry;
        public FloorContentAsset Content;
        // The content this layout must carry (decision 128 adds the new Floor 1 beside Floor 2).
        public string FloorId = "ventilation-maze";
        // A layout with its own light sets it on every computer while it shows and puts back the light it found. The local
        // monster sees with dark sight (the test floor's values).
        public bool OwnLight;
        public Color Ambient = new Color(0.14f, 0.14f, 0.17f), MonsterAmbient = new Color(0.45f, 0.45f, 0.5f);
        public float Reflections;
        // Lights outside the layout that its own light switches off, such as the scene's sun: without shadows it would
        // shine through the ceilings.
        public Light[] SceneLights;
        // A layout without camera places: while it shows, the cameras are off and CCTV refuses.
        public bool HidesCameras;
        // What its ten cameras are called on the screen, in their order. Without names they keep today's.
        public string[] CameraNames;
        // It has no shifting wall (decision 129): while it shows, the wall is hidden and does not move.
        public bool HidesShiftingWall;
        public Transform[] Entries;
        public Placement[] Placements;
        public Transform CardStand, DefenseZone;
        // Where its paper map lies at the start of a round, turned like its shelf. Without one the map lies beside the CCTV station.
        public Transform MapHome;
        // Its iron-bar gates and their keys. Without a set it has none.
        public FloorGateSet Gates;
        // The stone puzzle's pieces on this floor, or null: today's Floor 1 and Floor 2 have none.
        public StoneSet Stones;
        // The things to find and their places, or null.
        public FindSet Finds;
        private Pose[] basePoses;
        private bool lit;
        private AmbientMode foundMode;
        private Color foundAmbient;
        private float foundReflections;
        private bool[] foundLights;
        internal bool Showing { get; private set; }

        public bool TryGetIdentity(out FloorContentIdentity identity)
        {
            if (Content != null && Content.TryGetIdentity(out identity) &&
                identity.FloorId == FloorId && identity.LayoutId == FloorContentIdentity.BaseLayout) return true;
            identity = null;
            return false;
        }

        public bool HasBindings(RoomLayout rooms)
        {
            if (BaseGeometry == null || BaseGeometry == gameObject || transform.IsChildOf(BaseGeometry.transform) ||
                rooms == null || !TryGetIdentity(out _) || !Owns(CardStand) || !Owns(DefenseZone) ||
                Entries == null || Entries.Length != 4 || Placements == null || Placements.Length == 0 ||
                Gates != null && (!Owns(Gates.transform) || !Gates.IsValid) ||
                Stones != null && (!Owns(Stones.transform) || !Stones.IsValid) ||
                // The gate keys lie in the stone puzzle's item places.
                Gates != null && Gates.Keys.Length > 0 && (Stones == null || Gates.KeySectors.Length != Stones.Spots.Length) ||
                // The finds lie in the item places that the puzzle's things and the gate keys leave free.
                Finds != null && (!Owns(Finds.transform) || !Finds.IsValid || Gates == null || Gates.Keys.Length == 0 || !Finds.Continues(Stones))) return false;
            var targets = new HashSet<Transform>();
            foreach (var placement in Placements)
                // NGO moves the session root and its anchors to the persistent scene on startup.
                if (placement.Target == null || (placement.Target.gameObject.scene != gameObject.scene &&
                    !placement.Target.IsChildOf(rooms.transform)) ||
                    Owns(placement.Target) || placement.Target.IsChildOf(BaseGeometry.transform) ||
                    !Owns(placement.Pose) || !targets.Add(placement.Target)) return false;
            for (int i = 0; i < Entries.Length; i++)
            {
                if (!Owns(Entries[i]) || !RoomCaptureSet.ValidFeet(Entries[i].position) ||
                    !rooms.TryGetVoiceProfile(Entries[i].position, rooms.IdOf(this), out int sector, out _) || sector == 0) return false;
                for (int j = 0; j < i; j++)
                {
                    float distance = Vector3.Distance(Entries[i].position, Entries[j].position);
                    if (distance < 0.9f || i == 3 && distance < 15 || i < 3 && distance > 6) return false;
                }
            }
            return true;
        }

        private bool Owns(Transform value) => value != null && value != transform && value.IsChildOf(transform) &&
            float.IsFinite(value.position.x) && float.IsFinite(value.position.y) && float.IsFinite(value.position.z);

        internal bool TryGetEntry(PvpLobbyState roster, ulong participant, out Vector3 feet)
        {
            feet = default;
            int index = PvpEntrySet.EntryIndex(roster, participant);
            if (index < 0 || Entries == null || Entries.Length != 4 || !Owns(Entries[index])) return false;
            feet = Entries[index].position;
            return true;
        }

        // Today's places of the placed objects, read once when the scene has just loaded (RoomLayout.Awake). A client that
        // joins while this layout shows gets its networked objects (the code terminal, the exit) at the host's places
        // before the lobby state arrives. Read only then, those places would count as today's and stay after the round.
        private Pose[] homePoses;
        internal void RememberHome()
        {
            if (homePoses != null || Placements == null) return;
            var poses = new Pose[Placements.Length];
            for (int i = 0; i < poses.Length; i++)
            {
                if (Placements[i].Target == null) return; // Invalid authored data: HasBindings refuses the layout.
                poses[i] = new Pose(Placements[i].Target.position, Placements[i].Target.rotation);
            }
            homePoses = poses;
        }

        internal void Show(bool show)
        {
            if (Showing == show) return;
            if (basePoses == null) basePoses = homePoses;
            if (basePoses == null)
            {
                // In the Editor (previews and checks) nothing has moved: today's places are where the objects stand.
                basePoses = new Pose[Placements.Length];
                for (int i = 0; i < Placements.Length; i++)
                    basePoses[i] = new Pose(Placements[i].Target.position, Placements[i].Target.rotation);
            }
            for (int i = 0; i < Placements.Length; i++)
            {
                var entry = Placements[i];
                var pose = show ? new Pose(entry.Pose.position, entry.Pose.rotation) : basePoses[i];
                entry.Target.SetPositionAndRotation(pose.position, pose.rotation);
            }
            Showing = show;
            BaseGeometry.SetActive(!show);
            gameObject.SetActive(show);
            if (!show) basePoses = null;
            if (!show && lit)
            {
                RenderSettings.ambientMode = foundMode; RenderSettings.ambientLight = foundAmbient;
                RenderSettings.reflectionIntensity = foundReflections;
                for (int i = 0; SceneLights != null && i < SceneLights.Length; i++)
                    if (SceneLights[i] != null) SceneLights[i].enabled = foundLights[i];
                lit = false;
            }
        }

        // Sets this layout's light while it shows, with dark sight for the local monster.
        internal void ApplyLight(bool monster)
        {
            if (!OwnLight || !Showing) return;
            if (!lit)
            {
                foundMode = RenderSettings.ambientMode; foundAmbient = RenderSettings.ambientLight;
                foundReflections = RenderSettings.reflectionIntensity;
                foundLights = new bool[SceneLights?.Length ?? 0];
                for (int i = 0; i < foundLights.Length; i++) foundLights[i] = SceneLights[i] != null && SceneLights[i].enabled;
                lit = true;
            }
            foreach (var light in SceneLights ?? Array.Empty<Light>()) if (light != null) light.enabled = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = monster ? MonsterAmbient : Ambient;
            RenderSettings.reflectionIntensity = Reflections;
        }

#if UNITY_EDITOR
        public void Preview(bool show) => Show(show);
        public void PreviewLight(bool monster) => ApplyLight(monster);
#endif
    }
}

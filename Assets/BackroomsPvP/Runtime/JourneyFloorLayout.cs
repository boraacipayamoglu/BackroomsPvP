using System;
using System.Collections.Generic;
using UnityEngine;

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
        public Transform[] Entries;
        public Placement[] Placements;
        public Transform CardStand, DefenseZone;
        private Pose[] basePoses;
        internal bool Showing { get; private set; }

        public bool TryGetIdentity(out FloorContentIdentity identity)
        {
            if (Content != null && Content.TryGetIdentity(out identity) &&
                identity.FloorId == "ventilation-maze" && identity.LayoutId == FloorContentIdentity.BaseLayout) return true;
            identity = null;
            return false;
        }

        public bool HasBindings(RoomLayout rooms)
        {
            if (BaseGeometry == null || BaseGeometry == gameObject || transform.IsChildOf(BaseGeometry.transform) ||
                rooms == null || !TryGetIdentity(out _) || !Owns(CardStand) || !Owns(DefenseZone) ||
                Entries == null || Entries.Length != 4 || Placements == null || Placements.Length == 0) return false;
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
                    !rooms.TryGetVoiceProfile(Entries[i].position, 2, out int sector, out _) || sector == 0) return false;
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

        internal void Show(bool show)
        {
            if (Showing == show) return;
            if (basePoses == null)
            {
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
        }

#if UNITY_EDITOR
        public void Preview(bool show) => Show(show);
#endif
    }
}

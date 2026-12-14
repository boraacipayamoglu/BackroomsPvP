using System;
using System.Collections.Generic;
using UnityEngine;

namespace BackroomsPvP
{
    // Physical template validators stay separate from the floor's communication regions.
    public sealed class RoomVoiceBounds : MonoBehaviour, ISerializationCallbackReceiver
    {
        [Serializable]
        public struct Region
        {
            public int Room, Area;
            public Vector3 Min, Max;

            public Region(int room, int area, Vector3 min, Vector3 max)
            { Room = room; Area = area; Min = min; Max = max; }

            internal bool Contains(Vector3 point) => point.x >= Min.x && point.x <= Max.x &&
                point.y >= Min.y && point.y <= Max.y && point.z >= Min.z && point.z <= Max.z;
        }

        private const int MaximumRegions = 64;
        [Tooltip("Legacy footprint for earlier layouts.")]
        public Vector3 LocalMin, LocalMax;
        [Tooltip("Legacy sector splits for earlier layouts.")]
        public float FirstBoundary, SecondBoundary;
        [SerializeField] private bool useAuthoredRegions;
        [SerializeField] private Region[] regions;
        private bool checkedRegions, regionsValid;
        private FloorCommunicationDefinition checkedCommunication;
        private bool matchesCommunication;

        public bool HasAuthoredRegions => useAuthoredRegions;

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);
        private static bool Less(Vector3 a, Vector3 b) => a.x < b.x && a.y < b.y && a.z < b.z;

        private void Invalidate()
        {
            checkedRegions = false;
            checkedCommunication = null;
        }

        private void OnValidate() => Invalidate();
        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() => Invalidate();

#if UNITY_EDITOR
        public void ConfigureRegions(Region[] authored)
        {
            regions = authored == null ? null : (Region[])authored.Clone();
            useAuthoredRegions = true;
            Invalidate();
        }
#endif

        private bool ValidRegions()
        {
            if (!checkedRegions)
            {
                regionsValid = CheckRegionGeometry();
                checkedRegions = true;
            }
            return regionsValid;
        }

        private bool CheckRegionGeometry()
        {
            if (regions == null || regions.Length == 0 || regions.Length > MaximumRegions) return false;
            for (int i = 0; i < regions.Length; i++)
            {
                var region = regions[i];
                if (region.Room < 1 || region.Room > FloorCommunicationDefinition.MaximumId ||
                    region.Area < -1 || region.Area > FloorCommunicationDefinition.MaximumId ||
                    !Finite(region.Min) || !Finite(region.Max) || !Less(region.Min, region.Max)) return false;
                for (int j = 0; j < i; j++)
                {
                    var other = regions[j];
                    if (Less(Vector3.Max(region.Min, other.Min), Vector3.Min(region.Max, other.Max))) return false;
                }
            }
            return true;
        }

        internal bool Matches(FloorCommunicationDefinition definition)
        {
            if (!useAuthoredRegions) return true;
            if (definition == null || !ValidRegions()) return false;
            if (!ReferenceEquals(checkedCommunication, definition))
            {
                checkedCommunication = definition;
                matchesCommunication = false;
                var pairs = new HashSet<(int, int)>();
                foreach (var region in regions)
                {
                    if (!definition.AcceptsSpatialProfile(region.Room, region.Area)) return false;
                    if (region.Area >= 0) pairs.Add((region.Room, region.Area));
                }
                matchesCommunication = pairs.Count == definition.AcousticRegionCount;
            }
            return matchesCommunication;
        }

        private bool ValidLegacyFootprint => Finite(LocalMin) && Finite(LocalMax) && Less(LocalMin, LocalMax) &&
            Finite(FirstBoundary) && Finite(SecondBoundary) &&
            LocalMin.x < FirstBoundary && FirstBoundary < SecondBoundary && SecondBoundary < LocalMax.x;

        public bool IsValid
        {
            get
            {
                if (!isActiveAndEnabled || !(useAuthoredRegions ? ValidRegions() : ValidLegacyFootprint)) return false;
                var matrix = transform.localToWorldMatrix;
                for (int i = 0; i < 16; i++) if (!Finite(matrix[i])) return false;
                return Finite(matrix.determinant) && Mathf.Abs(matrix.determinant) > 1e-8f;
            }
        }
        // A sector can contain several acoustic regions. The paper map shows only its letter. Sector 0 means the whole floor.
        public bool TryGetMapExtent(int sector, out Bounds extent)
        {
            extent = default;
            if (!HasAuthoredRegions || !ValidRegions()) return false;
            bool found = false;
            foreach (var region in regions)
            {
                if (sector != 0 && region.Room != sector) continue;
                if (!found) extent.SetMinMax(region.Min, region.Max);
                else { extent.Encapsulate(region.Min); extent.Encapsulate(region.Max); }
                found = true;
            }
            return found;
        }

        internal bool TryGetRegion(Vector3 worldFeet, out int room, out int area)
        {
            room = 0;
            area = -1;
            if (!IsValid || !Finite(worldFeet)) return false;
            var point = transform.InverseTransformPoint(worldFeet);
            if (!Finite(point)) return false;
            if (useAuthoredRegions)
            {
                foreach (var region in regions)
                {
                    // Shared faces use the higher room ID, then the higher area ID.
                    if (!region.Contains(point) || region.Room < room || region.Room == room && region.Area <= area) continue;
                    room = region.Room;
                    area = region.Area;
                }
                return true;
            }
            // Legacy outer faces and doorway planes keep their original ownership.
            if (point.x < LocalMin.x || point.x > LocalMax.x || point.y < LocalMin.y || point.y > LocalMax.y ||
                point.z < LocalMin.z || point.z > LocalMax.z) return true;
            room = point.x < FirstBoundary ? 1 : point.x < SecondBoundary ? 2 : 3;
            return true;
        }
        private void OnDrawGizmosSelected()
        {
            var savedMatrix = Gizmos.matrix; var savedColor = Gizmos.color;
            try
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                bool valid = IsValid;
                if (useAuthoredRegions && regions != null)
                {
                    foreach (var region in regions)
                    {
                        Gizmos.color = valid ? Color.HSVToRGB(Mathf.Repeat(region.Area * 0.27f, 1), 0.7f, 1) : Color.red;
                        if (Finite(region.Min) && Finite(region.Max) && Less(region.Min, region.Max))
                            Gizmos.DrawWireCube((region.Min + region.Max) * 0.5f, region.Max - region.Min);
                    }
                }
                else
                {
                    Gizmos.color = valid ? Color.cyan : Color.red;
                    if (Finite(LocalMin) && Finite(LocalMax)) Gizmos.DrawWireCube((LocalMin + LocalMax) * 0.5f, LocalMax - LocalMin);
                }
            }
            finally { Gizmos.matrix = savedMatrix; Gizmos.color = savedColor; }
        }
    }
}

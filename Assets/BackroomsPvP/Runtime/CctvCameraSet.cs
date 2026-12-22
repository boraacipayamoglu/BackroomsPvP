using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace BackroomsPvP
{
    // Ten paired scene views/signals. Only the operator's existing camera renders a selected feed.
    public sealed class CctvCameraSet : MonoBehaviour
    {
        [Serializable] public sealed class Feed
        {
            public string Name;
            public int Sector;
            public Transform Pose,Signal;
        }
        public RoomLayout Owner;
        public Feed[] Feeds;
        // One-time Editor migration data; never used as runtime fallbacks.
        [HideInInspector,FormerlySerializedAs("Room1")] public Transform LegacyRoom1;
        [HideInInspector,FormerlySerializedAs("Room2")] public Transform LegacyRoom2;
        [HideInInspector,FormerlySerializedAs("Room3")] public Transform LegacyRoom3;
        public Transform Anchor(int index) => Feeds!=null && index>=0 && index<Feeds.Length ? Feeds[index]?.Pose : null;
        public Transform Signal(int index) => Feeds!=null && index>=0 && index<Feeds.Length ? Feeds[index]?.Signal : null;
        // A layout with its own camera names shows those while it shows (the new Floor 1); else today's names.
        public string FeedName(int index)
        {
            if (!IsValid || index < 0 || index >= Feeds.Length) return "Unavailable";
            var shown = Owner.ShownLayout;
            return shown != null && shown.CameraNames != null && shown.CameraNames.Length == Feeds.Length && !string.IsNullOrWhiteSpace(shown.CameraNames[index])
                ? shown.CameraNames[index] : Feeds[index].Name;
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool ValidFrame(Transform frame) =>
            Finite(frame.localToWorldMatrix.determinant) && Mathf.Abs(frame.localToWorldMatrix.determinant) > 0.000001f;

        public static bool ValidPose(int index, Vector3 position, Quaternion rotation)
        {
            if (index < 0 || index >= CctvRules.CameraCount || !Finite(position.x) || !Finite(position.y) || !Finite(position.z) ||
                Mathf.Abs(position.x)>2048 || Mathf.Abs(position.z)>2048 ||
                position.y < 0.2f || position.y > 2.9f || !Finite(rotation.x) || !Finite(rotation.y) ||
                !Finite(rotation.z) || !Finite(rotation.w)) return false;
            float length = Quaternion.Dot(rotation, rotation);
            return length > 0.999f && length < 1.001f && (rotation * Vector3.forward).y < -0.01f;
        }

        public bool IsValid
        {
            get
            {
                if (!isActiveAndEnabled || !ValidFrame(transform) || Owner==null || !Owner.isActiveAndEnabled || Owner.CctvCameras!=this ||
                    transform==Owner.transform || !transform.IsChildOf(Owner.transform) ||
                    Feeds==null || Feeds.Length!=CctvRules.CameraCount) return false;
                // A layout without camera places has no cameras (new floor plan, step 1d).
                if (Owner.ShownLayout is { HidesCameras: true }) return false;
                for (int i = 0; i < CctvRules.CameraCount; i++)
                {
                    var feed=Feeds[i];var anchor = Anchor(i);var signal=Signal(i);
                    if(feed==null || string.IsNullOrWhiteSpace(feed.Name) || feed.Name.Length>48 || feed.Sector<1 || feed.Sector>3)return false;
                    if (anchor == null || anchor == transform || !anchor.gameObject.activeInHierarchy ||
                        !anchor.IsChildOf(transform) || !ValidFrame(anchor) || !ValidPose(i, anchor.position, anchor.rotation)) return false;
                    if(signal==null || signal==transform || !signal.gameObject.activeInHierarchy || !signal.IsChildOf(transform) ||
                        !ValidFrame(signal) || !Finite(signal.position.x) || !Finite(signal.position.y) || !Finite(signal.position.z) ||
                        signal.position.y<0.2f || signal.position.y>2.9f || signal==anchor)return false;
                    bool secondFloor = Owner.ShownLayout != null;
                    if (!Owner.TryGetVoiceRoom(anchor.position, out int cameraSector) || cameraSector == 0 ||
                        !Owner.TryGetVoiceRoom(signal.position, out int signalSector) || signalSector != cameraSector ||
                        (!secondFloor && cameraSector != feed.Sector)) return false;
                    for (int j = 0; j < i; j++) if (anchor==Anchor(j) || anchor==Signal(j) || signal==Anchor(j) || signal==Signal(j) ||
                        string.Equals(feed.Name,Feeds[j].Name,StringComparison.OrdinalIgnoreCase)) return false;
                }
                return true;
            }
        }
        public bool TryGetSignal(int index,out Vector3 position)
        {
            position=default;
            if(index<0 || index>=CctvRules.CameraCount || !IsValid)return false;
            position=Signal(index).position;return true;
        }
        public bool TryGetPose(int index, out Vector3 position, out Quaternion rotation)
        {
            position = default; rotation = Quaternion.identity;
            if (index < 0 || index >= CctvRules.CameraCount || !IsValid) return false;
            var anchor = Anchor(index); position = anchor.position; rotation = anchor.rotation; return true;
        }
        private void OnDrawGizmosSelected()
        {
            var color = Gizmos.color;
            try
            {
                Gizmos.color = IsValid ? Color.cyan : Color.red;
                for (int i = 0; i < CctvRules.CameraCount; i++) if (Anchor(i) != null)
                { Gizmos.DrawWireSphere(Anchor(i).position,0.1f); Gizmos.DrawRay(Anchor(i).position,Anchor(i).forward);
                    if(Signal(i)!=null){Gizmos.DrawWireSphere(Signal(i).position,0.2f);Gizmos.DrawLine(Anchor(i).position,Signal(i).position);} }
            }
            finally { Gizmos.color = color; }
        }
    }
}

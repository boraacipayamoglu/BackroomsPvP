using UnityEngine;

namespace BackroomsPvP
{
    // Authored view poses only. These transforms are not cameras/listeners or network objects.
    public sealed class CctvCameraSet : MonoBehaviour
    {
        public Transform Room1, Room2, Room3;
        public Transform Anchor(int index) => index == 0 ? Room1 : index == 1 ? Room2 : index == 2 ? Room3 : null;
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool ValidFrame(Transform frame) =>
            Finite(frame.localToWorldMatrix.determinant) && Mathf.Abs(frame.localToWorldMatrix.determinant) > 0.000001f;

        public static bool ValidPose(int index, Vector3 position, Quaternion rotation)
        {
            if (index < 0 || index >= CctvRules.CameraCount || RoomLayout.RoomAt(position) != index + 1 ||
                position.y < 0.2f || position.y > 2.9f || !Finite(rotation.x) || !Finite(rotation.y) ||
                !Finite(rotation.z) || !Finite(rotation.w)) return false;
            float length = Quaternion.Dot(rotation, rotation);
            return length > 0.999f && length < 1.001f && (rotation * Vector3.forward).y < -0.01f;
        }

        public bool IsValid
        {
            get
            {
                if (!isActiveAndEnabled || !ValidFrame(transform)) return false;
                for (int i = 0; i < CctvRules.CameraCount; i++)
                {
                    var anchor = Anchor(i);
                    if (anchor == null || anchor == transform || !anchor.gameObject.activeInHierarchy ||
                        !anchor.IsChildOf(transform) || !ValidFrame(anchor) || !ValidPose(i, anchor.position, anchor.rotation)) return false;
                    for (int j = 0; j < i; j++) if (anchor == Anchor(j)) return false;
                }
                return true;
            }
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
                { Gizmos.DrawWireSphere(Anchor(i).position,0.1f); Gizmos.DrawRay(Anchor(i).position,Anchor(i).forward); }
            }
            finally { Gizmos.color = color; }
        }
    }
}

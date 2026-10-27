using UnityEngine;

namespace BackroomsPvP
{
    // The current three-room communication footprint. Physical template validators stay separate.
    public sealed class RoomVoiceBounds : MonoBehaviour
    {
        public Vector3 LocalMin, LocalMax;
        public float FirstBoundary, SecondBoundary;
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);
        public bool IsValid
        {
            get
            {
                if (!isActiveAndEnabled || !Finite(LocalMin) || !Finite(LocalMax) ||
                    LocalMin.y >= LocalMax.y || LocalMin.z >= LocalMax.z ||
                    !Finite(FirstBoundary) || !Finite(SecondBoundary) ||
                    !(LocalMin.x < FirstBoundary && FirstBoundary < SecondBoundary && SecondBoundary < LocalMax.x)) return false;
                var matrix = transform.localToWorldMatrix;
                for (int i = 0; i < 16; i++) if (!Finite(matrix[i])) return false;
                return Finite(matrix.determinant) && Mathf.Abs(matrix.determinant) > 1e-8f;
            }
        }
        public bool TryGetRoom(Vector3 worldFeet, out int room)
        {
            room = 0;
            if (!IsValid || !Finite(worldFeet)) return false;
            var point = transform.InverseTransformPoint(worldFeet);
            if (!Finite(point)) return false;
            // Outer faces belong to the footprint; doorway planes belong to the higher room.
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
                Gizmos.matrix = transform.localToWorldMatrix; Gizmos.color = IsValid ? Color.cyan : Color.red;
                if (Finite(LocalMin) && Finite(LocalMax)) Gizmos.DrawWireCube((LocalMin + LocalMax) * 0.5f, LocalMax - LocalMin);
            }
            finally { Gizmos.matrix = savedMatrix; Gizmos.color = savedColor; }
        }
    }
}

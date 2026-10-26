using UnityEngine;

namespace BackroomsPvP
{
    // Authored foot-position bounds in this object's local space. No trigger collider or RPC.
    public sealed class ExitLandingVolume : MonoBehaviour
    {
        public Vector3 LocalMin = new Vector3(16.5f, -0.15f, -1.5f);
        public Vector3 LocalMax = new Vector3(19.3f, 0.5f, 1.5f);

        public bool IsValid
        {
            get
            {
                if (!isActiveAndEnabled || !EscapeRules.ValidLandingBounds(LocalMin, LocalMax)) return false;
                var matrix = transform.localToWorldMatrix;
                for (int i = 0; i < 16; i++) if (!Finite(matrix[i])) return false;
                return Finite(matrix.determinant) && Mathf.Abs(matrix.determinant) >= 0.000001f;
            }
        }
        public bool ContainsFeet(Vector3 worldFeet) => IsValid &&
            EscapeRules.OnLanding(transform.InverseTransformPoint(worldFeet), LocalMin, LocalMax);

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private void OnDrawGizmosSelected()
        {
            if (!IsValid) return;
            var matrix = Gizmos.matrix; var color = Gizmos.color;
            try
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube((LocalMin + LocalMax) * 0.5f, LocalMax - LocalMin);
            }
            finally { Gizmos.matrix = matrix; Gizmos.color = color; }
        }
    }
}

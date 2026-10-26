using UnityEngine;

namespace BackroomsPvP
{
    // Authored foot bounds in the defense root's local space; no trigger collider or network state.
    public sealed class DefenseZoneVolume : MonoBehaviour
    {
        public Vector3 LocalMin = new Vector3(7.5f,-0.15f,-4.5f);
        public Vector3 LocalMax = new Vector3(12.5f,0.5f,-0.5f);
        public bool IsValid
        {
            get
            {
                // Neutral mode hides the whole view. Its definition must still validate before a reset.
                if(!enabled || !Finite(LocalMin) || !Finite(LocalMax) ||
                    LocalMin.x>=LocalMax.x || LocalMin.y>=LocalMax.y || LocalMin.z>=LocalMax.z)return false;
                var matrix=transform.localToWorldMatrix;
                for(int i=0;i<16;i++)if(!Finite(matrix[i]))return false;
                return Finite(matrix.determinant) && Mathf.Abs(matrix.determinant)>=0.000001f;
            }
        }
        public bool ContainsFeet(Vector3 worldFeet)
        {
            if(!IsValid || !Finite(worldFeet))return false;
            var feet=transform.InverseTransformPoint(worldFeet);
            return Finite(feet) && feet.x>=LocalMin.x && feet.x<=LocalMax.x &&
                feet.y>=LocalMin.y && feet.y<=LocalMax.y && feet.z>=LocalMin.z && feet.z<=LocalMax.z;
        }
        public bool MatchesMarker(Transform marker) => IsValid && marker!=null && marker.parent==transform &&
            Quaternion.Angle(marker.localRotation,Quaternion.identity)<0.001f && Finite(marker.localPosition) && Finite(marker.localScale) &&
            Mathf.Abs(marker.localPosition.x-(LocalMin.x+LocalMax.x)*0.5f)<0.0001f &&
            Mathf.Abs(marker.localPosition.z-(LocalMin.z+LocalMax.z)*0.5f)<0.0001f &&
            Mathf.Abs(marker.localScale.x-(LocalMax.x-LocalMin.x))<0.0001f &&
            Mathf.Abs(marker.localScale.z-(LocalMax.z-LocalMin.z))<0.0001f;
        private static bool Finite(float value)=>!float.IsNaN(value) && !float.IsInfinity(value);
        private static bool Finite(Vector3 value)=>Finite(value.x) && Finite(value.y) && Finite(value.z);
        private void OnDrawGizmosSelected()
        {
            if(!IsValid)return;
            var matrix=Gizmos.matrix;var color=Gizmos.color;
            try{Gizmos.matrix=transform.localToWorldMatrix;Gizmos.color=Color.cyan;Gizmos.DrawWireCube((LocalMin+LocalMax)*0.5f,LocalMax-LocalMin);}
            finally{Gizmos.matrix=matrix;Gizmos.color=color;}
        }
    }
}

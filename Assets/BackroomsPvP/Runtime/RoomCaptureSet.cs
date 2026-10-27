using UnityEngine;

namespace BackroomsPvP
{
    // Authored foot positions only. Current player/marker heading stays fixed, as with spawn anchors.
    public sealed class RoomCaptureSet : MonoBehaviour
    {
        public Transform First,Second,Third;
        public static readonly Vector3 MarkerOffset=new Vector3(0,-0.085f,0),LabelOffset=new Vector3(0,0.9f,1.1f);
        public Transform Anchor(int index)=>index==0?First:index==1?Second:index==2?Third:null;
        private static bool Finite(float value)=>!float.IsNaN(value) && !float.IsInfinity(value);
        private static bool Frame(Transform value)=>value!=null && value.gameObject.activeInHierarchy &&
            Finite(value.localToWorldMatrix.determinant) && Mathf.Abs(value.localToWorldMatrix.determinant)>1e-8f;
        public static bool ValidFeet(Vector3 value)=>RoomLayout.RoomAt(value)==1 && value.y>=0 && value.y<=0.5f;
        public bool IsValid
        {
            get
            {
                if(!isActiveAndEnabled || !Frame(transform))return false;
                for(int i=0;i<3;i++)
                {
                    var anchor=Anchor(i);
                    if(!Frame(anchor) || anchor==transform || !anchor.IsChildOf(transform) || !ValidFeet(anchor.position))return false;
                    for(int j=0;j<i;j++)
                    {
                        var delta=anchor.position-Anchor(j).position;delta.y=0;
                        if(delta.sqrMagnitude<1.2f*1.2f)return false;
                    }
                }
                return true;
            }
        }
        public bool TryGetPosition(int index,out Vector3 position)
        {
            position=default;
            if(index<0 || index>=3 || !IsValid)return false;
            position=Anchor(index).position;return true;
        }
        private void OnDrawGizmosSelected()
        {
            var saved=Gizmos.color;
            try
            {
                Gizmos.color=IsValid?Color.cyan:Color.red;
                for(int i=0;i<3;i++)if(Anchor(i)!=null)Gizmos.DrawWireSphere(Anchor(i).position+Vector3.up,0.35f);
            }
            finally{Gizmos.color=saved;}
        }
    }
}

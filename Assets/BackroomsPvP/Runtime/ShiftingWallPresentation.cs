using System.Collections.Generic;
using UnityEngine;

namespace BackroomsPvP
{
    // Owns the local mesh/collider only. Queue, occupancy, trigger and pose rules stay with the run.
    public sealed class ShiftingWallPresentation : MonoBehaviour
    {
        public Renderer Surface;
        public MeshFilter Shape;
        public BoxCollider Solid;
        private RoomTestRun owner;
        private readonly List<Collider> colliders=new List<Collider>(1);
        public bool HasBindings
        {
            get
            {
                GetComponents(colliders);
                return enabled && gameObject.activeSelf && transform.childCount==0 &&
            Surface!=null && Surface.transform==transform && Surface.enabled && Surface.sharedMaterial!=null &&
            Shape!=null && Shape.transform==transform && Shape.sharedMesh!=null &&
            Solid!=null && Solid.transform==transform && Solid.enabled && !Solid.isTrigger &&
            Solid.center==Vector3.zero && Solid.size==Vector3.one && colliders.Count==1 &&
            GetComponent<Rigidbody>()==null && transform.localScale==ShiftingWallState.Size &&
            Quaternion.Angle(transform.localRotation,Quaternion.identity)<0.001f;
            }
        }
        public bool IsBoundTo(RoomTestRun value) => value!=null && owner==value && transform.parent==value.transform &&
            HasBindings && Quaternion.Angle(transform.rotation,Quaternion.identity)<0.001f &&
            Vector3.Distance(transform.lossyScale,ShiftingWallState.Size)<0.0001f;
        public bool Bind(RoomTestRun value,Material style)
        {
            if(value==null || owner!=null && owner!=value || !HasBindings || transform.parent!=value.transform)return false;
            owner=value;
            if(!IsBoundTo(value)){owner=null;return false;}
            if(style!=null)Surface.sharedMaterial=style;
            var colors=new MaterialPropertyBlock();colors.SetColor("_BaseColor",new Color(0.85f,0.43f,0.12f));
            Surface.SetPropertyBlock(colors);return true;
        }
        public bool Apply(byte layout)
        {
            if(!IsBoundTo(owner) || layout>1)return false;
            transform.position=ShiftingWallState.Position(layout);return true;
        }
        public void Release()
        {
            owner=null;gameObject.SetActive(false);
        }
    }
}

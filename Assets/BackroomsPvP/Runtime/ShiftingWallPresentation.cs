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
        private Transform frame;
        private Vector3 origin;
        private Quaternion orientation;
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
            (owner != null || Quaternion.Angle(transform.localRotation,Quaternion.identity)<0.001f);
            }
        }
        public bool IsBoundTo(RoomTestRun value) => value!=null && owner==value && transform.parent==value.transform &&
            HasBindings && value.HasWallFrame && frame == value.WallFrame &&
            origin.Equals(frame.position) && orientation.Equals(frame.rotation) && Quaternion.Angle(transform.rotation, orientation)<0.001f &&
            Vector3.Distance(transform.lossyScale,ShiftingWallState.Size)<0.0001f;
        public bool Bind(RoomTestRun value,Material style)
        {
            if(value==null || owner!=null || !HasBindings || !value.HasWallFrame || transform.parent!=value.transform)return false;
            owner=value;
            frame=value.WallFrame;
            origin=frame.position;
            orientation=frame.rotation;
            transform.rotation=orientation;
            if(!IsBoundTo(value)){owner=null;frame=null;return false;}
            if(style!=null)Surface.sharedMaterial=style;
            var colors=new MaterialPropertyBlock();colors.SetColor("_BaseColor",new Color(0.85f,0.43f,0.12f));
            Surface.SetPropertyBlock(colors);return true;
        }
        public bool Apply(byte layout)
        {
            if(!IsBoundTo(owner) || layout>1)return false;
            transform.position=origin + orientation * ShiftingWallState.LocalPosition(layout);return true;
        }
        internal void Relocate()
        {
            origin = frame.position;
            orientation = frame.rotation;
            transform.rotation = orientation;
        }
        public void Release()
        {
            owner=null;frame=null;gameObject.SetActive(false);
        }
    }
}

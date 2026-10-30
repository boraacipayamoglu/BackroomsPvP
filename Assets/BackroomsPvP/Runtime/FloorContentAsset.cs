using System;
using UnityEngine;

namespace BackroomsPvP
{
    [CreateAssetMenu(menuName="BackroomsPvP/Floor Content Identity",fileName="FloorContent")]
    public sealed class FloorContentAsset : ScriptableObject,ISerializationCallbackReceiver
    {
        [SerializeField] private string floorId="",layoutId="";
        [NonSerialized] private bool built;
        [NonSerialized] private FloorContentIdentity snapshot;
        private void OnValidate(){built=false;snapshot=null;}
        public void OnBeforeSerialize(){}
        public void OnAfterDeserialize()=>OnValidate();
        public bool TryGetIdentity(out FloorContentIdentity identity)
        {
            if(!built){FloorContentIdentity.TryCreate(floorId,layoutId,out snapshot);built=true;}
            identity=snapshot;return identity!=null;
        }
        // Only the current authored floor is playable. Generic IDs do not enable a variant or loader.
        public bool TryGetCurrentIdentity(out FloorContentIdentity identity)
        {
            if(TryGetIdentity(out identity) && identity.FloorId=="room-greybox" && identity.LayoutId==FloorContentIdentity.BaseLayout)return true;
            identity=null;return false;
        }
    }
}

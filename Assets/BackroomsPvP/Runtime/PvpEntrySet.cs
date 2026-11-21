using UnityEngine;

namespace BackroomsPvP
{
    // PvP round-start feet, separate from admission slots. The accepted roster owns roles.
    public sealed class PvpEntrySet : MonoBehaviour
    {
        public RoomLayout Owner;
        public Transform Survivor0,Survivor1,Survivor2,Monster;
        public Transform Anchor(int index)=>index==0?Survivor0:index==1?Survivor1:index==2?Survivor2:index==3?Monster:null;
        public static bool ValidPosition(RoomLayout owner,Vector3 feet)=>owner!=null && float.IsFinite(feet.y) &&
            feet.y>=0 && feet.y<=0.5f && owner.TryGetVoiceRoom(feet,out int sector) && sector!=0;
        public bool IsValid
        {
            get
            {
                if(!isActiveAndEnabled || Owner==null || Owner.PvpEntries!=this || !Owner.isActiveAndEnabled ||
                    transform==Owner.transform || !transform.IsChildOf(Owner.transform))return false;
                for(int i=0;i<4;i++)
                {
                    var point=Anchor(i);
                    if(point==null || !point.gameObject.activeInHierarchy || point==transform || !point.IsChildOf(transform) ||
                        !ValidPosition(Owner,point.position))return false;
                    for(int j=0;j<i;j++)
                    {
                        var delta=point.position-Anchor(j).position;delta.y=0;
                        // These are current authoring bounds, not a speed, grace period or spawn protection rule.
                        if(delta.sqrMagnitude<0.9f*0.9f || i==3 && delta.sqrMagnitude<15*15 ||
                            i<3 && delta.sqrMagnitude>6*6)return false;
                    }
                }
                return true;
            }
        }
        public bool TryGetPosition(PvpLobbyState acceptedRoster,ulong participant,out Vector3 feet)
        {
            feet=default;
            if (!IsValid) return false;
            int index = EntryIndex(acceptedRoster, participant);
            if (index < 0) return false;
            feet = Anchor(index).position;
            return true;
        }

        internal static int EntryIndex(PvpLobbyState acceptedRoster, ulong participant)
        {
            if (!RoundLifecycleRules.ValidRunningRoster(acceptedRoster)) return -1;
            if (participant == acceptedRoster.Monster) return 3;
            int survivor=0;
            for(int i=0;i<4;i++)
            {
                ulong id=acceptedRoster.PlayerAt(i);
                if(id==acceptedRoster.Monster)continue;
                if (id == participant) return survivor;
                survivor++;
            }
            return -1;
        }
        private void OnDrawGizmosSelected()
        {
            var previous=Gizmos.color;
            try{for(int i=0;i<4;i++)if(Anchor(i)!=null)
            {Gizmos.color=!IsValid?Color.red:i==3?Color.magenta:Color.cyan;Gizmos.DrawWireSphere(Anchor(i).position+Vector3.up,0.35f);}}
            finally{Gizmos.color=previous;}
        }
    }
}

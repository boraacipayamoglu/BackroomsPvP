using System;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private int facilityWaypoint;
        private bool StepFacilityLayout()
        {
            if(!command.StartsWith("facility-",StringComparison.Ordinal))return false;
            if(Local==null || Run==null || !Run.IsSpawned)return true;
            var layout=session.Rooms.Level.Facility;Require(layout!=null && layout.HasBindings,"facility routes unavailable");
            bool place=command.StartsWith("facility-place-",StringComparison.Ordinal);
            int index=int.Parse(command.Substring(command.LastIndexOf('-')+1));Require(index>=0 && index<layout.Walks.Length,"unknown facility path");
            var walk=layout.Walks[index];Local.SubmitTestInput(Vector2.zero,90);
            if(!acted)
            {
                acted=true;facilityWaypoint=0;levelNextTrace=0;
                if(place && slot==0)
                {
                    Player(0).ResetForRunOnServer(new Vector3(-13,0.1f,0));
                    Player(2).ResetForRunOnServer(new Vector3(-10,0.1f,3.7f));
                    Player(3).ResetForRunOnServer(new Vector3(-7,0.1f,3.7f));
                    Player(1).ResetForRunOnServer(walk.Points[0].position);
                }
            }
            if(place || slot!=1){if(Elapsed>0.7)Ack();return true;}
            var goal=walk.Points[facilityWaypoint].position;var delta=goal-Local.transform.position;delta.y=0;
            if(Elapsed>=levelNextTrace)
            { levelNextTrace=Elapsed+3;Debug.Log("[BPVP-FACILITY-WALK] trace index="+index+" waypoint="+facilityWaypoint+" feet="+Local.transform.position.ToString("F3")+" goal="+goal.ToString("F3")); }
            if(delta.magnitude<0.22f)
            {
                if(!session.Rooms.TryGetVoiceProfile(Local.transform.position,out int room,out int area) ||
                    !voice.Profiles.TryGetValue(manager.LocalClientId,out var profile) || profile.Room!=room || profile.Area!=area)return true;
                Require(room>=1 && room<=3 && area==room,"facility voice profile lost");
                if(++facilityWaypoint==walk.Points.Length)
                {
                    Debug.Log("[BPVP-FACILITY-WALK] PASS index="+index+" name="+walk.Name+" points="+walk.Points.Length+" role="+Run.AssignedRole(manager.LocalClientId)+" seconds="+Elapsed.ToString("F2"));Ack();
                }
                return true;
            }
            Local.SubmitTestInput(Vector2.up*Mathf.Min(delta.magnitude*0.45f,0.65f),Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg);return true;
        }
#endif
    }
}

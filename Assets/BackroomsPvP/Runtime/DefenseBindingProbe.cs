using System;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private Vector3 zoneMovementStart,zoneSurvivorStart;
        private bool StepDefenseBinding()
        {
            if(command==null || !command.StartsWith("zone-",StringComparison.Ordinal))return false;
            if(Local==null || Run==null || !Run.IsSpawned)return true;
            var view=Run.GetComponentInChildren<DefensePresentation>(true);
            Require(view!=null && view.IsBoundTo(Run),"defense fixture binding");
            var area=view.Area;
            bool walk=command=="zone-walk-inside" || command=="zone-walk-old";
            // On Floor 2 and on the new Floor 1 the players stand in front of the placed devices; today's floor has fixed places.
            bool ventilation = Run.Session.Rooms.ShownLayout != null;
            var target = command == "zone-activate" || command == "zone-place-switch" ? Run.Devices.DefenseSwitch : Run.Devices.DefenseFuse;
            float facing = Mathf.Repeat(target.eulerAngles.y + 180, 360);
            Local.SubmitTestInput(walk && (slot==0 || slot==2) && Elapsed>=0.8 && Elapsed<1.8?Vector2.up:Vector2.zero,walk?90:facing);
            if(!acted)
            {
                acted=true;
                switch(command)
                {
                    case "zone-invalid":
                        var saved=view.Area;uint stamp=Run.Stamp,round=Run.Lobby.Round;var epochs=new uint[4];
                        for(int i=0;i<4;i++)epochs[i]=Player(i).RepositionEpoch;
                        try
                        {
                            view.Area=null;Require(!Run.HasDefensePresentation,"missing area accepted");
                            if(slot==0)Require(!Run.TryStartPvpRound() && Run.Stamp==stamp && Run.Lobby.Round==round,"invalid area started/reset round");
                        }
                        finally{view.Area=saved;}
                        for(int i=0;i<4;i++)Require(Player(i).RepositionEpoch==epochs[i],"invalid area partly moved player");
                        break;
                    case "zone-shift":
                        // Same authored placement on each peer; this is not transform replication for moving defenses.
                        view.transform.localPosition=Vector3.forward;Physics.SyncTransforms();break;
                    case "zone-place-switch":case "zone-place-fuse":case "zone-place-repair":case "zone-place-inside":case "zone-place-old":
                        if (ventilation)
                        {
                            if (slot == 0)
                            {
                                int actor = command == "zone-place-switch" ? 3 : command == "zone-place-fuse" ? 0 : 2;
                                var point = target.position + target.forward * 1.65f;
                                Player(actor).ResetForRunOnServer(new Vector3(point.x, 0.1f, point.z));
                                Physics.SyncTransforms();
                            }
                            break;
                        }
                        if(slot==0)for(int i=0;i<4;i++)
                        {
                            var position=new Vector3(-9+i,0.1f,2);
                            if(command=="zone-place-switch" && i==1)position=new Vector3(Run.Devices.DefenseSwitch.position.x,0.1f,Run.Devices.DefenseSwitch.position.z+2.65f);
                            if(command=="zone-place-fuse" && i==0 || command=="zone-place-repair" && i==2)position=new Vector3(Run.Devices.DefenseFuse.position.x,0.1f,Run.Devices.DefenseFuse.position.z+2.65f);
                            if((command=="zone-place-inside" || command=="zone-place-old") && i==0)
                                position=new Vector3(8,0.1f,command=="zone-place-inside"?0:-4);
                            if((command=="zone-place-inside" || command=="zone-place-old") && i==2)position=new Vector3(8,0.1f,-2);
                            Player(i).ResetForRunOnServer(position);
                        }
                        Physics.SyncTransforms();break;
                }
            }
            if(walk && !sampled && Elapsed>=0.45){sampled=true;zoneMovementStart=Player(0).transform.position;zoneSurvivorStart=Player(2).transform.position;}
            if(command=="zone-activate" && slot==(ventilation ? 3 : 1) && !selected && Elapsed>=0.4)
            {selected=true;Local.SendTestInteraction(Run.NetworkObject,facing);}
            if(command=="zone-break" && slot==0 && !selected && Elapsed>=0.4)
            {selected=true;Local.SendTestRawAttack(facing,0,Run.Stamp);}
            if(command=="zone-repair" && slot==2 && Elapsed>=0.3)Local.HoldTestDefenseRepair();
            if(Elapsed<0.8)return true;
            switch(command)
            {
                case "zone-shift":case "zone-retained":
                    Require(area.ContainsFeet(new Vector3(10,0.1f,0)) && !area.ContainsFeet(new Vector3(10,0.1f,-4)),"new/old zone lookup");
                    Require(view.SwitchTarget.transform.position==Run.Devices.DefenseSwitch.position+Vector3.forward &&
                        view.FuseTarget.transform.position==Run.Devices.DefenseFuse.position+Vector3.forward,"targets did not follow authored root");
                    if(command=="zone-retained")Require(!Run.Defense.Broken && Run.Defense.ReadyAt==0 && Run.Defense.ActiveUntil==0,"round reset retained defense state");
                    break;
                case "zone-default":
                    Require(view.transform.localPosition==Vector3.zero && area.ContainsFeet(new Vector3(10,0.1f,-4)) &&
                        !area.ContainsFeet(new Vector3(10,0.1f,0)),"rehost did not recreate default authored content");break;
                case "zone-activate":if(!Run.DefenseActive)return true;break;
                case "zone-break":if(!Run.Defense.Broken)return true;break;
                case "zone-repair":if(Run.Defense.Broken || Elapsed<2.8)return true;Require(!Run.DefenseActive,"repair activated zone");break;
                case "zone-ready":if(!Run.Defense.Ready(manager.ServerTime.Time))return true;break;
                case "zone-walk-inside":case "zone-walk-old":
                    if(Elapsed<3.2)return true;
                    Require(Run.DefenseActive,"movement must be measured before expiry");
                    float moved=Vector3.Distance(zoneMovementStart,Player(0).transform.position);bool slow=command=="zone-walk-inside";
                    float monsterScale=Run.Chase.Tuning.MonsterWalk/Run.Chase.Tuning.SurvivorWalk; // The monster is faster (decision 097).
                    Require(moved>=(slow?1.6f:3.3f)*monsterScale && moved<=(slow?2.5f:4.7f)*monsterScale,"relocated monster movement="+moved);
                    Require(area.ContainsFeet(Player(0).transform.position)==slow,"movement used wrong authored region");
                    float survivor=Vector3.Distance(zoneSurvivorStart,Player(2).transform.position);
                    Require(survivor>=3.3f && survivor<=4.7f && area.ContainsFeet(Player(2).transform.position),"survivor slowed in relocated zone="+survivor);
                    Debug.Log("[BPVP-DEFENSE-BINDING] "+command+" slot="+slot+" monsterDistance="+moved);break;
            }
            Ack();return true;
        }
#endif
    }
}

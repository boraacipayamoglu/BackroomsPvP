using System;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private Transform captureThird;
        private Vector3 captureOrigin,captureVictimPosition;
        private SurvivorState captureVictimBefore;
        private CctvStationState captureStationBefore;
        private int captureFeedbackBefore;
        private bool captureMoved,captureOriginKnown;
        private RoomCaptureSet CaptureSet=>session.Rooms.Captures;
        private readonly Vector3[] captureBaseFeet=new Vector3[3];
        private Vector3 CaptureBaseline(int index)=>captureBaseFeet[index];

        private bool StepCaptureBinding()
        {
            if(!command.StartsWith("cap-",StringComparison.Ordinal))return false;
            if(Local==null || Run==null)return true;
            Local.SubmitTestInput(Vector2.zero,Run.CctvStationFacingYaw);
            if(!captureOriginKnown){captureOrigin=CaptureSet.transform.position;for(int i=0;i<3;i++)captureBaseFeet[i]=CaptureSet.Anchor(i).position;captureOriginKnown=true;}
            switch(command)
            {
                case "cap-default": case "cap-retained":
                    if(Elapsed<0.7)return true;
                    CheckCaptureDefinition(command=="cap-retained");CheckCaptureMarkers(true);Ack();return true;
                case "cap-invalid-reset":
                    if(!acted && slot==0)
                    {
                        acted=true;var third=CaptureSet.Third;var lobby=Run.Lobby;uint stamp=Run.Stamp;
                        int puzzle=Run.Terminal.PuzzleId;bool solved=Run.Terminal.IsSolved,on=Run.Panel.IsOn;
                        var lives=new SurvivorState[4];var positions=new Vector3[4];
                        for(int i=0;i<4;i++){lives[i]=Player(i).Life;positions[i]=Player(i).transform.position;}
                        try
                        {
                            CaptureSet.Third=null;
                            Require(!Run.HasCapturePositions && !Run.StartTestPvpRound(0),"invalid capture data started/reset round");
                            Require(Run.Stamp==stamp && Run.Lobby.Equals(lobby) && Run.Terminal.PuzzleId==puzzle &&
                                Run.Terminal.IsSolved==solved && Run.Panel.IsOn==on,"failed reset changed world/round");
                            for(int i=0;i<4;i++)Require(Player(i).Life.Equals(lives[i]) && Player(i).transform.position.Equals(positions[i]),"failed reset mutated player");
                        }
                        finally{CaptureSet.Third=third;}
                    }
                    if(Elapsed>0.7){Require(!Run.PvpRunning && Run.HasCapturePositions,"invalid reset recovery");Ack();}return true;
                case "cap-relocate": case "cap-default-reset":
                    if(!acted)
                    {
                        acted=true;captureMoved=command=="cap-relocate";
                        CaptureSet.transform.position=captureOrigin+(captureMoved?Vector3.back:Vector3.zero);
                        CaptureSet.name="Authored capture test";
                        for(int i=0;i<3;i++)CaptureSet.Anchor(i).name="Bound foot "+i;
                    }
                    if(Elapsed>0.7){CheckCaptureDefinition(captureMoved);CheckCaptureMarkers(true);Ack();}return true;
                case "cap-assigned":
                    Require(Run.PvpRunning,"assignment outside round");
                    for(int i=0;i<4;i++)
                    {
                        bool ok=Run.TryGetHoldingPosition(ids[i],out var feet);
                        if(i==monsterSlot)Require(!ok,"monster got a capture slot");
                        else
                        {
                            Require(CaptureAssignment.TryIndex(Run.Lobby,ids[i],out int index) && ok &&
                                feet.Equals(CaptureBaseline(index)+(captureMoved?Vector3.back:Vector3.zero)),"assigned survivor did not use authored foot");
                        }
                    }
                    Require(!Run.TryGetHoldingPosition(ulong.MaxValue,out _) && !Run.TryGetHoldingPosition(999999,out _),"unknown player fallback");
                    CheckCaptureMarkers(true);Ack();return true;
                case "cap-invalidate":
                    if(!acted)
                    {
                        acted=true;captureThird=CaptureSet.Third;captureVictimBefore=Player(1).Life;
                        captureVictimPosition=Player(1).transform.position;captureStationBefore=Run.Station;
                        captureFeedbackBefore=Local.AttackFeedbackCount;CaptureSet.Third=null;
                    }
                    if(Elapsed>0.7)
                    {
                        Require(!Run.HasCapturePositions && Run.Station.Operator==ids[1],"missing binding affected station permission");
                        CheckCaptureMarkers(false);Ack();
                    }
                    return true;
                case "cap-invalid-hit":
                    if(!acted && slot==0)
                    { acted=true;Player(0).ResetForRunOnServer(Player(1).transform.position+Run.CctvStationFront*1.5f); }
                    if(!sampled && slot==0 && Elapsed>0.9)
                    { sampled=true;Local.SendTestRawAttack(Run.CctvStationFacingYaw,0,Run.Stamp); }
                    if(Elapsed<2)return true;
                    Require(Player(1).Life.Equals(captureVictimBefore) && Vector3.Distance(Player(1).transform.position,captureVictimPosition)<0.05f &&
                        Run.Station.Equals(captureStationBefore),"invalid capture mutated life/body/lease");
                    if(slot==0)Require(Local.AttackFeedbackCount==captureFeedbackBefore+1 && Local.LastAttackResult==AttackTestResult.Miss,"invalid capture reported a hit or was not processed");
                    else Require(Local.AttackFeedbackCount==captureFeedbackBefore,"invalid capture sent victim feedback");
                    CheckCaptureMarkers(false);Ack();return true;
                case "cap-restore":
                    if(!acted){acted=true;CaptureSet.Third=captureThird;}
                    if(Elapsed>0.7)
                    { Require(Run.HasCapturePositions && Run.Station.Equals(captureStationBefore),"restoring data changed station lease");CheckCaptureMarkers(true);Ack(); }
                    return true;
                case "cap-captured": case "cap-eliminated": case "cap-default-captured":
                    if(Elapsed<0.7)return true;
                    Require(CaptureAssignment.TryIndex(Run.Lobby,ids[targetSlot],out int selectedIndex),"capture target assignment missing");
                    var expected=CaptureBaseline(selectedIndex)+(command=="cap-default-captured"?Vector3.zero:Vector3.back);
                    var player=Player(targetSlot);var delta=player.transform.position-expected;
                    Require(new Vector2(delta.x,delta.z).magnitude<0.025f && Mathf.Abs(delta.y)<0.15f,"capture did not use authored destination");
                    Require(player.Life.Condition==(command=="cap-eliminated"?SurvivorCondition.Eliminated:SurvivorCondition.Imprisoned) &&
                        player.Life.Captures==(command=="cap-eliminated"?2:1),"capture/elimination semantics changed");
                    if(command!="cap-default-captured")
                    { var former=player.transform.position-CaptureBaseline(selectedIndex);former.y=0;Require(former.magnitude>0.9f,"capture retained former position"); }
                    Require(!Run.Station.Occupied,"valid capture retained station lease");CheckCaptureMarkers(true);Ack();return true;
                case "cap-rescued":
                    Require(Player(targetSlot).Life.IsFree && Player(targetSlot).Life.Captures==1 && Player(targetSlot).IsProtected,"rescue health/count/protection changed");
                    CheckCaptureMarkers(true);Ack();return true;
                default:throw new InvalidOperationException("Unknown capture binding command "+command);
            }
        }
        private void CheckCaptureDefinition(bool moved)
        {
            Require(Run.HasCapturePositions,"capture set unavailable");
            for(int i=0;i<3;i++)Require(session.Rooms.TryGetHoldingPosition(i,out var p) &&
                p.Equals(CaptureBaseline(i)+(moved?Vector3.back:Vector3.zero)),"authored capture position lost");
        }
        private void CheckCaptureMarkers(bool visible)
        {
            var root=Run.transform.Find("Prototype holding spots");
            Require(root!=null && root.gameObject.activeSelf==visible && root.childCount==6,"capture view visibility/lifetime");
            if(!visible)return;
            for(int i=0;i<3;i++)
            {
                Require(session.Rooms.TryGetHoldingPosition(i,out var feet),"marker definition missing");
                var tile=root.Find("Holding spot "+(i+1));var label=root.Find("Holding label "+(i+1));
                Require(tile!=null && label!=null && Vector3.Distance(tile.position,feet+RoomCaptureSet.MarkerOffset)<1e-6f &&
                    Vector3.Distance(label.position,feet+RoomCaptureSet.LabelOffset)<1e-6f &&
                    Quaternion.Angle(tile.rotation,Quaternion.identity)<0.001f && Quaternion.Angle(label.rotation,Quaternion.identity)<0.001f &&
                    tile.localScale.Equals(new Vector3(1.2f,0.02f,1.2f)) && !tile.GetComponent<Collider>().enabled &&
                    label.GetComponent<TextMesh>().text=="HOLD "+(i+1),"capture tile/label model changed");
                var block=new MaterialPropertyBlock();tile.GetComponent<Renderer>().GetPropertyBlock(block);
                Require(block.GetColor("_BaseColor")==new Color(1,0.55f,0.05f),"capture tile color changed");
            }
        }
#endif
    }
}

using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private bool feedsShifted;
        private Transform feedsLastPose,feedsLastSignal;
        private Vector3[] feedPositions;
        private Quaternion[] feedRotations;
        private void ExpectedFeedPose(int index,bool shifted,out Vector3 eye,out Quaternion rotation)
        {
            eye=feedPositions[index];rotation=feedRotations[index];
            if(shifted){eye=Quaternion.Euler(0,0.25f,0)*eye+new Vector3(0,0,-0.1f);rotation=Quaternion.Euler(0,0.25f,0)*rotation;}
        }
        private bool StepCctvPoseBinding()
        {
            if(command==null || !command.StartsWith("feed-",StringComparison.Ordinal))return false;
            if(Local==null || Run==null || !Run.IsSpawned)return true;
            var set=session.Rooms.CctvCameras;Require(set!=null,"explicit authored feed set missing");
            Local.SubmitTestInput(Vector2.zero,Run.CctvStationFacingYaw);
            if(!acted)
            {
                acted=true;
                if(feedPositions==null)
                {
                    feedsLastPose=set.Feeds[9].Pose;feedsLastSignal=set.Feeds[9].Signal;
                    feedPositions=new Vector3[10];feedRotations=new Quaternion[10];
                    for(int i=0;i<10;i++){feedPositions[i]=set.Anchor(i).position;feedRotations[i]=set.Anchor(i).rotation;}
                }
                if(command=="feed-shift")
                {
                    set.transform.SetPositionAndRotation(new Vector3(0,0,-0.1f),Quaternion.Euler(0,0.25f,0));feedsShifted=true;
                    set.name="Renamed authored feeds";
                    for(int i=0;i<CctvRules.CameraCount;i++)set.Anchor(i).name="Renamed authored pose "+i;
                }
                if(command=="feed-restore-default")
                {set.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);feedsShifted=false;}
                if(command=="feed-invalid" || command=="feed-spectator-invalid")set.Feeds[9].Pose=null;
                if(command=="feed-invalid-signal")set.Feeds[9].Signal=null;
                if(command=="feed-restore"){set.Feeds[9].Pose=feedsLastPose;set.Feeds[9].Signal=feedsLastSignal;}
                if(command.StartsWith("feed-camera",StringComparison.Ordinal) && slot==stationOwner)
                {
                    expectedCamera=int.Parse(command.Substring("feed-camera".Length))-1;
                    Require(Local.SelectCctvCamera(expectedCamera),"owner authored camera selection");
                }
            }
            if(Elapsed<0.9)return true;
            if(command=="feed-invalid" || command=="feed-spectator-invalid" || command=="feed-invalid-signal")
            {
                for(int i=0;i<CctvRules.CameraCount;i++)Require(!Run.TryGetCctvPose(i,out var p,out var q) && p==Vector3.zero && q==Quaternion.identity,"invalid set exposed fallback pose");
                Require(!Run.CctvReady && !Local.SelectCctvCamera(0) && !Local.TryTriggerCctvWarning(),"invalid set left remote controls available");
                if(Run.Station.Occupied)return true;
                Require(Run.RemoteViewPrivacyReady,"camera pose failure affected the independent privacy preparation");
                View(false); // First-person spectating remains masked/muted and independent of fixed feeds.
                Ack();return true;
            }
            Require(Run.CctvReady,"restored valid set not ready");
            for(int i=0;i<CctvRules.CameraCount;i++)
            {
                ExpectedFeedPose(i,feedsShifted,out var expected,out var orientation);
                Require(Run.TryGetCctvPose(i,out var p,out var q) && Vector3.Distance(p,expected)<0.001f &&
                    Quaternion.Angle(q,orientation)<0.1f,"default/transformed/renamed authored pose "+i);
            }
            if(command=="feed-default")Require(!feedsShifted,"default fixture placement");
            if(command=="feed-retained")Require(feedsShifted,"round/rejoin/rehost discarded authored placement");
            if(Local.CctvAllowed)
            {
                View(true);ExpectedFeedPose(expectedCamera,feedsShifted,out var p,out var q);
                Require(Vector3.Distance(Local.LocalCamera.transform.position,p)<0.01f &&
                    Quaternion.Angle(Local.LocalCamera.transform.rotation,q)<0.1f,"actual station view ignored authored pose");
                if(command.StartsWith("feed-camera",StringComparison.Ordinal) && slot==stationOwner && !sampled)
                {
                    sampled=true;
                    GetComponent<CctvSmokeProbe>().CaptureStationEvidence(Local,expectedCamera,
                        Path.Combine(folder,feedsShifted?"CCTV-Authored":"CCTV-Default"));
                }
            }
            else View(false);
            Ack();return true;
        }
#endif
    }
}

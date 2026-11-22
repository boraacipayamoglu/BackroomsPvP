using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class FloorCommunicationChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Floor Communication Definition Checks")]
        public static void Run()
        {
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("Floor communication: "+label);}
            var prototype=FloorCommunicationDefinition.ThreeRoomPrototype;
            Check(prototype.RoomCount==3 && prototype.RadioLinkCount==2 && prototype.AcousticAreaCount==3 && prototype.AcousticRegionCount==3,"current definition shape");
            for(int room=-3;room<=6;room++)
            {
                bool valid=room>=1 && room<=3;
                Check(prototype.ContainsRoom(room)==valid,"default room membership");
                Check(prototype.TryGetSingleAcousticArea(room,out int area)==valid && area==(valid?room:-1) &&
                    RoomLayout.AreaForRoom(room)==area,"default acoustic mapping and unassigned sentinel");
                for(int other=-3;other<=6;other++)
                {
                    Check(prototype.HasRadioLink(room,other)==(valid && other>=1 && other<=3 && Math.Abs(room-other)==1),"exact default direct-edge matrix");
                    Check(prototype.ContainsRegion(room,other)==(valid && other==room),"exact default room/area membership");
                }
            }
            foreach(int invalid in new[]{int.MinValue,int.MaxValue,0,255})
                Check(!prototype.ContainsRoom(invalid) && !prototype.HasRadioLink(invalid,1) && !prototype.ContainsRegion(1,invalid) &&
                    !prototype.TryGetSingleAcousticArea(invalid,out int area) && area==-1,"unknown IDs fail closed");
            var rooms=new[]{10,42,3,80};
            var regions=new[]{new FloorAcousticRegion(10,7),new FloorAcousticRegion(10,9),new FloorAcousticRegion(42,7),new FloorAcousticRegion(3,9),new FloorAcousticRegion(80,0)};
            var links=new[]{new FloorRadioLink(10,42),new FloorRadioLink(42,3)};
            Check(FloorCommunicationDefinition.TryCreate(rooms,regions,links,out var custom,out string error) && error=="","sparse nonnumeric topology");
            Check(custom.RoomCount==4 && custom.RadioLinkCount==2 && custom.HasRadioLink(10,42) && custom.HasRadioLink(42,10),"bidirectional direct edge independent of ID distance");
            Check(!custom.HasRadioLink(10,3) && !custom.HasRadioLink(80,3) && !custom.HasRadioLink(10,10),"no automatic relay, implicit edges or same-room radio");
            Check(custom.ContainsRegion(10,7) && custom.ContainsRegion(10,9) && !custom.TryGetSingleAcousticArea(10,out int ambiguous) && ambiguous==-1,
                "partitioned room retains its ID and never chooses an arbitrary area");
            Check(custom.ContainsRegion(42,7) && custom.AcousticAreaCount==3 && custom.AcousticRegionCount==5,"area may span multiple rooms");
            Check(custom.TryGetSingleAcousticArea(80,out int zero) && zero==0,"area zero valid, distinct from unknown");
            bool validBase = FloorContentIdentity.TryCreate("room-greybox","base",out var baseContent);
            bool validAlternate = FloorContentIdentity.TryCreate("room-greybox","alternate",out var alternateContent);
            Check(validBase && validAlternate,"valid floor identity fixtures");
            Check(FloorCommunicationDefinition.TryCreate(new[]{80,3,42,10},
                new[]{regions[4],regions[3],regions[2],regions[1],regions[0]},
                new[]{new FloorRadioLink(3,42),new FloorRadioLink(42,10)},out var reordered,out _),
                "equivalent graph fixture");
            ulong topology = custom.FloorVoiceId(baseContent,1);
            Check(topology != 0 && topology == reordered.FloorVoiceId(baseContent,1),"semantic topology independent of order and undirected edge direction");
            Check(topology != custom.FloorVoiceId(baseContent,2) && topology != custom.FloorVoiceId(alternateContent,1),
                "floor ordinal and authored layout each fence voice");
            Check(FloorCommunicationDefinition.TryCreate(rooms,regions,new[]{new FloorRadioLink(10,42),new FloorRadioLink(80,80)},
                out var changedLinks,out _) && topology != changedLinks.FloorVoiceId(baseContent,1),"changed radio permission with identical labels fences voice");
            Check(FloorCommunicationDefinition.TryCreate(rooms,new[]{regions[0],regions[1],regions[3],regions[4],new FloorAcousticRegion(42,9)},links,
                out var changedAreas,out _) && topology != changedAreas.FloorVoiceId(baseContent,1),"changed acoustic membership with identical labels fences voice");
            ulong singleRound = custom.FloorVoiceId(baseContent,0); // Floor zero is the one-floor PvP mode.
            Check(topology != prototype.FloorVoiceId(baseContent,1) && singleRound != 0 && singleRound != topology &&
                custom.FloorVoiceId(null,1)==0 && custom.FloorVoiceId(baseContent,-1)==0,
                "different room count, single-round mode, and unavailable floor topology");
            rooms[0]=1;regions[0]=new FloorAcousticRegion(1,1);links[0]=new FloorRadioLink(1,3);
            Check(custom.ContainsRoom(10) && !custom.ContainsRoom(1) && custom.ContainsRegion(10,7) &&
                custom.HasRadioLink(10,42) && !custom.HasRadioLink(1,3) && topology == custom.FloorVoiceId(baseContent,1),
                "snapshot and its topology ID do not retain mutable input arrays");
            var emptyRegions=Array.Empty<FloorAcousticRegion>();var emptyLinks=Array.Empty<FloorRadioLink>();
            Check(FloorCommunicationDefinition.TryCreate(new[]{254},new[]{new FloorAcousticRegion(254,254)},emptyLinks,out var single,out _) &&
                single.RoomCount==1 && single.RadioLinkCount==0 && !single.HasRadioLink(254,254),"single room and explicit no-radio floor");
            Check(FloorCommunicationDefinition.TryCreate(new[]{1,2},emptyRegions,new[]{new FloorRadioLink(1,2)},out var radioOnly,out _) &&
                radioOnly.AcousticAreaCount==0 && !radioOnly.TryGetSingleAcousticArea(1,out _) && radioOnly.HasRadioLink(1,2),"room/radio identity independent of proximity coverage");
            var full=new int[254];var fullRegions=new FloorAcousticRegion[254];var chain=new FloorRadioLink[253];
            for(int i=0;i<full.Length;i++){full[i]=i+1;fullRegions[i]=new FloorAcousticRegion(i+1,i);if(i>0)chain[i-1]=new FloorRadioLink(i,i+1);}
            Check(FloorCommunicationDefinition.TryCreate(full,fullRegions,chain,out var maximum,out _) && maximum.RoomCount==254 &&
                maximum.RadioLinkCount==253 && maximum.HasRadioLink(253,254) && !maximum.HasRadioLink(1,254),"bounded maximum current wire IDs");
            void Reject(int[] nodes,FloorAcousticRegion[] areas,FloorRadioLink[] edges,string label)
            { Check(!FloorCommunicationDefinition.TryCreate(nodes,areas,edges,out var invalid,out string why) && invalid==null && !string.IsNullOrEmpty(why),label); }
            var one=new[]{1};
            Reject(null,emptyRegions,emptyLinks,"missing nodes");Reject(Array.Empty<int>(),emptyRegions,emptyLinks,"empty playable floor");
            Reject(new int[255],emptyRegions,emptyLinks,"room count bound");Reject(one,null,emptyLinks,"missing explicit regions");
            Reject(one,new FloorAcousticRegion[64771],emptyLinks,"region count bound");Reject(one,emptyRegions,null,"missing explicit edges");
            Reject(one,emptyRegions,new FloorRadioLink[FloorCommunicationDefinition.MaximumRadioLinks+1],"edge count bound");
            foreach(int bad in new[]{0,255,-1})Reject(new[]{bad},emptyRegions,emptyLinks,"invalid room ID");
            foreach(int bad in new[]{-1,255})Reject(one,new[]{new FloorAcousticRegion(1,bad)},emptyLinks,"invalid area sentinel/range");
            Reject(new[]{1,1},emptyRegions,emptyLinks,"duplicate room ID");
            Reject(one,new[]{new FloorAcousticRegion(2,1)},emptyLinks,"unknown acoustic room");
            Reject(one,new[]{new FloorAcousticRegion(1,1),new FloorAcousticRegion(1,1)},emptyLinks,"duplicate acoustic membership");
            Check(FloorCommunicationDefinition.TryCreate(one,emptyRegions,new[]{new FloorRadioLink(1,1)},out var self,out _) && self.HasRadioLink(1,1),"explicit self edge");
            Reject(one,emptyRegions,new[]{new FloorRadioLink(1,1),new FloorRadioLink(1,1)},"duplicate self edge");Reject(one,emptyRegions,new[]{new FloorRadioLink(1,2)},"unknown endpoint");
            var pair=new[]{1,2};
            Reject(pair,emptyRegions,new[]{new FloorRadioLink(1,2),new FloorRadioLink(1,2)},"duplicate edge");
            Reject(pair,emptyRegions,new[]{new FloorRadioLink(1,2),new FloorRadioLink(2,1)},"reversed duplicate");
            foreach(var role in new[]{VoiceRole.Unknown,VoiceRole.Survivor,VoiceRole.Monster})
                foreach(var life in new[]{VoiceLifeState.Unknown,VoiceLifeState.Free,VoiceLifeState.Imprisoned,VoiceLifeState.Eliminated})
                    for(int source=0;source<=4;source++)for(int target=0;target<=4;target++)
                    {
                        var sender=new VoiceParticipant(1,role,life,source,1,Vector3.zero);
                        var recipient=new VoiceParticipant(2,VoiceRole.Survivor,VoiceLifeState.Free,target,1,Vector3.one);
                        bool expected=role==VoiceRole.Survivor && (life==VoiceLifeState.Free || life==VoiceLifeState.Imprisoned) &&
                            source>=1 && source<=3 && target>=1 && target<=3 && Math.Abs(source-target)==1;
                        Check(VoiceRoutingPolicy.CanReceive(sender,recipient,VoiceChannel.Radio)==expected,"live public routing default differential");
                    }
            Debug.Log("[BPVP-FLOOR-COMM-CHECKS] PASS checks="+checks+"; immutable variable rooms, independent acoustic membership/direct links and exact current routing.");
        }
    }
}

using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class SameSectorRadioChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Same Sector Radio Checks")]
        public static void Run()
        {
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("Same-sector radio: "+label);}
            var asset=AssetDatabase.LoadAssetAtPath<FloorCommunicationAsset>(FloorCommunicationAssets.AssetPath);
            Check(asset!=null && asset.TryGetPrototypeDefinition(out _),"saved current floor definition");
            asset.TryGetPrototypeDefinition(out var definition);
            Check(definition.RadioLinkCount==3,"three explicit within-sector links");
            var context=new VoiceContext(1,VoiceScope.Round,2,91);
            Check(context.IsUsable,"valid even-generation round context");
            var roles=new[]{VoiceRole.Unknown,VoiceRole.Survivor,VoiceRole.Monster};
            var lives=new[]{VoiceLifeState.Unknown,VoiceLifeState.Free,VoiceLifeState.Imprisoned,VoiceLifeState.Eliminated};
            foreach(var sourceRole in roles)foreach(var targetRole in roles)
            foreach(var sourceLife in lives)foreach(var targetLife in lives)
            for(int source=0;source<=4;source++)for(int target=0;target<=4;target++)
            {
                var speaker=new VoiceParticipant(1,sourceRole,sourceLife,source,source,Vector3.zero);
                var listener=new VoiceParticipant(2,targetRole,targetLife,target,target,new Vector3(0,0,80));
                bool expected=source>=1 && source<=3 && source==target && sourceRole==VoiceRole.Survivor && targetRole==VoiceRole.Survivor &&
                    (sourceLife==VoiceLifeState.Free || sourceLife==VoiceLifeState.Imprisoned) &&
                    (targetLife==VoiceLifeState.Free || targetLife==VoiceLifeState.Imprisoned);
                Check(VoiceCommunicationPolicy.CanReceive(context,speaker,listener,VoiceChannel.Radio,definition)==expected,
                    "independent role/life/sector matrix at long distance");
            }
            for(int sector=1;sector<=3;sector++)
            {
                var a=new VoiceParticipant(1,VoiceRole.Survivor,VoiceLifeState.Free,sector,sector,Vector3.zero);
                var b=new VoiceParticipant(2,VoiceRole.Survivor,VoiceLifeState.Imprisoned,sector,sector,Vector3.forward*40);
                Check(VoiceRoutingPolicy.CanReceive(a,b,VoiceChannel.Radio,definition) && !VoiceRoutingPolicy.CanReceive(a,b,VoiceChannel.Proximity,definition),"radio independent of eight-metre proximity range");
                Check(!VoiceRoutingPolicy.CanReceive(a,a,VoiceChannel.Radio,definition),"no self echo");
                Check(!VoiceCommunicationPolicy.CanReceive(context,a,b,VoiceChannel.Radio,null),"no floor-data fallback");
                Check(VoiceCommunicationPolicy.CanReceive(new VoiceContext(1,VoiceScope.Party,2),a,b,VoiceChannel.Party,null),"lobby/results voice independent of floor links");
                Check(!FloorCommunicationDefinition.ThreeRoomPrototype.HasRadioLink(sector,sector),"legacy arena does not gain implicit links");
            }
            Check(FloorCommunicationDefinition.ThreeRoomPrototype.HasRadioLink(1,2) && FloorCommunicationDefinition.ThreeRoomPrototype.HasRadioLink(2,3) &&
                !FloorCommunicationDefinition.ThreeRoomPrototype.HasRadioLink(1,3),"legacy arena chain unchanged");
            // Inclusive upper bound: all undirected room pairs, including explicitly authored self-links.
            var nodes=new int[254];var regions=Array.Empty<FloorAcousticRegion>();
            var links=new FloorRadioLink[32385];int index=0;
            for(int i=1;i<=254;i++){nodes[i-1]=i;for(int j=i;j<=254;j++)links[index++]=new FloorRadioLink(i,j);}
            Check(index==FloorCommunicationDefinition.MaximumRadioLinks && FloorCommunicationDefinition.TryCreate(nodes,regions,links,out var all,out _) &&
                all.RadioLinkCount==32385 && all.HasRadioLink(254,254) && all.HasRadioLink(1,254),"complete bounded graph with self-links");
            Check(!FloorCommunicationDefinition.TryCreate(new[]{1},regions,new[]{new FloorRadioLink(0,0)},out _,out _),"unknown self-link denied");
            Debug.Log("[BPVP-SECTOR-RADIO-CHECKS] PASS checks="+checks+"; saved same-sector-only policy, role/life/distance matrix, legacy arena and inclusive graph capacity.");
        }
    }
}

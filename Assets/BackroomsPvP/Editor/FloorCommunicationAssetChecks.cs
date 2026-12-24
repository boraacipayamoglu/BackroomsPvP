using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class FloorCommunicationAssetChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Floor Communication Asset Checks")]
        public static void Run()
        {
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("Communication asset: "+label);}
            string relative="Temp/comm-asset-path-check-"+Guid.NewGuid().ToString("N")+".asset";
            string occupied=Path.Combine(LocalPvpClients.Root,relative);
            Directory.CreateDirectory(Path.GetDirectoryName(occupied));
            try
            {
                File.WriteAllText(occupied,"existing unreadable authoring data");
                Check(!FloorCommunicationAssets.CanCreateAtPath(relative),"an unimported existing file cannot be replaced");
                Check(File.ReadAllText(occupied)=="existing unreadable authoring data","occupied-file inspection preserves its bytes");
                Check(!FloorCommunicationAssets.CanCreateAtPath("Temp"),"an existing directory cannot be replaced");
            }
            finally { if(File.Exists(occupied))File.Delete(occupied); }
            var asset=ScriptableObject.CreateInstance<FloorCommunicationAsset>();
            var root=new GameObject("Communication binding checks");
            try
            {
                var rooms=root.AddComponent<RoomLayout>();
                var child=new GameObject("Independent spatial frame");child.transform.SetParent(root.transform,false);
                var bounds=child.AddComponent<RoomVoiceBounds>();bounds.LocalMin=new Vector3(-15,-1,-5);bounds.LocalMax=new Vector3(15,4,5);
                bounds.FirstBoundary=-5;bounds.SecondBoundary=5;rooms.VoiceBounds=bounds;
                Check(!rooms.HasValidCommunication && !rooms.TryGetVoiceProfile(Vector3.zero,out int room,out int area) && room==0 && area==-1,"missing reference denies without a default fallback");
                Check(!asset.TryGetDefinition(out _,out string error) && !string.IsNullOrEmpty(error),"blank authored data invalid");
                rooms.Communication=asset;Check(!rooms.HasValidCommunication,"invalid bound asset denied");
                JsonUtility.FromJsonOverwrite(FloorCommunicationAssets.DefaultJson,asset);asset.OnAfterDeserialize();
                Check(asset.TryGetDefinition(out var original,out error) && error=="" && rooms.HasValidCommunication,"current authored definition accepted");
                bool stable=true;for(int i=0;i<100;i++)stable &= asset.TryGetDefinition(out var cached,out _) && ReferenceEquals(original,cached);
                Check(stable,"unchanged reads reuse immutable snapshot");
                foreach(float x in new[]{-15.001f,-15,-5.001f,-5,4.999f,5,15,15.001f})
                {
                    var point=new Vector3(x,0,0);int expected=RoomLayout.RoomAt(point);
                    Check(rooms.TryGetVoiceProfile(point,out room,out area) && room==expected && area==RoomLayout.AreaForRoom(expected),"default combined spatial profile");
                }
                Check(rooms.TryGetVoiceProfile(new Vector3(0,0,6),out room,out area) && room==0 && area==-1,"outside remains unknown");
                bounds.enabled=false;Check(!rooms.TryGetVoiceProfile(Vector3.zero,out room,out area) && room==0 && area==-1,"invalid spatial data denies despite valid topology");bounds.enabled=true;
                rooms.enabled=false;Check(!rooms.HasValidCommunication && !rooms.TryGetVoiceProfile(Vector3.zero,out _,out _),"disabled owner denied");rooms.enabled=true;
                root.SetActive(false);Check(!rooms.HasValidCommunication,"inactive owner denied");root.SetActive(true);
                var serialized=new SerializedObject(asset);serialized.FindProperty("roomIds").GetArrayElementAtIndex(0).intValue=3;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Check(!asset.TryGetDefinition(out _,out error) && !string.IsNullOrEmpty(error) && !rooms.HasValidCommunication,"Inspector edits invalidate cached valid data");
                Check(original.ContainsRoom(1) && original.HasRadioLink(1,1),"previous copied snapshot unaffected by author edit");
                serialized.Update();serialized.FindProperty("roomIds").GetArrayElementAtIndex(0).intValue=1;serialized.ApplyModifiedPropertiesWithoutUndo();
                Check(asset.TryGetDefinition(out var repaired,out _) && !ReferenceEquals(original,repaired) && rooms.HasValidCommunication,"Inspector repair builds a fresh valid snapshot");
                string roundTrip=JsonUtility.ToJson(asset);var copy=ScriptableObject.CreateInstance<FloorCommunicationAsset>();
                try
                {
                    JsonUtility.FromJsonOverwrite(roundTrip,copy);copy.OnAfterDeserialize();
                    Check(copy.TryGetPrototypeDefinition(out var copied) && !ReferenceEquals(repaired,copied) && copied.HasRadioLink(2,2),"serialized round trip independently rebuilds runtime copy");
                }
                finally { UnityEngine.Object.DestroyImmediate(copy); }
                foreach(string json in new[]{
                    "{\"roomIds\":[1,2,3],\"acousticRegions\":[{\"room\":1,\"area\":1},{\"room\":2,\"area\":2},{\"room\":3,\"area\":3}],\"radioLinks\":[{\"first\":1,\"second\":2},{\"first\":2,\"second\":3}]}",
                    "{\"roomIds\":[1,2,3],\"acousticRegions\":[{\"room\":1,\"area\":1},{\"room\":2,\"area\":2},{\"room\":3,\"area\":3}],\"radioLinks\":[]}",
                    "{\"roomIds\":[10,42],\"acousticRegions\":[{\"room\":10,\"area\":7},{\"room\":10,\"area\":9},{\"room\":42,\"area\":7}],\"radioLinks\":[{\"first\":10,\"second\":42}]}",
                    "{\"roomIds\":[1,2,3],\"acousticRegions\":[],\"radioLinks\":[{\"first\":1,\"second\":2},{\"first\":2,\"second\":3}]}"})
                {
                    JsonUtility.FromJsonOverwrite(json,asset);asset.OnAfterDeserialize();
                    Check(asset.TryGetDefinition(out _,out _) && !asset.TryGetPrototypeDefinition(out var denied) && denied==null,"other valid graphs remain authoring data, not partial live support");
                    Check(!rooms.TryGetVoiceProfile(Vector3.zero,out room,out area) && room==0 && area==-1,"unsupported topology denies spatial profile");
                }
                JsonUtility.FromJsonOverwrite("{\"roomIds\":[3,1,2],\"acousticRegions\":[{\"room\":2,\"area\":2},{\"room\":3,\"area\":3},{\"room\":1,\"area\":1}],\"radioLinks\":[{\"first\":3,\"second\":3},{\"first\":1,\"second\":1},{\"first\":2,\"second\":2}]}",asset);asset.OnAfterDeserialize();
                Check(rooms.HasValidCommunication,"current shape uses semantics rather than array order or edge direction");
                var sender=new VoiceParticipant(1,VoiceRole.Survivor,VoiceLifeState.Free,1,1,Vector3.zero);
                var recipient=new VoiceParticipant(2,VoiceRole.Survivor,VoiceLifeState.Free,2,1,Vector3.one);
                var round=new VoiceContext(1,VoiceScope.Round,2,91);var party=new VoiceContext(1,VoiceScope.Party,2);
                Check(round.IsUsable && party.IsUsable,"policy fixtures use valid gameplay generations");
                foreach(var channel in new[]{VoiceChannel.Proximity,VoiceChannel.Radio})
                {
                    Check(!VoiceRoutingPolicy.CanReceive(sender,recipient,channel,(FloorCommunicationDefinition)null),"missing explicit topology cannot fall back");
                    Check(!VoiceCommunicationPolicy.CanReceive(round,sender,recipient,channel,null),"round context denies missing topology");
                }
                Check(VoiceCommunicationPolicy.CanReceive(party,sender,recipient,VoiceChannel.Party,null),"shared lobby/results voice independent of invalid floor authoring");
                JsonUtility.FromJsonOverwrite("{\"roomIds\":[1,3],\"acousticRegions\":[],\"radioLinks\":[{\"first\":1,\"second\":3}]}",asset);asset.OnAfterDeserialize();
                Check(asset.TryGetDefinition(out var custom,out _),"custom policy test data valid");
                var remote=new VoiceParticipant(2,VoiceRole.Survivor,VoiceLifeState.Free,3,3,Vector3.one);
                Check(VoiceRoutingPolicy.CanReceive(sender,remote,VoiceChannel.Radio,custom) && !VoiceRoutingPolicy.CanReceive(sender,remote,VoiceChannel.Radio),"explicit routing consumes supplied graph without replacing legacy adapter");
                const string fourSectorJson = "{\"roomIds\":[1,2,3,4],\"acousticRegions\":[{\"room\":1,\"area\":1},{\"room\":2,\"area\":2}," +
                    "{\"room\":3,\"area\":3},{\"room\":4,\"area\":4}],\"radioLinks\":[{\"first\":1,\"second\":1},{\"first\":2,\"second\":2}," +
                    "{\"first\":3,\"second\":3},{\"first\":4,\"second\":4}]}";
                JsonUtility.FromJsonOverwrite(fourSectorJson, asset);
                asset.OnAfterDeserialize();
                Check(asset.TryGetDefinition(out var fourSectors, out _) && fourSectors.RoomCount == 4,
                    "four-sector candidate is valid authored data");
                var regions = new RoomVoiceBounds.Region[4];
                for (int i = 0; i < regions.Length; i++)
                    regions[i] = new RoomVoiceBounds.Region(i + 1, i + 1,
                        new Vector3(-16 + 8 * i, -1, -5), new Vector3(-8 + 8 * i, 4, 5));
                bounds.ConfigureRegions(regions);
                for (int i = 0; i < regions.Length; i++)
                {
                    var point = (regions[i].Min + regions[i].Max) * 0.5f;
                    Check(rooms.TryGetVoiceRoom(point, out int sector) && sector == i + 1 &&
                        fourSectors.AcceptsSpatialProfile(sector, sector), "authored candidate sector resolves independently of live admission");
                    for (int other = 1; other <= 4; other++)
                        Check(fourSectors.HasRadioLink(sector, other) == (sector == other), "candidate radio fixture keeps direct same-sector links");
                }
                Check(!rooms.HasValidCommunication && !rooms.TryGetVoiceProfile(new Vector3(12, 0, 0), out room, out area) &&
                    room == 0 && area == -1, "four-sector candidate remains gated from the current room protocol");
                // The new Floor 1 has no radio (decision 135): three sectors with an area each and no link at all. Each floor
                // accepts only its own shape.
                var threeRegions=new[]{regions[0],regions[1],regions[2]};
                var newFloorChild=new GameObject("New floor's spatial frame");newFloorChild.transform.SetParent(root.transform,false);
                var newFloorBounds=newFloorChild.AddComponent<RoomVoiceBounds>();newFloorBounds.ConfigureRegions(threeRegions);
                bounds.ConfigureRegions(threeRegions);
                rooms.NewFloorCommunication=asset;rooms.NewFloorVoiceBounds=newFloorBounds;
                const string areas="{\"roomIds\":[1,2,3],\"acousticRegions\":[{\"room\":1,\"area\":1},{\"room\":2,\"area\":2},{\"room\":3,\"area\":3}],\"radioLinks\":[";
                foreach(var (json,radio,silent,label) in new[]{
                    (FloorCommunicationAssets.DefaultJson,true,false,"three sectors with a radio each"),
                    (areas+"]}",false,true,"three sectors without a radio"),
                    (areas+"{\"first\":1,\"second\":1}]}",false,false,"a radio in one sector only"),
                    (areas+"{\"first\":1,\"second\":2}]}",false,false,"a radio between two sectors"),
                    ("{\"roomIds\":[1,2,3],\"acousticRegions\":[{\"room\":1,\"area\":1},{\"room\":2,\"area\":2}],\"radioLinks\":[]}",false,false,"a sector without an area"),
                    ("{\"roomIds\":[1,2,3,4],\"acousticRegions\":[{\"room\":1,\"area\":1},{\"room\":2,\"area\":2},{\"room\":3,\"area\":3},{\"room\":4,\"area\":4}],\"radioLinks\":[]}",false,false,"four sectors without a radio")})
                {
                    JsonUtility.FromJsonOverwrite(json,asset);asset.OnAfterDeserialize();
                    Check(asset.TryGetDefinition(out _,out _),label+": valid authored data");
                    Check(asset.TryGetPrototypeDefinition(out var withRadio)==radio && withRadio!=null==radio,label+": today's three sectors");
                    Check(asset.TryGetNoRadioDefinition(3,out var withoutRadio)==silent && withoutRadio!=null==silent,label+": the shape without a radio");
                    Check(rooms.TryGetCommunication(FloorLayouts.Base,out _)==radio,label+": today's Floor 1");
                    Check(rooms.TryGetCommunication(FloorLayouts.NewFloorOne,out var newFloor)==silent && newFloor!=null==silent,label+": the new Floor 1");
                }
                JsonUtility.FromJsonOverwrite(FloorCommunicationAssets.DefaultJson,asset);asset.OnAfterDeserialize();
                UnityEngine.Object.DestroyImmediate(asset);asset=null;
                Check(!rooms.HasValidCommunication && !rooms.TryGetVoiceProfile(Vector3.zero,out room,out area) && room==0 && area==-1,"destroyed reference denied");
            }
            finally { if(asset!=null)UnityEngine.Object.DestroyImmediate(asset);UnityEngine.Object.DestroyImmediate(root); }
            Debug.Log("[BPVP-COMM-ASSET-CHECKS] PASS checks="+checks+"; serialized/cache/immutable-copy boundaries, required owner and strict current spatial/wire capability.");
        }
    }
}

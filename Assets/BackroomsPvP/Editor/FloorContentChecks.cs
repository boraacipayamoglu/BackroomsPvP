using System;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class FloorContentChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Floor Content Checks")]
        public static void Run()
        {
            int count=0;void Check(bool ok,string reason){count++;if(!ok)throw new InvalidOperationException("Floor content: "+reason);}
            foreach(string floor in new[]{"room-greybox","floor-2","archive_01","a",new string('f',32)})
            foreach(string layout in new[]{"base","west-loop","layout_03","2",new string('v',24)})
            {
                Check(FloorContentIdentity.TryCreate(floor,layout,out var value),"valid bounded pair");
                string expected=layout=="base"?floor:floor+"/"+layout;
                Check(value.FloorId==floor && value.LayoutId==layout && value.ResultTag==expected,"canonical identity/tag");
                Check(Encoding.UTF8.GetByteCount(value.ResultTag)<=57 && new FixedString64Bytes(value.ResultTag).ToString()==expected,"actual fixed-string capacity/round trip");
                Check(FloorContentIdentity.TryParseResultTag(expected,out var parsed) && parsed.FloorId==floor && parsed.LayoutId==layout,"canonical parse round trip");
            }
            foreach(string invalid in new[]{null,""," ","A"," a","a ","a/b","a\\b","a:b","a.b","-a","a-","_a","a_","a\n","a\0","föl","a😀",new string('a',33)})
                Check(!FloorContentIdentity.TryCreate(invalid,"base",out var denied) && denied==null,"invalid floor ID");
            foreach(string invalid in new[]{null,""," ","Base","/","a/b","a\\b","a:b","-a","a_","é",new string('v',25)})
                Check(!FloorContentIdentity.TryCreate("floor",invalid,out var denied) && denied==null,"invalid layout ID");
            foreach(string invalid in new[]{null,"","floor/","/variant","floor/base","floor/a/b","floor//a","Floor","floor/VARIANT",new string('x',58)})
                Check(!FloorContentIdentity.TryParseResultTag(invalid,out var denied) && denied==null,"malformed/noncanonical result tag");
            FloorContentIdentity.TryCreate("room-greybox","base",out var original);
            Check(original.ResultTag=="room-greybox","legacy result tag byte-compatible");
            var lobby=PvpLobbyState.Empty;lobby.Player0=1;lobby.Player1=2;lobby.Player2=3;lobby.Player3=4;lobby.TryStart(2,out var running);
            Check(RoundResult.TryCreate(running,4,PvpStopReason.HostEnded,ulong.MaxValue,0,LanSession.RoomProtocol,original.ResultTag,out var result) &&
                result.Content.Equals(new FixedString64Bytes("room-greybox")),"existing result payload consumes canonical tag unchanged");
            using(var writer=new FastBufferWriter(512,Allocator.Temp))
            {
                writer.WriteNetworkSerializable(result);using var reader=new FastBufferReader(writer,Allocator.Temp);
                reader.ReadNetworkSerializable(out RoundResult received);Check(received.Equals(result),"existing result wire layout round trip");
            }
            var asset=ScriptableObject.CreateInstance<FloorContentAsset>();var root=new GameObject("Temporary content owner");
            try
            {
                var rooms=root.AddComponent<RoomLayout>();
                Check(!rooms.TryGetContentIdentity(out _),"missing binding has no implicit default");rooms.Content=asset;
                Check(!asset.TryGetIdentity(out _) && !rooms.TryGetContentIdentity(out _),"empty asset denied");
                JsonUtility.FromJsonOverwrite(FloorContentAssets.DefaultJson,asset);asset.OnAfterDeserialize();
                Check(asset.TryGetIdentity(out var first) && rooms.TryGetContentIdentity(out var current) && ReferenceEquals(first,current),"current scene capability and immutable cached copy");
                Check(asset.TryGetIdentity(out var cached) && ReferenceEquals(first,cached),"unchanged asset reuses immutable snapshot");
                asset.name="Renamed display asset";Check(rooms.TryGetContentIdentity(out current) && ReferenceEquals(first,current),"display name is not identity");
                JsonUtility.FromJsonOverwrite("{\"floorId\":\"other-floor\",\"layoutId\":\"west\"}",asset);asset.OnAfterDeserialize();
                Check(asset.TryGetIdentity(out var other) && other.ResultTag=="other-floor/west" && !ReferenceEquals(first,other),"new valid generic definition");
                Check(!rooms.TryGetContentIdentity(out _) && first.ResultTag=="room-greybox" && first.FloorId=="room-greybox" && first.LayoutId=="base","unsupported live data denied; previous snapshot unchanged");
                JsonUtility.FromJsonOverwrite("{\"floorId\":\"room-greybox\",\"layoutId\":\"other\"}",asset);asset.OnAfterDeserialize();
                Check(asset.TryGetIdentity(out _) && !rooms.TryGetContentIdentity(out _),"unimplemented layout cannot partly run");
                JsonUtility.FromJsonOverwrite("{\"floorId\":\"BAD\",\"layoutId\":\"base\"}",asset);asset.OnAfterDeserialize();
                Check(!asset.TryGetIdentity(out _) && !rooms.TryGetContentIdentity(out _) && first.ResultTag=="room-greybox","invalid edit denies new reads without mutating snapshot");
                JsonUtility.FromJsonOverwrite(FloorContentAssets.DefaultJson,asset);asset.OnAfterDeserialize();
                Check(rooms.TryGetContentIdentity(out _),"restored binding");rooms.enabled=false;
                Check(!rooms.TryGetContentIdentity(out _),"disabled owner");rooms.enabled=true;rooms.Content=null;
                Check(!rooms.TryGetContentIdentity(out _),"removed reference denied");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(asset);}
            var saved=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            Check(saved!=null && saved.Content!=null && EditorUtility.IsPersistent(saved.Content) && saved.TryGetContentIdentity(out var identity) &&
                identity.FloorId=="room-greybox" && identity.LayoutId=="base" && identity.ResultTag=="room-greybox","saved explicit current identity");
            Debug.Log("[BPVP-CONTENT-CHECKS] PASS checks="+count+"; bounded canonical floor/layout IDs, immutable asset cache, current-only capability and unchanged result wire tag.");
        }
    }
}

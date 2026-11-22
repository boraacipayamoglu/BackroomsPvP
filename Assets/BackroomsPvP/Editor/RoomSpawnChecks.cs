using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class RoomSpawnChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Spawn Binding Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string name) { checks++; if (!value) throw new InvalidOperationException("Spawn binding: " + name); }
            var root = new GameObject("Temporary spawn binding checks");
            var outside = new GameObject("Temporary outside anchor");
            var communication=ScriptableObject.CreateInstance<FloorCommunicationAsset>();
            var content=ScriptableObject.CreateInstance<FloorContentAsset>();
            JsonUtility.FromJsonOverwrite(FloorContentAssets.DefaultJson,content);content.OnAfterDeserialize();
            try
            {
                var rooms = root.AddComponent<RoomLayout>();rooms.Content=content;
                var child = new GameObject("Spawn set"); child.transform.SetParent(root.transform, false);
                var set = child.AddComponent<RoomSpawnSet>(); rooms.Spawns = set;
                var anchors = new Transform[4];
                for (int i = 0; i < 4; i++)
                {
                    anchors[i] = new GameObject("Slot " + i).transform; anchors[i].SetParent(child.transform, false);
                    anchors[i].position = new Vector3(i % 2 == 0 ? -12 : -9,0.1f,i < 2 ? -2 : 2);
                }
                set.Slot0 = anchors[0]; set.Slot1 = anchors[1]; set.Slot2 = anchors[2]; set.Slot3 = anchors[3];
                for (int i = 0; i < 4; i++) Check(rooms.TryGetSpawnPosition(i,out var p) && p == anchors[i].position, "exact legacy slot " + i);
                Check(!rooms.TryGetSpawnPosition(-1,out _) && !rooms.TryGetSpawnPosition(4,out _), "slot bounds");
                set.Slot3 = null;
                for (int i = 0; i < 4; i++) Check(!rooms.TryGetSpawnPosition(i,out _), "whole set fails before any slot " + i);
                set.Slot3 = anchors[3];
                set.Slot3 = anchors[0]; Check(!set.IsValid, "duplicate reference"); set.Slot3 = anchors[3];
                var original = anchors[3].position;
                anchors[3].position = anchors[0].position + Vector3.right * 0.8f; Check(!set.IsValid, "overlapping capsules");
                anchors[3].position = new Vector3(0,0.1f,0); Check(!set.IsValid, "outside Room 1");
                anchors[3].position = original + Vector3.up; Check(!set.IsValid, "unsupported elevated spawn");
                anchors[3].position = original;
                anchors[3].gameObject.SetActive(false); Check(!set.IsValid, "inactive anchor"); anchors[3].gameObject.SetActive(true);
                outside.transform.position = original; set.Slot3 = outside.transform;
                Check(!set.IsValid, "external anchor"); set.Slot3 = anchors[3];
                set.Slot3 = set.transform; Check(!set.IsValid, "root cannot be its own anchor"); set.Slot3 = anchors[3];
                set.enabled = false; Check(!set.IsValid, "disabled set"); set.enabled = true;
                child.SetActive(false); Check(!set.IsValid, "inactive set"); child.SetActive(true);
                rooms.enabled = false; Check(!rooms.TryGetSpawnPosition(0,out _), "disabled layout"); rooms.enabled = true;
                rooms.Spawns = null; Check(!rooms.TryGetSpawnPosition(0,out _), "missing binding"); rooms.Spawns = set;
                child.transform.SetParent(outside.transform,true);
                Check(!rooms.TryGetSpawnPosition(0,out _), "foreign set"); child.transform.SetParent(root.transform,true);
                foreach (float bad in new[] {float.NaN,float.NegativeInfinity,float.PositiveInfinity})
                {
                    Check(!RoomSpawnSet.ValidPosition(new Vector3(bad,0.1f,0)), "nonfinite x");
                    Check(!RoomSpawnSet.ValidPosition(new Vector3(-12,bad,0)), "nonfinite y");
                    Check(!RoomSpawnSet.ValidPosition(new Vector3(-12,0.1f,bad)), "nonfinite z");
                }
                child.transform.position = new Vector3(1,0,-1);
                for (int i = 0; i < 4; i++) Check(rooms.TryGetSpawnPosition(i,out var p) && p == anchors[i].position, "translated anchor " + i);

                // Exercise the actual admission callback before/after a malformed definition.
                var session = root.AddComponent<LanSession>(); session.Rooms = rooms;
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(LanSession).GetField("manager",flags).SetValue(session,root.GetComponent<NetworkManager>());
                var approve = typeof(LanSession).GetMethod("Approve",flags);
                var lookup = typeof(LanSession).GetMethod("TryGetSpawnPosition",flags);
                var slots = (Dictionary<ulong,int>)typeof(LanSession).GetField("slots",flags).GetValue(session);
                NetworkManager.ConnectionApprovalResponse Admit(ulong id, string protocol)
                {
                    var response = new NetworkManager.ConnectionApprovalResponse();
                    byte[] payload = Encoding.UTF8.GetBytes(protocol);
                    if (protocol == LanSession.RoomProtocol)
                        LanJoinPayload.TryEncode(protocol, Guid.ParseExact(id.ToString("x32"), "N"), out payload);
                    approve.Invoke(session,new object[] { new NetworkManager.ConnectionApprovalRequest {
                        ClientNetworkId = id, Payload = payload },response });
                    return response;
                }
                var noVoice = Admit(42,LanSession.RoomProtocol);
                Check(!noVoice.Approved && !noVoice.CreatePlayerObject && noVoice.Reason.Contains("voice bounds") && slots.Count==0,
                    "missing communication definition leaves allocation untouched");
                var voiceRoot = new GameObject("Required voice footprint"); voiceRoot.transform.SetParent(root.transform,false);
                var voiceBounds = voiceRoot.AddComponent<RoomVoiceBounds>(); rooms.VoiceBounds=voiceBounds;
                voiceBounds.LocalMin=new Vector3(-15,-1,-5); voiceBounds.LocalMax=new Vector3(15,4,5);
                voiceBounds.FirstBoundary=-5; voiceBounds.SecondBoundary=5;
                var missingAsset=Admit(42,LanSession.RoomProtocol);
                Check(!missingAsset.Approved && !missingAsset.CreatePlayerObject && missingAsset.Reason.Contains("communication data") && slots.Count==0,
                    "missing authored topology leaves allocation untouched");
                rooms.Communication=communication;
                var invalidAsset=Admit(42,LanSession.RoomProtocol);
                Check(!invalidAsset.Approved && !invalidAsset.CreatePlayerObject && invalidAsset.Reason.Contains("communication data") && slots.Count==0,
                    "invalid authored topology leaves allocation untouched");
                JsonUtility.FromJsonOverwrite(FloorCommunicationAssets.DefaultJson,communication);communication.OnAfterDeserialize();
                set.Slot3 = null;
                var denied = Admit(42,LanSession.RoomProtocol);
                Check(!denied.Approved && !denied.CreatePlayerObject && denied.Reason.Contains("spawn") && slots.Count == 0,
                    "invalid admission leaves allocation untouched");
                set.Slot3 = anchors[3];
                Check(!Admit(42,"BackroomsPvP-LAN-EXIT-BINDING-v24").Approved && slots.Count == 0, "old content protocol rejected");
                for (ulong i = 0; i < 4; i++)
                {
                    var response = Admit(42+i,LanSession.RoomProtocol);
                    Check(response.Approved && response.CreatePlayerObject && response.Position == anchors[i].position &&
                        Quaternion.Angle(response.Rotation.Value,Quaternion.Euler(0,90,0)) < 0.001f && slots[42+i] == (int)i,
                        "admission slot/heading " + i);
                    object[] args = { 42+i, default(Vector3) };
                    Check((bool)lookup.Invoke(session,args) && (Vector3)args[1] == response.Position.Value, "reset/admission share definition " + i);
                }
                Check(!Admit(99,LanSession.RoomProtocol).Approved && slots.Count == 4,"capacity unchanged");
                typeof(LanSession).GetMethod("Disconnected",flags).Invoke(session,new object[]{43UL});
                var reused = Admit(99,LanSession.RoomProtocol);
                Check(reused.Approved && slots[99] == 1 && reused.Position == anchors[1].position && slots.Count == 4,
                    "freed slot reused from authored definition");
                set.Slot3 = null;
                object[] invalidLookup = { 42UL,default(Vector3) };
                Check(!(bool)lookup.Invoke(session,invalidLookup) && slots.Count == 4,"invalid reset lookup preserves slots");
                slots.Clear(); session.Rooms = null;
                var arena = Admit(100,LanSession.ArenaProtocol);
                Check(arena.Approved && arena.Position == new Vector3(-2,0.1f,-2),"original arena admission preserved");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(outside);UnityEngine.Object.DestroyImmediate(communication);UnityEngine.Object.DestroyImmediate(content); }
            Debug.Log("[BPVP-SPAWN-CHECKS] PASS checks=" + checks + "; authored defaults/relocation, invalid whole-set guards, admission allocation and shared reset lookup.");
        }
    }
}

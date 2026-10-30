using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private Vector3 spawnOriginalPosition;
        private bool spawnOriginalSaved;
        private readonly Vector3 spawnShift = new Vector3(1,0,-1);
        private bool StepSpawnBinding()
        {
            if (command == null || !command.StartsWith("spawn-",StringComparison.Ordinal)) return false;
            var rooms = session.Rooms; var set = rooms != null ? rooms.Spawns : null;
            Require(set != null && rooms.TryGetSpawnPosition(0,out _), "spawn fixture definition");
            if (!spawnOriginalSaved) { spawnOriginalSaved = true; spawnOriginalPosition = set.transform.position; }
            Local?.SubmitTestInput(Vector2.zero,90);
            if (!acted)
            {
                acted = true;
                if (command == "spawn-shift") set.transform.position = spawnOriginalPosition + spawnShift;
                if (command == "spawn-restore") set.transform.position = spawnOriginalPosition;
                if (command == "spawn-invalid" && slot == 0)
                {
                    var anchor = set.Slot3; uint stamp = Run.Stamp, round = Run.Lobby.Round;
                    int puzzle = Run.Terminal.PuzzleId;
                    var positions = new Vector3[4]; var life = new uint[4]; var epochs = new uint[4];
                    for (int i=0;i<4;i++) { var p = Player(i); positions[i] = p.transform.position; life[i] = p.Life.Epoch; epochs[i] = p.RepositionEpoch; }
                    try
                    {
                        set.Slot3 = null;
                        Require(!Run.TryStartPvpRound() && Run.Stamp == stamp && Run.Lobby.Round == round &&
                            Run.Terminal.PuzzleId == puzzle && !Run.PvpRunning, "invalid set changed round/puzzle");
                        for (int i=0;i<4;i++) Require(Player(i).transform.position == positions[i] && Player(i).Life.Epoch == life[i] &&
                            Player(i).RepositionEpoch == epochs[i], "invalid reset mutated player " + i);
                    }
                    finally { set.Slot3 = anchor; }
                }
                if (command == "spawn-invalid-host" && slot == 0)
                {
                    var anchor = set.Slot3;
                    try { set.Slot3 = null; Require(!session.StartTestSession(true) && !manager.IsListening && !manager.ShutdownInProgress,
                        "invalid host binding started networking"); }
                    finally { set.Slot3 = anchor; }
                }
            }
            if (Elapsed < 0.8) return true;
            if (command == "spawn-default" || command == "spawn-restore")
                Require(Vector3.Distance(set.transform.position,spawnOriginalPosition) < 0.001f, "default spawn placement");
            if (command == "spawn-shift")
                Require(Vector3.Distance(set.transform.position,spawnOriginalPosition + spawnShift) < 0.001f, "shifted spawn placement");
            if (command == "spawn-positions" || command == "spawn-default")
            {
                if (Run == null || !Run.IsSpawned || Run.Lobby.Count != 4 || Local == null) return true;
                string allocationFile = Path.Combine(folder,sequence + ".spawn-slots");
                if (slot == 0 && !sampled)
                {
                    sampled = true; var allocation = new string[4]; var used = new bool[4];
                    for (int i=0;i<4;i++)
                    {
                        Require(session.TryGetSpawnPosition(Player(i).OwnerClientId,out var admitted),"missing admitted owner " + i);
                        int found = -1;
                        for (int j=0;j<4;j++) if (admitted == set.Anchor(j).position) found = j;
                        Require(found >= 0 && !used[found],"invalid/duplicate admission slot");
                        used[found] = true; allocation[i] = found.ToString();
                    }
                    File.WriteAllLines(allocationFile + ".tmp",allocation); File.Move(allocationFile + ".tmp",allocationFile);
                }
                if (!File.Exists(allocationFile)) return true;
                var assigned = File.ReadAllLines(allocationFile);
                Require(assigned.Length == 4,"allocation snapshot length");
                for (int i=0;i<4;i++)
                {
                    int anchor = int.Parse(assigned[i]);
                    Require(rooms.TryGetSpawnPosition(anchor,out var expected),"slot definition " + i);
                    var p = Player(i);
                    if (slot == 0) Require(session.TryGetSpawnPosition(p.OwnerClientId,out var admittedLookup) && admittedLookup==expected,
                        "admission slot definition differs " + i);
                    var accepted=Run.Lobby;
                    bool rolePosition=Run.PvpRunning;
                    if(!rolePosition && Run.LastResult.HasResult && Run.LastResult.RoleOf(p.OwnerClientId)!=VoiceRole.Unknown)
                    {
                        // Interrupted rounds do not teleport remaining players back to admission slots.
                        // The returning participant has a new identity and still uses its admission slot.
                        var result=Run.LastResult;
                        accepted=new PvpLobbyState{Phase=PvpPhase.Running,Round=result.Round,Monster=result.Monster,
                            Player0=result.PlayerAt(0),Player1=result.PlayerAt(1),Player2=result.PlayerAt(2),Player3=result.PlayerAt(3)};
                        rolePosition=true;
                    }
                    if(rolePosition)Require(rooms.PvpEntries.TryGetPosition(accepted,p.OwnerClientId,out expected),"role reset position " + i);
                    var delta = p.transform.position - expected;
                    // Gravity settles feet while x/z and heading remain the authored spawn.
                    if (Mathf.Abs(delta.y) > 0.25f || new Vector2(delta.x,delta.z).magnitude > 0.03f ||
                        Mathf.Abs(Mathf.DeltaAngle(p.transform.eulerAngles.y,90)) > 0.1f)
                    {
                        Require(Elapsed < 5,"player " + i + " differs from selected admission/role position for slot " + anchor + ": " + p.transform.position + " expected " + expected);
                        return true;
                    }
                    if (slot == 0 && rolePosition) Require(rooms.PvpEntries.TryGetPosition(accepted,p.OwnerClientId,out var lookup) && lookup == expected,
                        "role reset definition differs " + i);
                }
            }
            Ack(); return true;
        }
#endif
    }
}

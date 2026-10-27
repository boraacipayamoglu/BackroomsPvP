# PvP player information display

Current room **CAPTURE-BINDING-v33**; original arena **LIGHT-v11**. In Host PvP, the voice-panel list shows other participants as **Player <id>**, with their existing local mute control. Their role, life, room and acoustic-area diagnostics are hidden in lobby, active round and results. Your own normal voice-panel status retains role/life; room/area numbers are hidden. Existing own injury feedback, station and first-person spectator controls remain unchanged. Ordinary Host technical mode retains diagnostic profiles and location values.

This is a presentation policy for the intended communication game. Profiles still arrive on trusted clients and continue to drive the same server-filtered voice permissions. It is not client-data secrecy, anti-cheat, a new microphone admission rule or a voice wire-format change. A new room capability prevents an older diagnostic-panel build from joining this test accidentally. Use matching current room clients; old DEFENSE-ZONE-v29 room clients are rejected. The current v31 room also requires the authored CCTV anchors; the panel-only v30 client cannot join it. The original arena capability remains LIGHT-v11.

No Inspector action or required new manual gate is introduced. To look at the result when convenient:

1. Choose **BackroomsPvP > Open Room Greybox**, enter Play mode and click **Host PvP**.
2. Choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**. Once all four have joined, click **Start PvP test** as host. The supplied Windows clients are current; a stale locally rebuilt client needs **Build Windows Room Test** once.
3. Press Esc to inspect the voice panel. Your status remains visible; the other rows show player identity and mute controls. Use the existing station/spectator instructions if you want to inspect those modes.
4. Stop Play mode to close the clients launched by the Editor. You can continue ordinary solo checks through **Host**.

Automated evidence covers 316 label-policy cases, four real peers normally and with delay/jitter/loss, room/life/role changes, rejoin/rehost, voice continuity, station/spectator regression and old/current room admission. The probe exercises the same label projection used by OnGUI; a human rendered-layout/listening check is not claimed. Development/nondevelopment compilation and helper exclusion also pass. See [PvpPanelEvidence.txt](Verification/PvpPanelEvidence.txt).

The selected 1440p/120 FPS target remains unmeasured; see [PerformanceNotes.md](PerformanceNotes.md). Older pending human checks retain their status and do not block resolved foundation work.

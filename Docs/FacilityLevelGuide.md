> Historical square-room facility checkpoint. Its geometry is replaced by the reversible [continuous labyrinth trial](LabyrinthTrialGuide.md). The original scene/map remain at tag `layout-facility-rooms-2026-10-30`. Current room LABYRINTH-CCTV-v47 / technical arena LIGHT-v12; same-sector-only radio remains.

Current layout and CCTV behavior are updated by the reversible [LabyrinthTrialGuide.md](LabyrinthTrialGuide.md). Earlier counts/screenshots below describe their dated checkpoints. Use matching LABYRINTH-CCTV-v47 / LIGHT-v12 clients now.

# 90 m facility blockout

This geometry was introduced in **FACILITY-v42**; use the current protocol above. Open the existing **RoomGreybox** scene. It now contains the approved **90 × 90 m overall envelope**, connected rooms/corridors, distributed existing stations and a holding room with two rescue approaches. The original entrance/service rooms and exit remain connected at the south. No Inspector setup or manual actor placement is needed.

[FacilityLevelPlan.md](FacilityLevelPlan.md) records Bora's selections. This remains one floor, with prototype visuals. The next visual redesign is explicitly deferred while level design is developed.

![Native facility cutaway](Verification/FacilityOverview.png)

## Destinations and circulation

| Destination | Purpose | Communication sector |
| --- | --- | --- |
| Southern entrance / old service rooms | Start, shifting-wall shortcut, original defense zone and exit approach | Existing three-sector boundary crossings |
| Receiving | Western entry and loop landmark | Records / 1 |
| Security | Survivor CCTV console | Records / 1 |
| Holding | Three capture spots; enter from west or east | Records / 1 |
| Records | Symbol clue board, shelving and two routes onward | Records / 1 |
| Auxiliary Power | Electrical-defense activation switch | Records / 1 |
| Relay | Translation board at the northern end of the central spine | Relay / 2 |
| Maintenance | Breakable/repairable defense fuse | Relay / 2 |
| Control | Code terminal | Power / 3 |
| Loading | Eastern loop back through Generator Gallery toward the exit | Power / 3 |

The map envelope spans x −45…45 and z −5…85. Enclosed rooms and corridors occupy selected modules within it; this does not mean all 8,100 m² are walkable. The central Relay spine is narrower than the outer wings. Horizontal doorway offsets, corridor turns, closed connections and short branches break repeated straight routes. Public landmark names and junction directions support microphone navigation.

Security's two holding approaches diverge through different corridors and meet inside Holding. Its north/south walls are closed; the two side entrances stay open. Rescue still uses the existing two-second E hold, reach and clear line of sight. There are no new keys, locked cell doors or rescue rules.

The existing three communication sectors remain. Radio now reaches only survivors in the same sector, with no cross-sector links. Physical rooms within a sector share its current acoustic area and eight-metre proximity range; this does not add acoustic occlusion at every interior wall. Ten distributed CCTV views and paired warning lamps cover selected junctions, retaining blind spots. Eliminated players retain first-person player spectating and cannot use CCTV.

## Unity walkthrough

1. Exit Play mode, wait for compilation, then choose **BackroomsPvP > Open Room Greybox**. The complete blockout is already saved. Select the overview or frame `Facility - 90m connected rooms and corridors` in Scene view to inspect it.
2. Press **Play → Host** for a solo walk. Enter Archives from the starting Records room. At the rear, take the western connector toward **Receiving**, then the north corridors toward **Security**, **Holding** and **Records**. Test both approaches to Holding and return by the other route.
3. Continue north toward **Auxiliary Power**, cross into the **Relay** spine, then explore the eastern **Control/Loading** routes. Return through Generator Gallery to the original Power room and exit approach. Try the different crossings and short branches; note confusing junctions or places where one player can watch too much space.
4. Read the world symbols in **Records**, find the translation board in northern **Relay**, then enter the code in **Control**. Ordinary Host retains the untimed technical test. The original gate opens at the southern exit; walking onto its landing completes the neutral test.
5. For PvP, use **Host PvP → BackroomsPvP > Local PvP > Launch 3 Local Clients**, then start at 4/4. The matching Windows clients are supplied after validation. Players, holding markers, defense devices and the CCTV console appear through their existing session ownership; do not duplicate them in the scene.
6. During PvP, a correct code starts **120 seconds**, provisionally increased for this larger floor. Gather every remaining free survivor at the exit. Prisoners and eliminated teammates do not block victory. Timeout defeats everyone, with no monster speed boost. Capture/rescue and disconnect rules stay in effect.
7. For defense, the switch is now in **Auxiliary Power** and the fuse in **Maintenance**. The slow zone stays beside the original exit approach in front Power. The effect/cooldown/repair values remain 8/20/2 seconds. CCTV is now in **Security**; E enters/exits it as before.
8. Outside Play, run **BackroomsPvP > Checks > Run Integrated Level Checks** to inspect the saved routes and references. Select the facility object with Gizmos enabled to see its objective circuit. Paths are validation data, not navigation AI.

One Editor is enough to judge layout and readability. Local clients are useful for ownership, combat, rescue and outcomes. A four-friend playtest is still needed for chase/communication balance; a second physical computer is not required for every layout change. Mac builds are only prepared for a planned Mac test.

![Holding and a side approach](Verification/FacilityHolding.png)

![Security console](Verification/FacilitySecurity.png)

![Connected corridor](Verification/FacilityCorridor.png)

## Developer verification

```powershell
.\Scripts\Test-LevelLayout.ps1
.\Scripts\Test-LevelLayout.ps1 -NetworkConditions -Port 8191
.\Scripts\Test-CaptureBinding.ps1
.\Scripts\Test-Defense.ps1
.\Scripts\Test-CctvStation.ps1
.\Scripts\Test-EscapeFinale.ps1
```

The level fixture keeps its original route walks and adds eight real owner-driven station/rescue approaches as both survivor and monster. Geometry checks retain 0.15 m capsule samples and 0.25 m grid precision, checking every module centre and objective. Grid travel estimates are unopposed walking estimates, not measured human escape times. The live finale fixture waits the full production 120 seconds; no shortened test clock is used.

[Verification/FacilityLevelEvidence.txt](Verification/FacilityLevelEvidence.txt) records 5,557 level checks, normal/simulated 84-command runs (29 real owner-walk completions each), 70 selected normal game exits and the four-cycle/108-assertion Editor pass. The same three known Unity Search indexing errors are retained separately. Human route feel, map learning, chase/rescue balance, physical listening and standalone **1440p/120 FPS** remain pending. Final art/audio, more floors, simultaneous puzzles, cards/doors/traps, revival/rewards, jumpscares and Steam remain separate work. AI/PvE stays outside scope.

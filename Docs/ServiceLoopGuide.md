# Archives / Maintenance / Generator Gallery expansion

**Historical layout milestone:** the earlier 30 m layout described below has been expanded to the approved 90 m facility. Current station locations, 120-second escape rules and numbered Unity steps are in [FacilityLevelGuide.md](FacilityLevelGuide.md). This document retains the earlier geometry and verification scope.

Current room protocol: **SERVICE-LOOP-v41**. Original arena: **LIGHT-v11**. The existing RoomGreybox is now approximately **30 m wide × 30 m deep**, with the current exit landing beside it. This is the approved expansion of the same floor. [ServiceLoopPlan.md](ServiceLoopPlan.md) preserves the design choice; [Verification/ServiceLoopEvidence.txt](Verification/ServiceLoopEvidence.txt) records actual verification.

## Layout

The front Records, Relay and Power rooms retain the puzzle boards, code terminal, CCTV console, holding spots, defense switch/fuse/zone and exit. Their three north entrances lead into the new rear spaces:

| Space | Circulation and purpose |
| --- | --- |
| Archives / Records zone 1 | An entrance vestibule opens into staggered storage aisles. The central and outer aisles reconnect, providing cover and a longer flank toward Maintenance. |
| Maintenance / Relay zone 2 | Divided utility bays lead around a central core. The rear baffle has north and south detours, reconnecting at the Generator Gallery crossing. |
| Generator Gallery / Power zone 3 | A service bay and two machinery housings create inner and outer routes back to the front Power room. |

The short front route remains available. The rear loop is a longer bypass of the original shifting doorway; crossing the rear zone boundaries does **not** trigger that wall. The wall's original doorway trigger, occupancy wait, cooldown and reset remain. Existing escape rules and the 60-second countdown are unchanged.

Subspaces inherit their parent's communication zone. The three-zone radio chain remains 1↔2↔3; proximity still requires the same acoustic area and the existing 8 m range. More floor space does not increase hearing distance or add same-zone radio links. Players can use the public entrance/subspace names to coordinate meeting points.

The original uninterrupted north-wall renderer/collider is disabled and replaced with segmented walls and passage lintels. Its old object remains for authoring history. The old public room signs move to the rear wall; puzzle/clue displays and interactive devices stay at the front. The overview camera is reframed for a cutaway of the entire floor.

Ceilings remain 3 m high. There are 18 fluorescent fixture models and **nine total environment point lights**, all without added real-time shadows. Ceiling layer 29 stays separate from private CCTV layer 30. This light budget and the rendered images do not establish 1440p/120 FPS acceptance. Art, atmosphere and four-human balance remain prototype work.

![Expanded floor cutaway](Verification/ServiceLoopOverview.png)

![Archive storage route](Verification/ServiceLoopArchives.png)

![Generator Gallery route](Verification/ServiceLoopGenerators.png)

## Unity steps

1. Exit Play mode and choose **BackroomsPvP > Open Room Greybox**. The expanded scene is already saved; no prefab dragging or manual migration is needed.
2. Press **Play → Host** for a solo walkthrough. From Records, take the **ARCHIVES** passage near the holding area, follow the storage aisles to Maintenance, cross into Generator Gallery and return to the front Power room. Try the alternative paths around shelves, utility bays and generators.
3. Select `Prototype level - Records Relay Power` in the stopped Scene view with **Gizmos** enabled to inspect the authored routes. Orange marks the service circuit; green, magenta and red mark the rear alternatives. These are inspection data, not AI navigation.
4. Outside Play mode, choose **BackroomsPvP > Checks > Run Integrated Level Checks**. The build also repeats its 1,459 capsule, floor-support, voice-region, ownership, connectivity and reference assertions.
5. For multiplayer checks, use **Host PvP → Local PvP > Launch 3 Local Clients**, wait for 4/4 and click **Start PvP test** in the Editor. Session-owned players/devices appear after hosting; defense is visible in the PvP round. Use the matching supplied Windows client through the launcher. No download or Mac build is required.

The three original fixed CCTV views continue to cover front doorways. The rear route adds blind spots; no extra cameras, security-card controls, doors or traps are introduced. Eliminated players still spectate players in first person and cannot operate CCTV.

## Repeat developer checks

```powershell
.\Scripts\Test-LevelLayout.ps1
.\Scripts\Test-LevelLayout.ps1 -NetworkConditions -Port 8171
```

Each 51-command run uses four real processes. A client-owned survivor and then a client-owned monster walk the original main/detour plus all four rear routes. At rear waypoints the replicated room/acoustic profile must match, and the front wall must remain unchanged. The fixture also sends real proximity/radio frames between rear spaces, solves/crosses the current exit, inspects the three private CCTV feeds and rehosts. No microphone is opened. The same .22 m arrival precision and 55-second per-command limit remain; the controller slows near goals to accommodate delayed replicas.

Offline checks sample every route at .15 m intervals, verify all 15 objective standing points and route waypoints are connected on a bounded .25 m grid, and retain all spawn/capture/old-door safety checks. The exit leaf is temporarily opened for connectivity and restored; native tests verify actual code-controlled opening separately. A missing/invalid authored loop is rejected by Editor setup rather than silently regenerated over edits.

Human route feel, station readability, chase/rescue balance, fresh listening and standalone 1440p/120 FPS remain unverified. Solo Editor inspection is sufficient for the layout; multiple players are useful for multiplayer behavior and balance. Additional floors, new puzzle mechanics, revival/rewards, cards/traps, jumpscares and Steam remain separate work; AI/PvE is outside scope.

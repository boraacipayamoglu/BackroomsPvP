# Larger facility level design

**Implemented, compiled and automatically verified.** Human navigation/chase/rescue balance and FPS remain pending. See [FacilityLevelGuide.md](FacilityLevelGuide.md) and [Checkpoint.md](Checkpoint.md).

Selected with Bora on 2026-10-29. Target: **90 × 90 m overall envelope**, one authored floor, four players (one human monster and three survivors). This supersedes the 30 × 30 m limit for the next expansion. Connected rooms and corridors, recognizable landmarks, loops and short sight-breaking branches were selected over a confusing maze. Final visual style remains deferred.

Bora also selected distributing the existing puzzle/support stations, a dedicated holding area with two rescue approaches, and a provisional **120-second escape countdown**. Expiry still defeats everyone; no monster speed boost. Existing attack, rescue, role, life, ownership, radio and outcome rules remain in force.

## Spatial structure

The original entrance rooms, automatic shifting doorway and exit remain the southern anchor. Three passages connect the older service spaces to the larger facility. A western Records/Security wing, a central Relay/Maintenance spine and an eastern Control/Loading wing provide different destinations. The central spine is narrower than the outer wings; the three communication sectors retain the original boundary planes. The later same-sector-only radio decision supersedes the original 1↔2↔3 chain; see [SameSectorRadioGuide.md](SameSectorRadioGuide.md). Room names do not implicitly add acoustic zones.

The overall envelope is x[-45,45], z[-5,85]. This is a bounding footprint, not a claim that every square metre is walkable. Selected rooms and corridors occupy it; inaccessible space is enclosed. The map is built from explicitly authored modules and connections. It is not runtime procedural generation and contains no AI.

| Destination | Existing gameplay purpose |
| --- | --- |
| Southern entrance / service rooms | Starting point, shifting-wall shortcut and route to the existing exit |
| Receiving | Western orientation point and outer loop junction |
| Security | Survivor CCTV console; existing fixed feeds and warning lamps |
| Holding | Three capture spots, west/east entrances, closed north/south walls |
| Records | Existing world symbol board |
| Auxiliary Power | Electrical defense activation switch |
| Relay | Existing translation board |
| Maintenance | Monster-breakable, survivor-repairable defense fuse |
| Control | Existing code terminal; solving starts the escape clock |
| Loading / Generator route | Eastern loop back to the original Power/exit approach |

The holding room's two approaches branch in Security and travel through different corridor modules before joining inside Holding. Neither is a new rescue mechanic: teammates still aim within 2.5 m and hold E for two seconds. There are no locked cell doors or extra keys.

Horizontal doorway offsets and corridor turns break long cross-map views. Public room names and sparse junction directions support spoken navigation; they do not show puzzle answers, remote player positions or roles. Cover stays away from station standing points, capture destinations and doorway clearances.

## Verification boundaries

Keep existing geometry/ownership/voice checks and native gameplay regressions. Add capsule samples of a continuous objective circuit and station/rescue approaches; retain 0.15 m route sampling and 0.25 m connectivity precision. The larger map needs a larger explicitly bounded connectivity grid, rather than coarser collision checks. Verify every authored module centre and current objective standing point is connected, the holding room has two open side entrances, and the code/translation/symbols still belong to sectors 3/2/1.

Native checks should walk selected station and rescue routes using actual client-owned input as both survivor and monster, check replicated location profiles, use relocated CCTV/defense/code colliders, and exercise capture/rescue, reset/rehost and the actual 120-second deadline. Automated reachability does not establish human route readability, chase/rescue balance, microphone experience or standalone 1440p/120 FPS acceptance. Those checks remain pending without stopping resolved development work.

## Reference use

[SCP: Secret Laboratory's official Entrance Zone reference](https://en.scpslgame.com/index.php?title=Entrance_Zone) describes named rooms, corridor junctions and several loop layouts. This informs spatial organization; 90 × 90 m is our selected blockout target, not a reported measurement of that game. Bora also referenced Backrooms Together for the sense of scale. We are not importing either game's mechanics, assets or layouts.

Additional floors, elevators, cards, remote doors/traps, simultaneous puzzles, revival/rewards, jumpscares, Steam and final art/audio remain separate work. See [DeferredFeatures.md](DeferredFeatures.md). Implementation and verification results will be recorded separately in the checkpoint and a facility walkthrough guide.

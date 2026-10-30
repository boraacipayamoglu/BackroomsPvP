# Floor entry and navigation

Selected with Bora on 2026-10-29. **Implemented, compiled and automatically verified.** See [FloorEntryAndNavigationGuide.md](FloorEntryAndNavigationGuide.md). This extends the current facility, without adding floors or final art.

- The three survivors start together at an entrance. The randomly chosen monster starts in a separate area with no direct sightline to the survivors.
- Security has a static floor map. Keep some world signs and recognizable landmarks as well.
- The map describes the building. It does not track players, roles, live objectives or CCTV warnings, and does not reveal puzzle answers.
- Preserve current same-sector-only radio, proximity, capture/rescue, puzzles and escape rules. Further floors, revival, cards, doors and traps remain deferred.

## First implementation slice

Keep admission/lobby and ordinary Host positions unchanged. At an actual PvP round start, preflight a separate authored role-spawn set before any reset mutation: three entrance feet and one distant monster foot. Resolve survivor order from the accepted roster, skipping the monster, rather than treating connection slot 0 as the monster. Validate owned active references, distinct supported feet and separation; check actual geometry and blocked sightlines in the Editor. Missing or malformed content must deny starting without partly resetting the world.

Use the southern entrance for survivors and the Loading area for the first monster point. This is a provisional authored placement, not random spawn selection, a head start, immunity or a new role rule. Check both host and client monsters and round/rejoin/rehost behavior.

Add a readable north-up wall map in Security, using the saved facility and entrance/service geometry. Mark named destinations, sector identity, the exit and a fixed Security “you are here” label. It should depict actual routes and walls, including both Holding approaches. Any shifting passage is marked as variable rather than claiming its live state. Keep the board clear of the CCTV console, doorway and clue displays. Add only useful junction signs/landmarks; no live navigation overlay is selected.

Save all authoring into RoomGreybox and retain the existing session ownership of devices. Verify map correspondence, readable native renders, spawn clearance/sightlines and actual owner-driven round starts. Compilation, automated observations, human readability/chase balance and publication must be recorded separately. Pending human checks do not stop resolved work.

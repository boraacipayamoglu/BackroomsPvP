# Selected next level expansion

**Historical layout milestone:** the earlier 30 m layout described below has been expanded to the approved 90 m facility. Current station locations, 120-second escape rules and numbered Unity steps are in [FacilityLevelGuide.md](FacilityLevelGuide.md). This document retains the earlier geometry and verification scope.

Selected with Bora on2026-10-28, following the voice-profile coding checkpoint. **Implemented, compiled and automatically verified as a blockout.** Human balance/readability remain pending. See [ServiceLoopGuide.md](ServiceLoopGuide.md) and [Checkpoint.md](Checkpoint.md). The first proposal increased depth from10m to16m; Bora explicitly allowed30m, which supersedes that proposed size.

Expand the existing map to approximately **30m wide ×30m deep**, retaining the current front puzzle rooms and exit. Add Archives behind Records, Maintenance behind Relay, and a Generator Gallery behind Power. These are subspaces of the same three communication zones, with the existing1↔2↔3 radio chain.

```mermaid
flowchart LR
    Records[Records: symbols / CCTV / holding spots] <--> Relay[Relay: translator / fuse]
    Relay <--> Power[Power: code / defense]
    Power --> Exit[Current exit landing]
    Records <--> Archives[Archives: storage aisles]
    Archives <--> Maintenance[Maintenance: utility bays / two detours]
    Maintenance <--> Gallery[Generator Gallery: circulation around machinery]
    Gallery <--> Power
    Relay <--> Maintenance
```

The rear route is a **longer bypass of the original shifting doorway**, approved in Bora's service-loop choice. The original wall still operates at its own doorway; the rear bypass does not acquire an automatic wall trigger. Both paths remain available, with no new locked doors, keys, traps or objectives.

Design goals:

- Preserve the short front route while offering a longer flank and retreat route.
- Give each area distinct geometry and landmarks: archive aisles, service bays and generator loops.
- Break long unobstructed sightlines, provide reconnecting paths around cover and retain clear interaction/rescue approaches.
- Preserve current clue, terminal, switch/fuse, defense zone, capture, spawn, CCTV pose and exit locations. Existing player/role/escape rules remain in use, including the60-second escape countdown.
- Enclose the added spaces with walls/ceilings and simple fixtures. Placeholder art and light counts do not establish atmosphere or120FPS acceptance.

Implementation must extend authored voice coverage along with the physical floor, retain explicit region boundaries, and adapt checks that previously treated every point past the old north wall as outside. Add supported capsule routes, objective connectivity, actual owner-driven rear-route traversal and replicated zone/voice checks. Keep screenshot/render evidence and existing capture/defense/wall/station/outcome regressions. Matching clients need a new content capability marker when geometry changes.

This adds depth to the current floor. Additional floors, procedural generation, cards/remote doors/traps, revival/rewards, simultaneous puzzles and jumpscares remain separate work; AI/PvE remains outside scope. Human chase/rescue balance and fresh listening remain unverified until tested.

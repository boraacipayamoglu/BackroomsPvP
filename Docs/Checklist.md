# Current prototype checklist

Updated 2026-10-29. Checked items are implemented; the evidence column preserves what was actually accepted or tested. The completed architecture review and future foundation steps are in [FoundationPlan.md](FoundationPlan.md); selected future rules are distinguished from current gameplay in [CurrentRules.md](CurrentRules.md).

## Completed and upcoming work at a glance

The detailed rows below distinguish user acceptance, automated verification and checks still pending.

| State | Work |
| --- | --- |
| Implemented and automatically verified | Ten distributed CCTV feeds with named 1-9/0 selection and paired warning anchors. 120 binding / 27 warning checks, normal/simulated 63-command station runs, 71-command pose run and Editor 4/108 pass. Human coverage usefulness remains pending. [Guide](CctvCoverageGuide.md) |
| Implemented and automatically verified | 90 × 90 m facility with connected rooms/corridors, distributed existing stations, two holding approaches and approved 120-second escape. 5,557 level checks, normal/simulated 84-command route runs and gameplay/Editor regressions pass. Human balance/readability/FPS remain pending. [Guide](FacilityLevelGuide.md) |
| Implemented foundation | Floor-aware voice-state validation:351 decoder/policy checks, current/default routing preserved; see [VoiceProfileGuide.md](VoiceProfileGuide.md) |
| Implemented |30m-deep Archives / Maintenance / Generator Gallery service loop:1,459 geometry/reference/voice checks, normal/simulated51-command route runs and gameplay/Editor regressions passed. Human balance/readability/FPS remain pending. [Guide](ServiceLoopGuide.md) |
| Implemented | Integrated Records / Relay / Power level: all existing gameplay connected in RoomGreybox, sparse cover, two Relay paths, ceiling fixtures and landmarks; final art and human layout balance remain pending |
| Implemented | Four-player LAN lobby, random monster, owned movement, smoothing, disconnect/results/restart; Windows-Mac LAN accepted earlier |
| Implemented | Proximity/acoustic/radio voice, role/life/mute rules, microphone setup and shared lobby/results voice |
| Implemented | Flashlight/E interaction, variable symbol-code puzzle, gate/landing, survivor/monster outcomes and timed escape |
| Implemented | Attacks, injury, capture, held rescue, protection and elimination; electrical defense; survivor CCTV station/lamp and eliminated first-person spectating |
| Implemented | Safe two-layout shifting wall and automatic survivor-crossing trigger; Editor launcher, local multiplayer and network simulation tools |
| Implemented foundation | Ordered input, immutable results, scoped voice, rules DLL and receipts, authored spawn/capture/exit/CCTV/clue/defense/voice bindings, wall presentation and communication data/asset |
| Next level design | Refine junction readability, chase/rescue travel and route density; review communication on the larger floor. Human ten-camera usefulness remains pending without blocking resolved work |
| Next foundation | Variable spatial room/area coverage and topology-change voice fences; remaining wall/zone coordinates and broader spatial coverage; coherent second layout; clearer session/run/floor ownership |
| Next gameplay after design | Some simultaneous station puzzles with slower solo fallback, then selected multi-floor journey/recovery behavior |
| Pending checks | Fresh physical listening/UI feel, remaining timed-escape/mouse/automatic-wall feel, four-friend balance and 1440p/120 FPS measurement; these do not stop independent work |
| Later or tentative | Visual redesign after level design; Steam, elevator/final presentation, jumpscares, CCTV security cards/remote doors/traps, special eliminated-player rescue and optional survival reward; resolve their remaining rules before implementation |

## Detailed evidence and acceptance

| State | Item | Evidence / remaining check |
| --- | --- | --- |
| Implemented and automatically verified | Ten-camera facility CCTV coverage | All ten actual actor/private-display renders, high-index warning sharing, invalid tenth-pair denial, transformed views, life/spectator/round/rejoin/rehost and compatibility pass. 18 selected normal game exits 0; Editor 4 cycles/108 with known 3 Search errors retained. Human usefulness/listening/FPS remain pending. [Guide](CctvCoverageGuide.md) |
| Implemented and automatically verified | 90 m facility expansion | 5,557 geometry/reference/connectivity checks, 12 device-binding checks and 70 capture-binding checks pass. 24-stage native matrix: 70 normal exits 0, 29 route completions per normal/simulated run, actual 120-second expiry and Editor 4/108 pass; manual readability/chase balance/FPS remain pending. [Guide](FacilityLevelGuide.md) |
| Implemented |30x30m rear service loop | Archives/utility bays/generator gallery, four rear routes, unchanged devices/puzzle/exit/three zones.1,459 checks,13 actual route completions per normal/simulated run, deep voice delivery,46 selected native exits0 and Editor4/108 passed. [Guide](ServiceLoopGuide.md); human balance pending |
| Implemented | Configured voice-state profile validation |351 actual-parser/policy cases, normal/simulated50-command live-stream continuity and75-command bounds, party51, legacy arena,38 selected normal native exits and Editor4cycles/108 passed. [Guide](VoiceProfileGuide.md). No new required manual gate |
| Implemented | Cohesive integrated level blockout | Saved level geometry and full implemented-feature inventory; 397 supported-capsule/reference/connectivity assertions and actual owner-driven route/CCTV/exit/rehost checks. See [IntegratedLevelGuide.md](IntegratedLevelGuide.md) and its evidence for final run status. A solo Editor walk is useful; four-human chase/rescue balance and FPS remain pending |
| Implemented | Authored communication asset | Saved scene reference, immutable cached copy, preserved default routing; missing/unsupported-data denial, restored packets, reset/host/admission and Editor checks passed. 40 asset cases and normal/simulated 75-command runs. See [guide](FloorCommunicationAssetGuide.md) |
| Implemented | Floor communication definition | Immutable rooms, independent acoustic memberships and direct radio links; current routing unchanged. 554 definition cases, normal/simulated spatial voice and existing lifecycle/compatibility checks passed. Alternate graphs are data only; see [guide](FloorCommunicationGuide.md) |
| Implemented | Wall mesh/collider ownership | Required prefab with 29 ownership/model checks and 57 actual-prefab passage/rule checks. Normal/simulated 46-command four-peer runs, ten exact full-SSAO-cycle rendered comparisons, automatic-trigger and lifecycle regressions passed. See [guide](WallPresentationGuide.md); spatial wall authoring remains later |
| Implemented | Authored voice room bounds | Preserved exact default edges; server-only renamed relocation, replicated profiles, invalid-region denial and party voice, role/life/mute and reconnect/rehost verified. 487 bounds checks and normal/simulated 57-command four-peer runs. See [guide](VoiceBoundsGuide.md); no new manual gate |
| Implemented | Explicit private-clue root | Saved root replaces runtime global-name discovery; renamed roots/old-name decoys, original renderer identity, GPU redaction, layer/shadow release and Editor setup verified. 35 isolated cases and normal/simulated 43-command four-peer runs; no new manual gate. See PrivateClueBindingGuide.md |
| Implemented | Authored capture anchors | 66 definition/mapping checks, normal/simulated 51-command actual-owner tests, invalid capture/reset guards, marker model and offline cleanup. Existing capture/escape/defense/station/voice/Editor regressions pass. See CaptureAnchorGuide.md; no new manual gate |
| Done | LAN, owned movement and replication | User accepted Windows–Mac test |
| Done | Proximity/radio, roles, life restrictions and mute | User accepted original physical voice check; current life-state regressions also pass |
| Done | Flashlight, fixed rooms, host smoothing, E panel | User accepted the supplied checks; lighting redesign later |
| Done | Changing symbol key, code terminal, gate and landing | User accepted puzzle/exit flow |
| Done | Four-player lobby and random monster | User accepted; local role/disconnect/rejoin tests pass |
| Done | Attacks, injury, capture, held rescue and elimination | Compiled/network tested; user reports all supplied tests working on 2026-10-25. This is general functional acceptance; group balance remains separate |
| Done | Survivor-team escape, including an imprisoned teammate | User generally accepted escape; exact one-prisoner/two-at-exit regression passes |
| Done | No-free-survivors monster win and connected restart | Automated; user reported monster outcome and all supplied tests working on 2026-10-25; no four-human balance measurement implied |
| Done | Local lobby mic setup and live input meter | User accepted local mic setup on 2026-10-24 and generally accepted current supplied tests on 2026-10-25; no new hardware/quality measurements supplied |
| Done | Electrical defense | User reports it works on 2026-10-24; group camping/balance is still a separate playtest |
| Done | Editor local-client launcher | User accepted the Launch 3 Local Clients button in the Editor on 2026-10-24 |
| Done | Fixed CCTV views and warning lamps | User accepted CCTV and lamp behavior on 2026-10-24; eliminated-player CCTV access is superseded below |
| Done | Survivor CCTV station | User reports all supplied tests working on 2026-10-25; west-wall console/layout and 56-step regression are recorded. Physical audio quality and group play remain separate |
| Done | Smooth first-person eliminated-player spectating | User explicitly accepted smoothness on 2026-10-25 after reporting all supplied tests passed; earlier rendered measurements and regressions remain in SpectatorViewEvidence.txt |
| Done | One controlled shifting wall | User explicitly accepted walls on 2026-10-25 after reporting all supplied tests passed. Two presets, 1.5 m passage, occupancy wait and reset; automated evidence in ShiftingWallEvidence.txt |
| Implemented | Timed escape and shared defeat | Correct code starts 120 seconds, red beacons and shared countdown; no speed boost; expiry defeats everyone. Earlier 60-second evidence in EscapeFinaleEvidence.txt; current actual 120-second expiry and boundary checks passed in FacilityLevelEvidence.txt; manual check pending |
| Implemented | Development network-condition preset | Opt-in 100 ms send delay, +/-20 ms jitter and 1% configured send loss; measured transport RTT and repeatable movement/life/finale checks. Evidence in NetworkConditionsEvidence.txt; menu UI check optional/pending |
| Implemented | First enforced rules assembly and multi-DLL receipt | Five authored rules types (two unchanged algorithms plus communication data), no engine/project/plugin dependencies; preserved network identities, schema-3 receipt and normal/simulated input/voice plus Editor checks. See RulesAssemblyGuide.md |
| Implemented | Authored fixed CCTV view anchors | Superseded by ten-view coverage: 120 binding checks, default and transformed/renamed actual-owner views, GPU redaction and invalid-set denial; independent masked spectating, round/rejoin/rehost and Editor lifecycle verified. See CctvAuthoringGuide.md; no new required manual check |
| Implemented | PvP voice-panel information boundaries | Other players' role/life/location diagnostics hidden; own status/mute and station/spectator controls retained. 316 policy cases and normal/simulated four-peer lifecycle coverage; human layout/listening not newly accepted. See PvpInformationGuide.md |
| Target selected | 1440p / 120 FPS | Host/client measured separately on current Windows PC; benchmark not yet performed. See PerformanceNotes.md |
| Implemented | Shared lobby/results voice | All joined participants regardless of role/life/room; opt-in V/PTT/mute, round restrictions and explicit session/phase fencing. 2,995 checks and normal/simulated 51-command four-peer tests; fresh live listening pending. See LobbyVoiceGuide.md |
| Implemented | Opt-in development connection-stage trace | Start/approval/pending/scene/player-readiness stages, balanced scene subscriptions, off by default and excluded from release. 44 parser checks in both shells, 83 flavor checks and normal/simulated/Editor coverage; no timeout fix inferred. See SessionTraceGuide.md |
| Implemented | Join/rehost evidence snapshots | Automatic schema-1 failure/success reports with original error, barriers, line-linked connection history and hashes. 35 checks in both shells plus a real simulated rehost; earlier intermittent timeout remains unconfirmed/unfixed. See JoinDiagnosticsGuide.md |
| Implemented | Editor Play-mode lifecycle coverage | 108 project assertions across reload on/off, station/spectator exit, launch cleanup and settings restoration; 3 Unity Search engine exceptions remain separately recorded. See EditorLifecycleGuide.md |
| Implemented | Development/nondevelopment build gate | 84 compiled-metadata checks, three release/mixed join pairs and development lifecycle/movement regressions. Full release gameplay/UI/audio/performance not inferred. See BuildFlavorGuide.md; no new manual check required |
| Implemented | Authored defense zone binding | 157 volume/binding checks; 30-step normal/simulated four-peer relocation with real switch, attack, held repair and movement; unchanged default view. See DefenseZoneGuide.md; no new manual check required |
| Implemented | Electrical defense prefab/presentation boundary | 27 binding/render-model checks, exact before/after data, rendered comparison, normal/simulated view and real owner defense/reset regressions. See DefensePresentationGuide.md; no new manual check required |
| Implemented | Scoped voice context and continuity | 96 revision checks, 48-step normal/simulated continuity/privacy runs and related voice/life/station regressions. **Required local live mic/listening check pending**; see VoiceContinuityGuide.md |
| Implemented | Round lifecycle ownership and immutable result | Pre-extraction baseline, 212 checks, normal/simulated 30-step lifecycle runs and related regressions. See RoundLifecycleGuide.md; no new manual check required |
| Implemented | Authored player spawns | Four scene anchors shared by admission/reset; 48 definition/admission checks, 26-step normal/simulated relocation/rejoin/rehost and related regressions. See LevelAuthoringGuide.md; no new manual check required |
| Implemented | Authored exit landing | 142 definition/boundary checks and 23-step normal/simulated owner-walk fixture; no new manual check required. Other spatial bindings remain future foundation work |
| Implemented | Ordered continuous player input | Serial/wrap checks and actual reversed/duplicate owner RPCs, held-release replay, restart/rejoin/rehost; see InputOrderingTestGuide.md and InputOrderingEvidence.txt. No new manual packet checklist required |
| Implemented | Local mouse controls | Standalone save/restart/reset and movement/camera regressions passed. User will check Editor persistence and preferred feel later; see MouseControlsGuide.md |
| Implemented | Automatic Room 1–2 wall trigger | Approved bidirectional survivor crossings, occupied-area wait, shared five-second cooldown and ignored busy crossings; solo neutral Host supported. See AutomaticWallTestGuide.md; new manual feel check pending |
| Pending | Four-friend full-round playtest and camping/balance | No complete four-human acceptance claimed |
| Later | Capture jumpscare and further attack/defense tuning | User explicitly deferred jumpscares again on 2026-10-24 |
| Later | Further escape/elevator presentation, additional wall triggers/layouts/animation, further CCTV interactions, Steam | The first automatic doorway trigger is implemented above; these further slices still need rules/implementation/validation |
| Later | Multi-floor journeys, prisoner return and special rescue of eliminated survivors | Future direction selected; same monster throughout. Floor-entry health/captures and journey-failure scope selected; special rescue/final completion remain open; no floor transition implemented |
| Later | Some simultaneous station puzzles with slower solo fallback | Future direction selected; actions, timing and fallback conditions still need a small implementation slice |
| Tentative | Optional team survival reward, canceled if anyone is imprisoned | Idea only; eligibility moment/value not selected or implemented |

On 2026-10-26 Bora explicitly directed that a needed or pending manual check must not stop continued work. Keep those checks pending while progressing through resolved steps; permission to continue is not a passed test. Ask about consequential unresolved gameplay decisions. See `Plan.md` for history and `Progress.md` for evidence.

The shared completed/pending checklist, deferred requests and optional later ideas are collected in [DeferredFeatures.md](DeferredFeatures.md). Keep that file updated when work progresses, checks are accepted or Bora leaves something for later; retain detailed verification here and in `Progress.md`.

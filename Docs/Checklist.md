# Current prototype checklist

Updated 2026-10-24. Checked items are implemented; the evidence column preserves what was actually accepted or tested.

| State | Item | Evidence / remaining check |
| --- | --- | --- |
| Done | LAN, owned movement and replication | User accepted Windows–Mac test |
| Done | Proximity/radio, roles, life restrictions and mute | User accepted original physical voice check; current life-state regressions also pass |
| Done | Flashlight, fixed rooms, host smoothing, E panel | User accepted the supplied checks; lighting redesign later |
| Done | Changing symbol key, code terminal, gate and landing | User accepted puzzle/exit flow |
| Done | Four-player lobby and random monster | User accepted; local role/disconnect/rejoin tests pass |
| Done | Attacks, injury, capture, held rescue and elimination | Compiled/network tested; user reported attacks and monster finish; exact rescue/protection/readability details still pending |
| Done | Survivor-team escape, including an imprisoned teammate | User generally accepted escape; exact one-prisoner/two-at-exit regression passes |
| Done | No-free-survivors monster win and connected restart | Automated; user reported monster outcome; precise latest restart check not separately reported |
| Done | Local lobby mic setup and live input meter | User accepted the local microphone test on 2026-10-24; station voice is a new follow-up check |
| Done | Electrical defense | User reports it works on 2026-10-24; group camping/balance is still a separate playtest |
| Done | Editor local-client launcher | User accepted the Launch 3 Local Clients button in the Editor on 2026-10-24 |
| Done | Fixed CCTV views and warning lamps | User accepted CCTV and lamp behavior on 2026-10-24; eliminated-player CCTV access is superseded below |
| Implemented | Survivor CCTV station | 305 policy/lease/pose/layer checks and 55 steps on four peers passed; E/one operator/physical voice/hit release tested; new manual controls/PTT check pending |
| Implemented | First-person eliminated-player spectating | Survivor/monster/operator views, three images, capture and disconnect/host-loss regressions passed; no station or warning control; new manual check pending |
| Pending | Four-friend full-round playtest and camping/balance | No complete four-human acceptance claimed |
| Later | Capture jumpscare and further attack/defense tuning | User explicitly deferred jumpscares again on 2026-10-24 |
| Later | Enhanced escape, shifting walls, further CCTV interactions, Steam | Rules/implementation/validation still needed |
| Later | Next floor and possible revival of prisoners | Idea recorded; no floor transition or revival rule implemented |

The user authorizes continuing through small resolved items without pausing after every manual checklist. Pending human checks stay visible; consequential unresolved gameplay rules still require a question. See `Plan.md` for history and `Progress.md` for evidence.

Deferred requests and optional later ideas are collected in [DeferredFeatures.md](DeferredFeatures.md). Keep that file updated when Bora leaves something for later.

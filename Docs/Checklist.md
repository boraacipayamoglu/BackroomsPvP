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
| Done | Local lobby mic setup and live input meter | Build, 20 synthetic-input checks and 14 process regressions pass; hardware/UI check pending |
| Implemented | Electrical defense | 29 rule checks and 26 phases on four real peers passed; full regression evidence in Progress.md. Human placement/readability/camping check pending |
| Implemented | Editor local-client launcher | Ten receipt cases, four real-player lobby passes and scoped cleanup passed; clicking the menu with Editor hosting remains a manual UI check |
| Implemented | Fixed CCTV views | 109 policy/pose/layer checks, capture/CCTV and rendered redaction passed; 34-step disconnect/rejoin, eliminated-host restart and abrupt host-loss cleanup passed. Human controls/framing/audio check pending |
| Implemented | CCTV warning lamps | 23 rule/geometry checks, 44 steps on four peers and three on/off image pairs passed; human R/button readability/usefulness pending |
| Pending | Four-friend full-round playtest and camping/balance | No complete four-human acceptance claimed |
| Later | Capture jumpscare and further attack/defense tuning | User explicitly deferred jumpscares again on 2026-10-24 |
| Later | Enhanced escape, shifting walls, further CCTV interactions, Steam | Rules/implementation/validation still needed |
| Later | Next floor and possible revival of prisoners | Idea recorded; no floor transition or revival rule implemented |

The user authorizes continuing through small resolved items without pausing after every manual checklist. Pending human checks stay visible; consequential unresolved gameplay rules still require a question. See `Plan.md` for history and `Progress.md` for evidence.

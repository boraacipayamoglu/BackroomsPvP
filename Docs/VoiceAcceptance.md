# Basic LAN voice acceptance

Accepted: **2026-10-20**. Environment: the established Windows host and Apple Silicon Mac client on the same LAN.

After receiving the voice builds and numbered test guide, the user reported:

> 1. proximity boundary works, 2. acoustic separation works, 3 radio chain also morks, 4 monster works, 5 imprisoned works, 6 eliminated works, 7 mute works and repeat works too

| Physical checklist | User-reported result |
| --- | --- |
| Proximity range boundary | Passed |
| Acoustic-area separation | Passed |
| Adjacent-room radio chain and blocked routes | Passed |
| Monster voice permissions | Passed |
| Imprisoned survivor permissions | Passed |
| Eliminated player restrictions | Passed |
| Local mute controls | Passed |
| Documented repeat step, including disconnect/rejoin and host restart | Passed |

This report accepts the basic voice-routing milestone. It follows the earlier 172 Editor checks, 12 local synthetic voice phases and movement regression, which remain separate automated evidence. The assistant did not independently operate the Mac or hear the audio.

Device switching, denied-permission recovery, focus-loss handling, measured latency/quality, Mac hosting and four simultaneous speakers were not separately reported. Diagnostic role/room/life controls are still test inputs; four-player gameplay remains one human monster and three survivors and has not yet been implemented.

No runtime code, packages or builds changed for this acceptance update. The existing Windows/Mac ZIPs and `VoiceBuildEvidence.json` / `VoiceTestEvidence.txt` preserve the 2026-10-19 build and handoff record. Their pending physical-test labels are historical and are superseded by this acceptance report.

Proposed next small implementation: basic networked flashlight controls from Stage 2 of `Specification.md`, with independent ownership, visible replicated on/off and aim, and reconnect checks. This is planned work, not part of the accepted voice implementation.

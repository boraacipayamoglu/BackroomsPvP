# Deferred features and ideas

Updated 2026-10-25. This is our shared list of features left for later. An idea here is not permission to implement it now. Add new deferred requests here and link the relevant decision when work begins.

## Ideas explicitly left for later by Bora

| Feature | What was requested | Status / choices still needed |
| --- | --- | --- |
| Security-card access at the CCTV station | Enter/use the station with a specific security card to gain extra control permissions | Later. No card item, inventory, reader or permission tier yet. Decide acquisition, transfer/consumption and when access expires. Basic CCTV currently needs no card. |
| Remote door control | A suitably authorized station user could open/close doors | Later. Decide which doors, safety against trapping players, cooldowns and monster interactions. The current puzzle exit still follows the solved terminal. |
| Station-controlled traps | A suitably authorized station user might set up or activate traps | Optional later idea. Trap type, placement, targets, limits, counters and cost are unresolved. |
| Flashlight redesign | Change how the light works much later | Deferred after the accepted F-toggle prototype. Appearance, beam behavior and any batteries/visibility rules need a separate decision. |
| Flashlight-visible monster type | One monster type can only be seen using the flashlight | Later variant idea. Define illumination/visibility rules, feedback and type selection before implementation. It does not change the current monster. |
| Capture jumpscares | Final capture visuals/audio; even a placeholder close-up was explicitly deferred | Later. Define presentation and settings separately from the already implemented capture/rescue timing. |
| Next floors | Continue to another floor after the survivors reach the exit | Later. Floor transition, persistence and difficulty rules are unresolved. The current host start is a fresh round. |
| Possible revival of imprisoned teammates on the next floor | Prisoners may return with the team on a later floor | Idea only, not a selected revival rule. Imprisoned teammates already do not block the current survivor-team exit victory. |

## Other existing roadmap entries

These come from the design reference, rather than a new request to implement them:

| Item | Boundary before starting |
| --- | --- |
| Further shifting-wall work | The first two-layout host-button wall is implemented with occupied-area waiting and a 1.5 m route. Automatic triggers were explicitly left for later; more layouts, visual sliding and larger map changes need a separate slice and access checks. |
| Further escape/elevator presentation | The first 60-second visual escape is implemented: no speed boost, expiry defeats everyone, on-time team landing wins. Siren audio, elevator and next-floor transitions are later; do not add them implicitly. |
| Further CCTV signals | Additional sounds or interactions need their own rules. The current yellow lamp uses a shared 45-second cooldown and three-second duration. |
| Voice replay/deception | Optional design idea, not approved speech buffering. Requires explicit preferences and bounded capture, deletion and mute behavior. |
| Steam identity/lobbies/transport | Separate compatibility spike, pinned dependencies, App ID and test-account access; LAN results do not verify Steam. |
| More players or a second monster | Separate experiments after the four-player, one-human-monster prototype. AI/PvE remain outside the current scope. |
| Final art/audio/UI and combat/defense tuning | Use playtest findings; prototype geometry and settings are not final balance. |

## Current boundary

The spectator smoothness and west-wall CCTV console fixes are implemented. The current slice adds one host-controlled shifting wall with two safe doorway layouts and round reset, following the approved prototype rules. Automatic wall triggers and additional layouts remain later. Eliminated players have no station/CCTV or warning control. Security cards, remote doors and traps are recorded above for later. See `Checklist.md` for implementation/acceptance status and `Progress.md` for verification.

Current acceptance update, 2026-10-25: Bora reports all supplied current tests passed, explicitly including walls and spectator smoothness. The first enhanced-escape rules were approved with corrections: no monster speed boost and timeout defeats everyone. That timed visual slice is now implemented; its new manual check remains separate from accepted earlier tests. Automatic wall triggers, additional layouts, security-card permissions, remote doors/traps, jumpscares and next-floor work remain outside the current implemented scope.

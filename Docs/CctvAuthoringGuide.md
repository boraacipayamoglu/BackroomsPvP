# Authored CCTV coverage

Current foundation: **PUZZLE-SOURCE-v50**, arena **LIGHT-v12**. [Read-only puzzle source guide](PuzzleSourceGuide.md); earlier version/count statements below are dated checkpoints.

Latest saved foundation/presentation: **FLOOR-SLOTS-MOUNTS-v49** / arena **LIGHT-v12**. [Authored puzzle slots and mounted signs/CCTV](PuzzleSlotsAndMountsGuide.md); earlier version counts below are dated checkpoints.

Latest foundation/current room capability: **FLOOR-PROGRESS-v48**, arena **LIGHT-v12**. [Floor progress](FloorProgressGuide.md) preserves the current one-puzzle world; earlier evidence/version counts below are dated checkpoints. Use matching current clients.

Current continuous labyrinth, neutral labels and server-selected red camera blink: [LabyrinthTrialGuide.md](LabyrinthTrialGuide.md). The yellow warning remains separate.

> Radio update: B reaches survivors only in the operator’s physical sector, regardless of selected feed. Cross-sector radio is disabled. See [SameSectorRadioGuide.md](SameSectorRadioGuide.md).

Current room **LABYRINTH-CCTV-v47**; original arena **LIGHT-v12**. RoomGreybox already contains ten named fixed views and ten paired warning anchors. Controls are 1-9 and 0 for feed 10. FOV remains 50 degrees vertically, near plane 0.05 m and far plane 150 m. No new Inspector setup is needed. See [CctvCoverageGuide.md](CctvCoverageGuide.md) for the coverage table and numbered gameplay steps.

`RoomLayout.CctvCameras` and `CctvCameraSet.Owner` explicitly bind each other. The set contains ten feed records with a unique display name, a voice sector, a pose Transform and a warning-signal Transform. Feed order is independent of the three voice sectors. All twenty anchors must be distinct active owned descendants, in their declared sector, at finite heights 0.2-2.9 m with nonsingular frames. Poses need a finite normalized downward orientation. Names in the hierarchy do not control lookup; feed display names must be nonempty/unique.

The one-time Editor migration recognizes the original three poses and unmodified facility footprint before authoring the ten pairs. It preserves the original pose object identities where reused. Custom legacy data is refused without replacement. Existing ten-feed data is validated and preserved rather than regenerated. Migration-only legacy fields are not runtime fallbacks. This remains current-facility content authoring; arbitrary voice-sector counts and animated/networked cameras are separate work.

Whole-set failure denies camera selection, station entry and warning use, releases an existing operator and hides all signal presentation. Cleared outputs prevent fallback to old coordinates. Independent character spectating remains masked and muted if only a fixed camera/signal is invalid. A privacy failure still blanks remote views. Runtime lamps follow their bound signal positions; neither position nor sector is inferred from the camera index. One existing owner camera renders the selected feed; no extra listener/network object is added.

## Editing outside Play

1. Open **BackroomsPvP > Open Room Greybox**. Select **Room Session**, then its **CCTV view anchors** child.
2. Inspect the ten feed records and their paired children. Move/rotate a view or move its warning anchor. Keep the declared voice sector consistent. Renaming a Transform preserves its reference. Selected gizmos show pose direction and signal connection.
3. Run **BackroomsPvP > Checks > Run CCTV Pose Binding Checks** for malformed-data/ownership checks. **Build Windows Room Test** also checks actual scene lens/lamp clearance, subject standing space and unoccluded framing. Representative subject locations currently live in the Editor validator and development fixture; deliberate placement changes must update their independent coverage expectations.
4. Inspect the result through the survivor station, stop Play, save the scene and build matching local clients. Preserve useful blind spots. Moving a view does not move its operator's hearing.

[Verification/CctvCoverageEvidence.txt](Verification/CctvCoverageEvidence.txt) records compiled/native/Editor results. Earlier [CctvPoseEvidence.txt](Verification/CctvPoseEvidence.txt) is historical three-view evidence. Known Unity Search indexing errors and the older unconfirmed intermittent startup/rejoin issue are not claimed fixed. Fresh listening, four-friend balance and 1440p/120 FPS remain pending.

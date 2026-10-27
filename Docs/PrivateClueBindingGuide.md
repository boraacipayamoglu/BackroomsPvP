# Explicit private-clue binding

Current room content uses **COMM-DEFINITION-v37**; original arena **LIGHT-v11**. CCTV privacy now follows a saved scene reference instead of finding a globally named clue object. Default boards, terminal, hidden surfaces, feed controls, spectator rules and voice permissions are preserved. The supplied scene needs no new Inspector setup or manual acceptance gate.

The RoomTestRun's **Private Clues** reference identifies the current two-text clue group. The terminal's translation label must belong to that group, and both group and terminal must belong to the run's scene. Privacy includes descendant renderers from the bound group and terminal, as before. Missing/inactive/foreign/incomplete data fails preparation without an old-name fallback. Release restores each owned renderer's previous layer and shadow state.

## Optional Unity authoring steps

1. Stop Play mode and choose **BackroomsPvP > Open Room Greybox**.
2. Select **Room test completion** and inspect RoomTestRun's **Private Clues** reference. It already points to the existing clue group; the terminal and translation references are also supplied.
3. Keep the referenced group active in the same scene, with its two prototype TextMesh clues and the terminal's translation label inside it. Keep private display renderers under the bound group or terminal. Root renaming is supported; repeated setup preserves that reference and creates no replacement group. Other puzzle authoring checks retain their existing label contracts.
4. Save authored changes. **Run Private Clue Binding Checks** runs isolated definition/privacy-ownership checks. **Build Windows Room Test** also validates the saved binding and repeated setup. Existing malformed authored data must be repaired explicitly.
5. Use normal Editor Play mode and matching local clients. Saved asset/runtime changes stale the launcher receipt; unchanged Play sessions reuse the checked client. See [LocalPvpTestGuide.md](LocalPvpTestGuide.md).

Privacy is prepared for the run's network lifetime. This change does not introduce dynamically replicated clue replacement. Normal players keep their ordinary world view; station/spectator cameras retain their existing masks. If privacy preparation fails, existing remote-view logic shows no scene. This is normal-client presentation, not secrecy from a modified client or trusted host.

## Repeatable engineering checks

```powershell
.\Scripts\Test-ClueBinding.ps1 -SessionTrace
.\Scripts\Test-ClueBinding.ps1 -NetworkConditions -SessionTrace -Port 8211
```

Each uses four real local players and 43 commands. It checks the original root, a renamed root with an empty old-name decoy, actual station cameras and GPU redaction, eliminated first-person targets, layer/shadow ownership and disconnect/rejoin/rehost. No microphone or second computer is required. Use matching development builds and run suites sequentially.

See [ClueBindingEvidence.txt](Verification/ClueBindingEvidence.txt) for final compilation, rendered checks, compatibility and known limitations. Existing physical listening/feel/group balance and 1440p/120 FPS acceptance remain separate.

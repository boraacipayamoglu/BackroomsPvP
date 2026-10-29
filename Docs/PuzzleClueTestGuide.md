# First clue and translation check

**Current FACILITY-v42 layout:** The symbols are in Records; the key is in northern Relay. See [FacilityLevelGuide.md](FacilityLevelGuide.md) for current locations and Unity steps; earlier milestone descriptions remain below.

Historical fixed-clue handoff. The current PUZZLE-v9 scene changes the translation key each restart; 7427 is no longer a universal answer. Use [PuzzleMappingTestGuide.md](PuzzleMappingTestGuide.md) for the current check. The text below preserves the original accepted fixture.

This slice adds two fixed, world-space boards. It is a readability and information-flow test, not a complete puzzle. No E interaction is needed on these boards. The old E test panel remains available.

1. Open Unity and wait for compilation. Exit Play mode if necessary.
2. Choose **BackroomsPvP > Open Room Greybox**, then **Play > Host**. No Inspector setup or new download is required.
3. In Room 1, look at the board on the wall opposite the ROOM 1 sign. Read its four symbols from left to right.
4. Walk into Room 2 and find the translation board on the same side. Translate the symbols while preserving their order; repeated symbols must give repeated digits.
5. Confirm that both boards are readable, remain available when you walk away and return, and are hidden by the intervening walls. Stop and rehost: this fixed exercise should remain the same.

Expected translation for this development fixture: **7427**. Neither in-game board displays the complete solution. The user accepted both boards on 2026-10-21. The next slice now adds Room 3 input; see `CodeTerminalTestGuide.md`. Exit unlocking remains later work.

One Editor instance is enough. Later, players can occupy separate stations to test communication, but this slice adds no replicated changing state and needs no second-computer test. Static clues are included in the scene; old standalone executables will not contain them.

Provisional rules approved 2026-10-21: rooms remain open, there are no assigned stations, another survivor can take over, and clues/progress persist when a player becomes unavailable. Capture, elimination and puzzle-progress systems are not implemented by this slice. Future round/disconnect outcomes still need their own definition.

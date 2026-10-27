# Station-controlled CCTV warning lamps

Current room protocol: **COMM-DEFINITION-v37**. Bora accepted the original lamp behavior on 2026-10-24. The current **free-survivor station operator** uses R/button to flash the selected room for three seconds. Anyone with sight of the lamp, including the monster, can see it. All operators share the 45-second cooldown; leaving/reentering or changing operator does not clear it. A new round resets it.

Eliminated players spectate characters and cannot use this control. Station access requires no security card in this slice. There is no warning sound or automatic monster tracking.

Follow [CctvStationTestGuide.md](CctvStationTestGuide.md) for the current numbered Editor/local-client check and `Scripts/Test-CctvStation.ps1` for the automatic station/warning/spectator test. The old `-Warnings` switch is retained as an alias for the revised station suite. Historical warning evidence remains in `Verification/CctvWarningEvidence.txt`; current results are in `Verification/CctvStationEvidence.txt`.

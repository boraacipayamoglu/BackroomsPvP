# Initial performance target

Bora selected **1440p at 120 FPS** on 2026-10-26 for the current Windows reference PC. Use standard **2560 × 1440** output, with a nominal **8.33 ms frame budget**, measuring standalone host and client separately. This is a target, not an achieved benchmark. Four local game windows and headless functional fixtures do not establish performance acceptance.

Read-only Windows hardware snapshot on 2026-10-26:

- CPU: AMD Ryzen 5 7600X, 6 cores / 12 logical processors.
- Enumerated GPUs: NVIDIA GeForce RTX 5070 and integrated AMD Radeon(TM) Graphics. The adapter actually used by a rendered game still needs verification.
- OS-reported memory: 31.1 GiB. This is the reported value, not a new installed-capacity measurement.
- Reported driver versions: NVIDIA `32.0.16.2101`, AMD `32.0.11024.2`.

No driver, Windows power setting, project quality setting, physics/input tick rate, display refresh or sensitivity was changed. Current functional test windows retain their test sizes/frame caps.

Turn **Limit to 120 FPS** off before a measurement ([how the button works](LocalPvpTestGuide.md#limit-the-frame-rate)). While it is on, the bottom-left panel says **limited to 120 FPS**.

A later representative baseline should record selected GPU, rendered resolution, build/quality/vsync settings, host/client role, participant/load arrangement, CPU/GPU frame time, frame-time percentiles, allocations and memory over repeated rounds. Agree detailed percentile/load acceptance from that baseline rather than invent thresholds now. Separate render FPS from network delay and movement interpolation. No benchmark, four-player performance acceptance or final-art performance claim has been made.

# Initial project inspection

Inspected 2026-10-18; handoff updated 2026-10-19.

## Found project

`C:\Users\Bora\Documents\Codex\Backrooms\Backrooms` already contained a Unity project. `Assets/Readme.asset` identifies the URP Empty Template. No new project or Editor installation was necessary.

| Evidence | Initial value |
| --- | --- |
| ProjectSettings/ProjectVersion.txt | 6000.6.6f1; revision d20c9ac777da |
| URP | 17.6.0 |
| Input System | 1.20.0; new Input System only |
| uGUI | 2.6.0 |
| Unity Version Control package | 2.13.6 |
| Rider integration | 3.0.40 |
| Visual Studio integration | 2.0.28 |
| Product name | Backrooms |
| Scene | Assets/Scenes/SampleScene.unity |
| Scene content | Main Camera, Directional Light, Global Volume |
| Existing custom C# | Template Readme and ReadmeEditor only |
| Networking / Steam | None installed |
| Run in background | Disabled |
| Enter Play Mode | Domain reload disabled |
| Local source control | No Git repository detected |

The configured Standalone quality setting referenced `Assets/Settings/PC_RPAsset.asset`; URP was configured even though the default render-pipeline field in GraphicsSettings was null. Windows standalone build support and the exact Editor were already installed.

The only clarification required for this slice was whether the first two-computer test would use the LAN or the Internet. The user confirmed **same local network**. No Editor-version, template, package, Steam-account or gameplay-detail questions were needed to begin.

## Changes made for this slice

| Files | Purpose |
| --- | --- |
| Packages/manifest.json and packages-lock.json | Pin and resolve NGO 2.13.3 and Unity Transport 2.6.0; Mathematics resolves to the Editor's built-in 1.4.0 |
| Assets/BackroomsPvP/Runtime/LanSession.cs | Host/join panel, IPv4/port validation, protocol approval, four-slot admission, distinct spawns, disconnect messages |
| Assets/BackroomsPvP/Runtime/LanPlayer.cs | Owned input/camera, validated server movement, replicated transform and stale-input stop |
| Assets/BackroomsPvP/Runtime/LanSmokeProbe.cs | Explicitly enabled development integration checks; inert in normal play |
| Assets/BackroomsPvP/Editor/LanPrototypeBuilder.cs | Reproducible scene/prefab creation, prefab-ID check and Windows build menu |
| Assets/BackroomsPvP/Scenes, Prefabs, Materials | Small walled scene, orientation marker, cyan player prefab and URP materials |
| ProjectSettings/ProjectSettings.asset | Product name BackroomsPvP; run in background enabled |
| ProjectSettings/EditorBuildSettings.asset | Add the test scene first; preserve the template scene entry |
| Docs | Specification, design, decisions, current plan, inventory, test guide and progress |

Unity generated `.meta` files and updated its project cache. During import/build it also reserialized the existing `PC_RPAsset.asset` and `UniversalRenderPipelineGlobalSettings.asset`; their initial hashes differ afterward. Their original contents were not snapshotted, so no field-by-field before/after claim is made. The original SampleScene and other original assets match their initial hashes.

Baseline copies of the original manifest, lock file, player settings, build settings and Editor settings, plus original asset hashes, were retained in this chat's `work/baseline` folder. The project directory was not moved. Full resolved versions appear in `Package-Inventory.md`.

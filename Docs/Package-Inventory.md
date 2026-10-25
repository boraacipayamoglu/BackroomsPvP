# Installed package inventory

Read from Packages/manifest.json and Packages/packages-lock.json on 2026-10-19 after Unity resolved the networking additions. Unity 6000.6.6f1 (d20c9ac777da).

Foundation review correction, 2026-10-26: the Transport row below already correctly lists **6.6.0**, source `builtin`. The manifest requests **2.6.0**, while the current lockfile and installed PackageCache metadata report **6.6.0**. Older prose elsewhere used the requested version as if it were installed. No package was changed for this correction; use resolved versions when recording future build evidence.

| Package | Resolved version | Direct manifest dependency | Source |
| --- | --- | --- | --- |
| com.unity.burst | 2.0.0 | no | builtin |
| com.unity.collab-proxy | 2.13.6 | yes | registry |
| com.unity.collections | 6.6.0 | no | builtin |
| com.unity.ext.nunit | 2.1.0 | no | builtin |
| com.unity.graph-authoring | 1.0.0 | no | builtin |
| com.unity.ide.rider | 3.0.40 | yes | registry |
| com.unity.ide.visualstudio | 2.0.28 | yes | registry |
| com.unity.inputsystem | 1.20.0 | yes | registry |
| com.unity.mathematics | 1.4.0 | no | builtin |
| com.unity.modules.accessibility | 1.0.0 | yes | builtin |
| com.unity.modules.adaptiveperformance | 1.0.0 | yes | builtin |
| com.unity.modules.ai | 1.0.0 | yes | builtin |
| com.unity.modules.androidjni | 1.0.0 | yes | builtin |
| com.unity.modules.animation | 1.0.0 | yes | builtin |
| com.unity.modules.assetbundle | 1.0.0 | yes | builtin |
| com.unity.modules.audio | 1.0.0 | yes | builtin |
| com.unity.modules.cloth | 1.0.0 | yes | builtin |
| com.unity.modules.director | 1.0.0 | yes | builtin |
| com.unity.modules.hierarchycore | 1.0.0 | no | builtin |
| com.unity.modules.imageconversion | 1.0.0 | yes | builtin |
| com.unity.modules.imgui | 1.0.0 | yes | builtin |
| com.unity.modules.jsonserialize | 1.0.0 | yes | builtin |
| com.unity.modules.particlesystem | 1.0.0 | yes | builtin |
| com.unity.modules.physics | 1.0.0 | yes | builtin |
| com.unity.modules.physics2d | 1.0.0 | yes | builtin |
| com.unity.modules.physicscore2d | 1.0.0 | yes | builtin |
| com.unity.modules.screencapture | 1.0.0 | yes | builtin |
| com.unity.modules.subsystems | 1.0.0 | no | builtin |
| com.unity.modules.terrain | 1.0.0 | yes | builtin |
| com.unity.modules.terrainphysics | 1.0.0 | yes | builtin |
| com.unity.modules.tetgen | 1.0.0 | yes | builtin |
| com.unity.modules.tilemap | 1.0.0 | yes | builtin |
| com.unity.modules.timelinefoundation | 1.0.0 | yes | builtin |
| com.unity.modules.ui | 1.0.0 | yes | builtin |
| com.unity.modules.uielements | 1.0.0 | yes | builtin |
| com.unity.modules.umbra | 1.0.0 | yes | builtin |
| com.unity.modules.unityanalytics | 1.0.0 | yes | builtin |
| com.unity.modules.unitywebrequest | 1.0.0 | yes | builtin |
| com.unity.modules.unitywebrequestassetbundle | 1.0.0 | yes | builtin |
| com.unity.modules.unitywebrequestaudio | 1.0.0 | yes | builtin |
| com.unity.modules.unitywebrequesttexture | 1.0.0 | yes | builtin |
| com.unity.modules.unitywebrequestwww | 1.0.0 | yes | builtin |
| com.unity.modules.vectorgraphics | 1.0.0 | yes | builtin |
| com.unity.modules.vehicles | 1.0.0 | yes | builtin |
| com.unity.modules.video | 1.0.0 | yes | builtin |
| com.unity.modules.wind | 1.0.0 | yes | builtin |
| com.unity.modules.xr | 1.0.0 | yes | builtin |
| com.unity.netcode.gameobjects | 2.13.3 | yes | registry |
| com.unity.nuget.mono-cecil | 1.11.6 | no | registry |
| com.unity.profiling.core | 1.0.3 | no | registry |
| com.unity.render-pipelines.core | 17.6.0 | no | builtin |
| com.unity.render-pipelines.universal | 17.6.0 | yes | builtin |
| com.unity.render-pipelines.universal-config | 17.6.0 | no | builtin |
| com.unity.searcher | 4.9.5 | no | registry |
| com.unity.shadergraph | 17.6.0 | no | builtin |
| com.unity.test-framework | 1.8.0 | no | builtin |
| com.unity.test-framework.performance | 6.6.0 | no | builtin |
| com.unity.transport | 6.6.0 | yes | builtin |
| com.unity.ugui | 2.6.0 | yes | builtin |

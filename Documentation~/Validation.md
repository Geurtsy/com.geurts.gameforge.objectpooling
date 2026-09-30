# Validation — Object Pooling 0.4.0

## Audio-owned FMOD migration

Unity 6000.6.3f1 Git candidates: Object Pooling `7114c0725e6361ef7e8c6dc0519167dc8f512bfc`, God 0.24.0 `c379785cc90797eb52c638d45f9cc8041644ef5b` and Audio 0.5.0 `a67c0caae9ea4c69655a7a64611c8ac10c3f1bcd`. Subsequent release edits are documentation only.

The combined background suite passed 98 tests with zero failures/skips. Pooling now accepts God-only lifecycle/completion participants alongside existing local interfaces; six completion-state cases cover waiting, running, pause, completed, failure and unknown values. The old prefab component resolves in Audio with its original GUID and serialized fields. Explicit Audio setup preserves foreign settings and enable state, adds a component once and supports Undo.

The real child-component FMOD probe passed 121 checks in Editor Play and a Windows x64 IL2CPP High-stripping player. It covers combined particle/event completion, pause/resume, generation-safe reuse, 100 cycles, forced return, Audio-owned cleanup and unrelated native-instance preservation. The build succeeded with zero errors and 601 warnings; the muted player succeeded. An atomic UPM package migration passed exact Git/version readback and unchanged scene/settings checks. The separate FMOD package and its catalogue entry are retired; the adapter and reproduction harness now belong to Audio.

Evidence is retained at `.local/AudioPooling/Evidence` in the integration workspace. Core package metadata and assemblies retain God as the sole mandatory Geurts peer. No desktop control, new native Audio layout acceptance, listening or device-loss validation is claimed.

## Historical Object Pooling 0.2.1 validation

## Current release continuation

Tested candidate: `a9bf3c3733b6e81529ca32cb1048a45727378eba`; God 0.20.0 `ac5136fcf617fc69e43972a64132a537452ace9a`; Scene Loading 0.2.1 `51f69d26f3b3682546a5dd22f28e95e0e6d568c1`. Every Geurts dependency resolves from Git; source checkouts are never installed as local folders.

Unity 6000.3.24f1, Windows x64, Odin Inspector 4.0.2.4, Quantum Console 2.6.7, Input System 1.20.0, Test Framework 1.6.0. The core fixture has no Audio, Diagnostics or FMOD. The optional fixture uses locally licensed FMOD Unity 2.03.14 and synthetic banks; no commercial asset is published.

- Editor regression: **179 passed, 0 failed, 1 skipped** out of 180. The existing Scene Loading symlink case needs an unavailable Windows privilege. All four reload combinations passed the real runtime probe with **61 checks** per Editor execution.
- New cases cover returned/disposed audio permissions, stale cleanup, external lifetime cancellation, real 2D/3D impact thresholds, motion/reset/property preservation, selected child pose/activity, trails, raw unload and Unity Undo.
- Windows Mono development/Low: build succeeded with 0 errors and 0 warnings; hidden player exited 0 and passed **61/61 checks**. Calibrated GC.Alloc found zero events across 10,000 warmed core cycles (43.555 ms); cold activation was 10.021 ms. These scoped synthetic timings exclude native frame/physics work and caller closures.
- Windows IL2CPP nondevelopment/High: build succeeded with 0 errors and 0 warnings; hidden player exited 0 and passed **60/60 functional checks**. Its allocation marker failed calibration and was correctly reported unavailable rather than counted as a pass.
- Optional FMOD 2.03.14: **5/5 Editor tests**, including **117 real Play checks** for bank-backed combined completion, pause, reuse, stale generations, 100 cycles and resource ownership. Its Windows IL2CPP nondevelopment/High player also passed **117/117 checks**, build 0 errors/warnings and player exit 0. Output was muted; no audible review is claimed.

For current reproduction, run `Tools~/Validation/New-ValidationProject.ps1` with a locally licensed template, a nonexistent Destination, and immutable HTTPS Git URLs ending in exact 40-character commits for GodSource, PoolingSource and SceneLoadingSource. Local sources and moving refs are rejected. Run the Unity commands below against that isolated project. Exact package locks, XML, logs and reports remain under the integration workspace's `.local/PoolingReleaseValidation` and `.local/PoolingFmodReleaseValidation` directories.

The first long-path FMOD fixture import logged unrelated Unity 2D tooling asset-path failures; package compilation and subsequent Editor/player behavior succeeded. Full raw logs retain those environment details.

No desktop interaction was performed in this continuation. Historical normal/narrow dark-host review does not establish docked/light/high-DPI or all native input states. Broad content combinations, game-specific reset hooks and full subsystem memory profiling require consumer fixtures. This pre-1.0 preview makes no universal allocation or complete visual-certification claim.

## Historical 0.2.0 evidence

# Validation — Object Pooling 0.2.0

## Scope and environment

Local, unpublished source: Object Pooling 0.2.0, God 0.16.0 and optional Scene Loading 0.2.0. The live project, its package pins, scenes, settings, Build Profile, selected documentation and game-design content were not changed. All generated assets use Unity Editor APIs in projects carrying `OBJECT_POOLING_VALIDATION_ONLY.txt`.

Unity 6000.3.24f1; Windows x64; Odin Inspector 4.0.2.4; Quantum Console 2.6.7; Intel Core i7-13650HX; Windows 11 build 26200. The core fixture contains no Diagnostics, Audio, networking framework or FMOD implementation. Scene Loading is installed for the final cooperative tests but disabled as a runtime brick. Earlier core-only compilation/tests ran with God as the only Geurts dependency.

Raw local evidence is in the sibling `Evidence` directory. It includes machine-specific paths and must not be published wholesale. Licensed plugins and built players are excluded from package source.

## Recorded checks

| Surface | Actual result | Evidence and limits |
|---|---|---|
| Editor regression and real Play sessions | 174 total: 173 passed, 0 failed, 1 skipped | `FinalEditor4.xml`; core pooling, existing Scene Loading suite and all four domain/scene reload combinations. The existing symlink preservation case cannot run because Windows does not grant symbolic-link creation (error 1314). |
| Earlier starter baseline | 2 passed, 1 environment failure | A no-graphics run could not create the native window. Subsequent runs use graphics and pass the window checks. |
| Native Editor UI | Normal and 380-point floating windows inspected on dark host at pixelsPerPoint=1 | `Visual/Normal.png`, `Visual/Narrow.png`, `Visual/NarrowDraft.png`. Create/cancel, required-prefab feedback, scrolling, focus and readable controls observed. Fixed an Odin parent-group error, duplicate-reference presentation, long labels and wrapping paths. Docking attempts moved the floating window without docking; docked/light/high-DPI variants remain unverified. |
| Preview cleanup | Passed | Explicit reuse/capacity plus close and constructor-failure scene-count tests. Arbitrary custom hooks/audio intentionally require Play validation. |
| Windows Mono | Final result recorded below | Shared Windows platform profile, development, Low stripping, .NET Standard. |
| Windows IL2CPP | Final result recorded below | Shared Windows platform profile, nondevelopment, High stripping, .NET Standard. |
| FMOD optional integration | Compiled; 2/2 failure-boundary tests passed | Core absence is verified independently. Studio application presence alone is not Unity integration/bank evidence. |

Tests discovered and corrected null-identifier lookup, immediate Edit Mode destruction accounting and preview failure disposal. A transfer test initially attempted to escape a deliberately single-scene preview; it was replaced with a preview-boundary assertion and real runtime owner-transfer checks. Native Awake/OnEnable behavior is verified in Play/player execution, not inferred from preview callbacks.

## Acceptance traceability

The handoff's T01–T84 identifiers are requirements, not an automatically passing test count. The following records the exercised scope and remaining variants.

| Handoff cases | Evidence or remaining limitation |
|---|---|
| T01–T05 | Defaults/reference/authoring source; numeric/nonfinite/missing identity, prefab/scene template, independent definitions and duplicate-ID tests. |
| T06–T12 | Capacity-one, nested reservation, duplicate/stale return, epoch and destroyed-instance tests. No fabricated allocation/Instantiate failure injection. |
| T13–T20 | Initializer return/destroy/stop, cleanup reentrancy, external destruction/disable, main-thread failure, explicit hook order, real Awake/OnEnable player checks and simulated generation exhaustion. Separate runtime destruction-frame timing has less coverage than preview immediate destruction. |
| T21–T28 | Shared preparation budgets and producer deduplication, waiter cancellation, first-use/explicit modes, close/cancel/reopen and real 100/1000 preparations. Millisecond budget is checked between creations; no hard per-Instantiate deadline is claimed. |
| T29–T35 | Total shrink floor including active stock, zero floor/no oscillation, selected clocks and immutable snapshots. Dedicated oldest-idle ordering and shrink-time profiling remain to be measured. |
| T36–T45 | Scaled/unscaled and zero expiry, empty/failed/paused completion, all/first aggregation; real finite particles plus owned paused/resumed AudioSource. Delayed/child/loop particle variants and audible output have not all been separately exercised. |
| T46–T48 | Optional FMOD status below; no-FMOD core compilation and players provide absence evidence. |
| T49–T51 | Real 2D/3D allowed/disallowed trigger contact tests. Collision impact thresholds, child-collider multiplicity, tag and owner-ignore combinations still need dedicated physical scenarios. Filtering never creates global ignore pairs. |
| T52–T57 | Inactive initializer pose/scale, cleanup failure retirement, source-prefab byte preservation and compiled gameplay reset examples. Full body-type/trail/shared-material scenario matrix remains unverified. |
| T58–T63 | Real independent additive scenes, persistent stock identity, Keep Active survival, owner transfer and incompatible-parent validation. Dedicated raw-unload and unexpected-reparent scene scenarios remain. |
| T64–T70 | Core-only earlier checks; required real Scene Loading readiness/native unload; existing scene-preservation regression suite; all four reload configurations; disable/re-enable; local adapter reservation/cancellation/defer. Same-scene-multiple-load and new pooling-specific dirty/untitled Play copies are not independently claimed. |
| T71–T78 | Read-only window, explicit unique create/duplicate/source preservation, native cancel, isolated preview cleanup; JSON store reuse and real Resources player inclusion. Complete UI Undo/concurrent-file-change and all skins/scales/docking scenarios remain. Samples compile in the fixture; Package Manager sample-import UI is not separately exercised. |
| T79–T81 | Optional registrations and Developer command metadata use existing God policy; no fallback bypass. No real Diagnostics-present command-console session or package-remove/update-from-starter install run was performed. |
| T82–T84 | Player/performance records below; core-only source/test evidence and dependency audit. Fresh published installation cannot be tested before publication. |

These limits prevent marking the entire release acceptance matrix complete. They do not mean the listed implementation surfaces are absent.

## Historical 0.2.0 reproduction (superseded)

1. Use Unity 6000.3.24f1 with Windows Mono and IL2CPP modules. Keep the live project closed to this workflow; use a new destination directory.
2. Run the current Git-only builder with the parameters described above. The former local-package development workflow is unsupported.
3. For the core-only FMOD absence run, use a licensed template without FMOD; the final tested core fixture predates its live installation. Optional FMOD checks use a separate fixture with its real integration.
4. Run Unity with `-batchmode -projectPath <fixture> -executeMethod ObjectPoolingValidationSetup.Setup -quit -logFile <setup.log>`. Do not use `-nographics` for native-window tests. Setup creates scenes/prefabs through Editor APIs and explicitly selects Input System in this fixture.
5. Run `-batchmode -projectPath <fixture> -runTests -testPlatform EditMode -testResults <results.xml> -logFile <tests.log>`. Omit `-quit` with the test runner. This includes four real Enter/Exit Play tests. Their fixture timeout is 120 seconds each.
6. Run `-batchmode -projectPath <fixture> -executeMethod ObjectPoolingValidationSetup.BuildMono -quit -logFile <mono-build.log>`, then run sibling `Evidence/Mono/ObjectPoolingProbe.exe -batchmode -poolReport <mono-runtime.txt> -logFile <mono-player.log>`. Require process exit zero and `PASS` in the fresh report.
7. Repeat with `ObjectPoolingValidationSetup.BuildIL2CPP` and `Evidence/IL2CPP/ObjectPoolingProbe.exe`. The method explicitly sets nondevelopment High stripping and the two fixture scenes; it does not rely on the currently selected profile.
8. Native review: open only the fixture and invoke `ObjectPoolingVisual.Open`; inspect actual controls and screenshots. Its helper reads `Library/ObjectPoolingVisualCommand.txt` commands `normal`, `narrow`, `quit` only in the marked fixture.

The player warm measurement isolates 10,000 already-prepared core spawn/return/scheduler cycles with detailed logging off and synthetic scheduler boundaries. It excludes caller closure allocation, frame scheduling, rendering, physics, AudioSource/FMOD, Editor inspection formatting and growth. It is not a whole-game allocation or frame-time claim. Cold binding/first activation and 100/1000 spread preparation report separate costs.

## Windows and performance evidence

- Final calibrated **Mono development/Low** build: succeeded with 0 build errors and 0 build warnings; **45/45 runtime checks passed** (`BuildMonoCalibrated.log`, `BuildMono.txt`, `Mono/RuntimeCalibrated.txt`, `Mono/PlayerCalibrated.log`).
- **IL2CPP nondevelopment/High** built successfully with 0 errors and 0 warnings and passed the runtime scenarios (`BuildIL2CPPFinal.log`, `IL2CPP/RuntimeFinal.txt`). Its original allocation assertion is superseded by the calibrated instrument; do not interpret its zero managed-byte value as measured bytes. The final calibrated nondevelopment run passed **44/44 functional runtime checks** (`BuildIL2CPPCalibrated.log`, `IL2CPP/RuntimeCalibrated.txt`, `IL2CPP/PlayerCalibrated.log`); allocation instrumentation correctly reports unavailable and makes no allocation assertion. Its warm loop took 25.180 ms and cold first activation 1.097 ms.
- Mono's known 4096-byte allocation produced **one GC.Alloc sample**, while `GC.GetAllocatedBytesForCurrentThread` did not detect it. Therefore managed-byte values from earlier reports are invalid measurements and explicitly superseded. Unity's calibrated main-thread GC.Alloc recorder observed **0 allocation events across 10,000 warmed core cycles**, taking **57.903 ms** in that run. This is a scoped synthetic-loop result, not whole-frame or game performance.
- Cold scope/clone/binding/first activation took **11.456 ms** on that Mono run. Managed bytes are unavailable. Spread preparation created 100 objects in 25 frames/7.305 ms elapsed, and 1000 objects in 334 frames/57.009 ms elapsed, with the shared 4-creations/2-ms budget. Batch-mode frames are uncapped; these elapsed times are not a gameplay frame-rate promise.
- No pool-native-memory, all-subsystem memory, shrink-cost, audio/FMOD allocation or GPU-memory measurement is claimed.

The allocation recorder follows Unity's documented [current-thread ProfilerRecorder example](https://docs.unity.com/en-us/engine/6000.6/script-reference/unity/profiling/profilerrecorderoptions/collectonlyoncurrentthread), compiled against the actual installed Unity 6000.3.24f1 API. A positive control is mandatory before accepting a zero sample count. Release players that expose no calibrated allocation marker/counter report that limit instead of passing an allocation assertion.

## Optional FMOD evidence

A fresh inventory found **FMOD Unity 2.02.35** after creation of the no-FMOD core fixture. A separate project created by `New-ValidationProject.ps1` copied the locally licensed plugins, resolved the optional source package and passed **2/2 Editor failure-boundary tests** (`FmodTests.xml`). Initial compilation found an ambiguous STOP_MODE; explicit Studio qualification fixed it. This also exercises the supplied fixture-builder script from a nonexistent destination.

Successful event playback is blocked by missing compatible bank/event fixtures: the inspected settings have no source-bank path, master banks or banks-to-load, and installed Studio 2.03.14 differs from the Unity integration 2.02.35. No live FMOD settings or binaries were changed. See the optional integration guide for the exact test boundary and reproduction.

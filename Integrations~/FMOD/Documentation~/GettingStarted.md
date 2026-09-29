# Optional FMOD integration 0.1.0 — unpublished source

Requires Object Pooling 0.2.0, God 0.16.0, licensed Odin Inspector/Quantum Console, and the separately installed FMOD Unity integration. The adapter assembly compiles against the inspected **FMOD Unity 2.02.35**. The core package does not reference FMOD.

Install this folder's package.json explicitly with Package Manager after installing FMOD. Use your game's existing audio setup to load compatible banks. Add ObjectPoolFmodCompletion to a project prefab, choose its EventReference, and add that behaviour to the definition's Completion Sources. Enable Return On Completion. The adapter owns only its created event instance; it does not load banks, create an Audio service, route global buses, or stop unrelated events.

Each pool preparation captures the current lease and clears prior playback. Play and SetPaused accept only that exact lease. Completion checks event validity, pause and playback state separately; WAITING, PAUSED and FAILED are not natural completion. Returning/disposal stops and releases only the owned instance. Core all-participant completion can combine this participant with selected particles. Use a bounded lifetime or explicit return for intentionally looping events.

## Actual validation

A fresh dependency check found the live FMOD integration after the initial core-only fixture was created. It was copied into a **separate isolated project** using the supplied validation-project builder; no live settings or audio project were changed. Compilation exposed the ambiguous FMODUnity/Studio STOP_MODE name; the adapter now explicitly qualifies the Studio enum.

Two Editor tests pass against the actual 2.02.35 assemblies/native integration: unconfigured-event start fails distinctly, and invalid-handle/stale-generation polling cannot report natural completion. These are failure-boundary tests; they do not prove successful event playback.

**Remaining blocker:** the inspected FMOD Unity settings have no source-bank path, master banks, banks-to-load or playable event-bank fixture. Installed FMOD Studio is 2.03.14, while Unity's integration is 2.02.35. Supply banks authored for the compatible runtime, or deliberately align versions in an isolated project, before certifying real playback/pause/stop, particle-plus-FMOD completion and IL2CPP event/resource lifetime. Do not silently upgrade the live integration to resolve this mismatch.

Reproduction: create a separate fixture with `Tools~/Validation/New-ValidationProject.ps1`, add this local package to its manifest and testables, then run Unity `-batchmode -projectPath <fixture> -runTests -testPlatform EditMode -testFilter Geurts.GameForge.ObjectPooling.FMOD.Tests -testResults <results.xml> -logFile <log>`. No bank or licensed binaries are included here. Local evidence is `Evidence/FmodTests.xml` and `Evidence/FmodTests.log`.

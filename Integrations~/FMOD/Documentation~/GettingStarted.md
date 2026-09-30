# Optional FMOD integration 0.2.0

Requires Object Pooling 0.3.0, God 0.20.0, Unity 6000.6.3f1, licensed Odin Inspector/Quantum Console and separately installed **FMOD Unity 2.03.14**. Core pooling has no FMOD dependency.

Install this optional Git subpackage explicitly after its prerequisites using the exact published source from the brick catalogue. The package is stored at `Integrations~/FMOD` in the Object Pooling repository.

Use the game's existing audio setup, including the optional Geurts Audio bank-preparation API when installed, to load compatible banks before spawning. Add ObjectPoolFmodCompletion to a project prefab, select an EventReference, put that behaviour in the definition's Completion Sources and enable Return On Completion. The adapter owns only its created event; it does not load banks or control global buses.

Preparation captures the current lease. Play and SetPaused accept only that prepared generation. Returning or disposing stops/releases its owned instance and invalidates permission to restart playback. Stale cleanup does not clear a newer generation. Validity, pause and playback state are checked separately; waiting, paused, starting and failed events are never natural completion. Use lifetime or explicit return for looping content.

## Background validation

Unity 6000.3.24f1 with actual FMOD Unity 2.03.14 and synthetic event banks: **5/5 Editor tests passed**, including an actual Play session with **117 checks**. The probe exercises paused FMOD with completed particles, natural and forced completion, stale-generation cleanup/pause, same-clone reuse, 100 real pooling cycles with zero remaining event instances, preservation of an unrelated playing event and service shutdown. The Windows x64 IL2CPP nondevelopment/High build had zero errors/warnings and its hidden player exited zero with **117/117 checks passed**. Native output is muted in the fixture; this is playback-state/resource evidence, not audible review.

The earlier 2.02.35 bank mismatch is resolved by using the explicitly isolated current-version fixture. No live FMOD settings, banks or package pins are changed, and no licensed binaries are published. Core absence is independently validated with no FMOD installed.

## Reproduce

Create a marked isolated project using the root Tools~/Validation/New-ValidationProject.ps1 with immutable God, Pooling and Scene Loading Git commits. Add this subpackage at the same Pooling commit and include it in testables. Copy the three explicit Tools~/Validation source files from this optional package into the fixture runtime/Editor/test assemblies, adding its assembly and FMODUnity references. Copy compatible synthetic banks into Assets/StreamingAssets/PoolingFmodBanks. The probe expects event:/Geurts/Interface/ValidationTone and event:/Geurts/Ambience/ValidationLoop; provide equivalent synthetic fixture content if reproducing elsewhere.

Run FmodPoolingSetup.Setup through Unity batchmode, then EditMode tests with filter `Geurts.GameForge.ObjectPooling.FMOD.Tests;FmodPoolingPlayTests`. The fixture is guarded by OBJECT_POOLING_VALIDATION_ONLY.txt and generates assets through Unity Editor APIs. Windows builds use ObjectPoolingValidationSetup.BuildIL2CPP; launch the resulting player with `-batchmode -poolFmodReport <report> -logFile <log>` and require exit zero plus PASS. Keep fixture assets, licensed tools and builds out of the public source repository.

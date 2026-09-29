# Geurts Game Forge Object Pooling

**Version:** 0.2.0 (local implementation, unpublished) · **Package:** com.geurts.gameforge.objectpooling · **Unity:** 6.3 LTS (6000.3)

Reusable prefab pools with hard capacity limits, generation-bound leases, inactive preparation, controlled growth/shrinking, scene ownership, automatic returns and explicit gameplay reset hooks. The existing Forge window now authors Object Pool Objects, catalogues and scene declarations, shows live counters and offers an isolated preview.

## Requirements and installation

Use **God 0.16.0**, licensed **Odin Inspector** and **Quantum Console**, plus the Unity modules declared in package.json. God is the sole required Geurts brick. Scene Loading, Diagnostics, Audio, networking frameworks and FMOD are optional. Commercial assets are not redistributed.

This source version has not been published or catalogued. For isolated development, install the matching local God package and this root package.json with Package Manager's **Install package from disk**. Install the matching local Scene Loading 0.2.0 source only when testing optional readiness/unload cooperation. Do not point a live project at provisional releases or treat a catalogue refresh as an upgrade.

## First use

Open **Tools > Geurts Game Forge > Object Pooling**. Create a catalogue below a project Resources folder, select it, choose **Create New**, assign a prefab, review the preset and explicitly save the definition. Add the definition to its intended scene with **Add Scene Pool Configuration**. Opening the window or cancelling a draft writes nothing. The menu remains available while the runtime brick is disabled.

Enable Object Pooling in God and enter Play Mode. Call `ObjectPoolingRuntime.TrySpawn(definition, request, out lease)` with an explicit owner scene; handle its structured result. Return the captured lease with `ObjectPoolingRuntime.Service.TryReturn(lease)`. Accepted returns stop gameplay access immediately; physical reuse begins at the next scheduler boundary. Never use SetActive(false) as a return operation.

- [Getting started](Documentation~/GettingStarted.md)
- [Definition and settings reference](Documentation~/ObjectPoolObjectReference.md)
- [Runtime API](Documentation~/RuntimeApi.md)
- [Lifecycle and reset](Documentation~/LifecycleAndReset.md)
- [Scene and adapter integration](Documentation~/SceneAndAdapterIntegration.md)
- [Validation and reproduction](Documentation~/Validation.md)
- [Implementation progress and remaining gates](Documentation~/ImplementationProgress.md)
- [Decision log](Documentation~/DecisionLog.md)

`Samples~/Basic Pooling` contains separate projectile, enemy and effect behaviours. `Tools~/Validation` contains the isolated fixture's source; it is not imported into consumer projects. `Integrations~/FMOD` is a separately versioned optional adapter source package, compiled against FMOD Unity 2.02.35 with two failure-boundary tests; successful playback remains blocked on compatible event banks. Core AudioSource compatibility is limited to explicitly owned existing content.

Read the consuming project's exact Geurts documentation entry and selected techniques before extending this package. Publication requires matching metadata, dependency-ordered releases, authoritative catalogue updates and isolated fresh-install/update checks.

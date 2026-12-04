# Geurts Game Forge Object Pooling

## Editor performance

Filter a cached definition inventory while typing; refresh it after project changes and explicit creation, and release it with the window. Tabs reuse the section findings for their counts and severity, including while inactive. Live status and explicit action checks remain available. Consumer adoption requires a separate explicit Git package update.

See [release capabilities and supported AI usage](Documentation~/AIUsability.md) for operation inputs and [this release validation](Documentation~/AIUsabilityValidation.json) for tested scope. Older fixture counts below are historical evidence and do not certify this release.

This release requires **God 0.38.3**. Optional peer integrations retain their existing boundaries.

**Version:** 0.9.11 preview · **Package:** com.geurts.gameforge.objectpooling · **Unity:** 6000.6.3f1

Reusable prefab pools with hard capacity limits, generation-bound leases, inactive preparation, controlled growth/shrinking, scene ownership, automatic returns and explicit gameplay reset hooks. The existing Forge window now authors Object Pool Objects, catalogues and scene declarations, shows live counters and offers an isolated preview.

## Requirements and installation

Use **God 0.38.3**, licensed **Odin Inspector** and **Quantum Console**, plus the Unity modules declared in package.json. God is the sole required Geurts brick. Scene Loading, Diagnostics, Audio, networking frameworks and FMOD are optional. Commercial assets are not redistributed.

Install God first from its immutable Git release, then install this package through Game Forge God or its released Git tag. Source checkouts are authoring workspaces only. Isolated validation also resolves Git candidates; never replace a live package with a local folder. Scene Loading 0.2.1 provides optional readiness and unload cooperation.

## First use

Open **Tools > Geurts Game Forge > Object Pooling**. Choose **Create New**, assign a prefab, review the preset and select **Create Object Pool Object**. The brick saves it in `Assets/_Project/Data/Definitions/ObjectPooling` and creates or reuses its catalogue under project settings. Open the saved `SCN_BigBang`, select the catalogue and choose **Use selected catalogue in bootstrap** to assign the typed startup reference. Save the bootstrap scene. Existing Resources setups remain supported when the scene has no typed binding. Add the definition to its intended scene with **Add Scene Pool Configuration**. Opening the window or cancelling a draft writes nothing. The menu remains available while the runtime brick is disabled.

Enable Object Pooling in God and enter Play from the retained bootstrap scene. The runtime pool root and scheduler belong to that ordinary scene; active content does not own persistent stock. Existing authored IDs and prefab references remain unchanged, and isolated Editor previews retain their explicit preview-scene ownership. Isolated native Editor and Windows Mono/IL2CPP integration checks passed; see [the scoped validation report](Documentation~/BootstrapOwnershipValidation.md) for exact evidence and remaining acceptance. Call `ObjectPoolingRuntime.TrySpawn(definition, request, out lease)` with an explicit owner scene; handle its structured result. Return the captured lease with `ObjectPoolingRuntime.Service.TryReturn(lease)`. Accepted returns stop gameplay access immediately; physical reuse begins at the next scheduler boundary. Never use SetActive(false) as a return operation.

- [Getting started](Documentation~/GettingStarted.md)
- [Definition and settings reference](Documentation~/ObjectPoolObjectReference.md)
- [Runtime API](Documentation~/RuntimeApi.md)
- [Lifecycle and reset](Documentation~/LifecycleAndReset.md)
- [Scene and adapter integration](Documentation~/SceneAndAdapterIntegration.md)
- [Validation and reproduction](Documentation~/Validation.md)
- [Implementation progress and remaining gates](Documentation~/ImplementationProgress.md)
- [Decision log](Documentation~/DecisionLog.md)

`Samples~/Basic Pooling` contains separate projectile, enemy and effect behaviours. `Tools~/Validation` contains the isolated fixture's source; it is not imported into consumer projects. Audio 0.5.0 owns the optional FMOD completion component, targeting FMOD Unity 2.03.14. Its real bank-backed validation source lives alongside the adapter; see the exact recorded evidence in its guide. Core AudioSource compatibility is limited to explicitly owned existing content.

Read the consuming project's exact Geurts documentation entry and selected techniques before extending this package. Publication requires matching metadata, dependency-ordered releases, authoritative catalogue updates and isolated fresh-install/update checks.

## Editor authoring

Object Pooling0.6.1 introduced shared cached findings, workflow tabs and boxed collapsible authoring sections. The original0.6.0 native70/70, embedded9/9 and Windows34/34 evidence remains in [historical authoring validation](Documentation~/AuthoringValidation.md). Fresh0.6.1 native70/70, real integrated Editor34 and WindowsMonoLow/IL2CPPHigh34 checks run with God0.33.2 and Diagnostics0.9.2; the current naming record identifies exact sources. Existing assets/IDs/chosen destinations and prefab instance names are preserved. Numeric display text produces a valid PascalCase Description for new suggestions; new inactive containers use GRP_ObjectPooling_InactivePool with an owned numeric suffix. Full rendered/physical scopes remain unverified; users install manually.

New controlled creation follows the current Naming registry; existing assets, scene objects, prefab identities and displayed labels stay preserved. See [historical0.6.1 naming acceptance](Documentation~/NamingPreservationValidation.md) for exact source, native workflow and Windows evidence. Historical authoring records retain their originally tested revisions.

Object Pooling0.6.2 gives newly owned inactive roots consistent two-digit names, widening the owned collection at100 while preserving prefab/lease identities. Native71/71 and fresh Windows peer34 checks pass at God0.33.3/Diagnostics0.9.2; see [historical owned naming validation](Documentation~/OwnedNamingValidation.md).

Object Pooling 0.7.0 adds automatic authoring folders and catalogue lookup, plus larger, spaced help sections and a direct examples link. Existing explicit-path authoring APIs remain supported. Version 0.7.1 completes the affected method documentation; see [current automatic authoring validation](Documentation~/AutomaticAuthoringPatchValidation.md) for the tested Git source and remaining visual checks.

See [integrated setup and current validation](Documentation~/IntegratedSetup.md) for the compatible cohort and manual update route.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.objectpooling",
  "packageVersion": "0.9.11",
  "dependencies": {
    "com.geurts.gameforge.god": "0.38.3",
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.physics": "1.0.0",
    "com.unity.modules.physics2d": "1.0.0",
    "com.unity.modules.particlesystem": "1.0.0",
    "com.unity.modules.audio": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

Use [practical game integration](Documentation~/GameIntegration.md) for setup, use, failure handling and cleanup.

# Practical game integration

Select the latest compatible released package and its exact immutable Git source from the [current Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json). Install through God or Unity Package Manager, then verify resolved package versions and compilation. Catalogue refresh alone does not install packages. Dependency versions below are minimum requirements, not current installation recommendations.

## Author a reusable effect and retain its lease

1. Use automatic authoring to create an inactive prefab and ObjectPoolObject in the folder-template locations. Configure identity, capacities, lifetime, reset bindings and any selected completion sources. Validate before spawning; Resources catalogue lookup is optional when the game uses direct definition references.
2. Use the running bootstrap service or the public ObjectPoolingRuntime facade. Configure no-code spawners/rules where suitable; use GamePooledSpawn only for game-specific spawning and ownership. Prepare expensive pools before their gameplay use and observe preparation failures rather than silently increasing budgets.
3. Spawn with the explicit gameplay Scene owner, position and rotation. Optional request.Initialize runs before activation and can initialize game-specific data through supported lifecycle hooks. Retain the returned immutable Lease for delayed work; a reused GameObject reference is not ownership proof.
4. Dispose to return exactly that lease, or configure an appropriate authored completion/lifetime return. A return is not immediate physical reuse: the service crosses its scheduler boundary first. Never Destroy pooled instances or create another runtime pool service in a game. Release game subscriptions, tasks and attachments in lifecycle teardown.

Expected result: a single active lease, truthful capacity rejection and safe reuse with a new generation. The test uses a real Unity prefab and preview-scene production service to exercise spawn, return, reuse and stale lease refusal. Runtime contacts, particle visuals and device behavior remain separate. Optional audio completion uses AudioPoolCompletion and built-in audio by default; no retired FMOD Pooling package is required.

For setup, capacity troubleshooting and peak-count semantics, read the [pool service Help](LifecycleAndReset.md#help).

## Checked source and fixture

This standalone example is outside normal package import. For a deliberate custom extension, adapt the source into the game's existing Scripts location, with the owning package assembly reference. For Editor-only workflows use its Editor subfolder. Create only missing folder-template paths; reuse existing ones and keep foreseeable absolute/generated paths below 260 characters. No example installs optional peers, rewrites scenes or invents game policy. Test source belongs only in a disposable test assembly, never in shipped game code.

<!-- GEURTS-EXAMPLE: Tools~/Examples/GameIntegrationRecipe.cs -->
```csharp
// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Geurts.GameForge.ObjectPooling;
using UnityEngine;
namespace Geurts.GameForge.Examples
{
    /// <summary>Owns one immutable spawn lease without destroying the pool's object or replacing the bootstrap service.</summary>
    public sealed class GamePooledSpawn : IDisposable
    {
        private ObjectPoolingService _service;
        /// <summary>The captured generation remains authoritative even when the underlying GameObject is reused.</summary>
        public ForgePoolLease Lease { get; }
        /// <summary>Retains the admitting service and the exact generation-bound lease for cleanup.</summary>
        /// <param name="service">The bootstrap-owned service that admitted the spawn.</param>
        /// <param name="lease">The immutable lease returned by the service.</param>
        private GamePooledSpawn(ObjectPoolingService service, ForgePoolLease lease) { this._service = service; Lease = lease; }
        /// <summary>Spawns an authored definition for the explicit gameplay scene and transfers cleanup to the caller.</summary>
        /// <param name="service">Existing bootstrap-owned pooling service.</param>
        /// <param name="definition">Validated pool definition whose prefab is inactive.</param>
        /// <param name="request">Scene ownership, position, rotation and optional pre-activation initializer.</param>
        /// <returns>The owned lease. Capacity/preparation failures are reported before ownership is transferred.</returns>
        public static GamePooledSpawn Spawn(ObjectPoolingService service, ObjectPoolObject definition, ForgePoolSpawnRequest request)
        {
            if (service == null) throw new InvalidOperationException("Enable and prepare Object Pooling before spawning.");
            var result = service.TrySpawn(definition, request, out var lease);
            if (!result.Success) throw new InvalidOperationException(result.Message);
            return new GamePooledSpawn(service, lease);
        }
        /// <summary>Returns a live instance only while this exact lease remains active.</summary>
        /// <param name="instance">Borrowed instance; never retain it across return or destroy it directly.</param>
        /// <returns>False after explicit return, completion, scene unload or service shutdown.</returns>
        public bool TryGetInstance(out GameObject instance)
        {
            instance = null; return _service != null && _service.TryGetInstance(Lease, out instance).Success;
        }
        /// <summary>Returns exactly the captured lease once; physical reuse follows the service's scheduler boundary.</summary>
        public void Dispose() { var owned = _service; _service = null; owned?.TryReturn(Lease); }
    }
}
```

### Reproduce the recipe test (maintainers)

Complete the [account-free Steamworks.NET prerequisite](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsSteamIntegrationTechnique.md#package-prerequisite-and-installation) as part of fixture project setup; native Steam remains off.

Use a disposable Unity 6000.6.3f1 project with God, this package's exact catalogue Git pin, licensed Odin Inspector/Quantum Console and Test Framework 1.8.0. Add `com.geurts.gameforge.objectpooling` to the disposable manifest's `testables`. In an existing test folder under `Assets/_Project/Scripts/Testing/EditMode/`, import exactly [the recipe source](../Tools~/Examples/GameIntegrationRecipe.cs) and [its test](../Tools~/Examples/GameIntegrationRecipeTests.cs); create `Recipe.asmref` containing `{"reference":"Geurts.GameForge.ObjectPooling.Editor.Tests"}`. This targets the owner's Editor test assembly, with its actual references and player exclusion. Never overwrite existing scripts or import into a shipped assembly.

Run the installed `Unity.exe` with `-batchmode -nographics -disable-audio -projectPath <ShortFixtureRoot> -runTests -testPlatform EditMode -testFilter Geurts.GameForge.Examples.Tests.PoolingIntegrationRecipeTests.SpawnReturnAndReuseRetainExactLeaseOwnership -testResults <ShortFixtureRoot>/recipe-results.xml -logFile <ShortFixtureRoot>/recipe.log`. Omit `-quit`; require completed exit code 0 and the named non-skipped passing XML case. This recipe needs no separately authored scenes or project marker. Keep logs/temporary storage under the task's short root. Release Git pins, test results and limits are in [AIUsabilityValidation.json](AIUsabilityValidation.json).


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

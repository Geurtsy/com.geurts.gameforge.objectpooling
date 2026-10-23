# Practical game integration

Select the latest compatible released package and its exact immutable Git source from the [current Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json). Install through God or Unity Package Manager, then verify resolved package versions and compilation. Catalogue refresh alone does not install packages. Dependency versions below are minimum requirements, not current installation recommendations.

## Author a reusable effect and retain its lease

1. Use automatic authoring to create an inactive prefab and ObjectPoolObject in the folder-template locations. Configure identity, capacities, lifetime, reset bindings and any selected completion sources. Validate before spawning; Resources catalogue lookup is optional when the game uses direct definition references.
2. Use the running bootstrap service or the public ObjectPoolingRuntime facade. Configure no-code spawners/rules where suitable; use GamePooledSpawn only for game-specific spawning and ownership. Prepare expensive pools before their gameplay use and observe preparation failures rather than silently increasing budgets.
3. Spawn with the explicit gameplay Scene owner, position and rotation. Optional request.Initialize runs before activation and can initialize game-specific data through supported lifecycle hooks. Retain the returned immutable Lease for delayed work; a reused GameObject reference is not ownership proof.
4. Dispose to return exactly that lease, or configure an appropriate authored completion/lifetime return. A return is not immediate physical reuse: the service crosses its scheduler boundary first. Never Destroy pooled instances or create another runtime pool service in a game. Release game subscriptions, tasks and attachments in lifecycle teardown.

Expected result: a single active lease, truthful capacity rejection and safe reuse with a new generation. The test uses a real Unity prefab and preview-scene production service to exercise spawn, return, reuse and stale lease refusal. Runtime contacts, particle visuals and device behavior remain separate. Optional audio completion uses AudioPoolCompletion and built-in audio by default; no retired FMOD Pooling package is required.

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

The paired [recipe test](../Tools~/Examples/GameIntegrationRecipeTests.cs) is imported with the same owner test assembly in a disposable Unity 6000.6.3f1 project. Its exact executable case is `Geurts.GameForge.Examples.Tests.PoolingIntegrationRecipeTests.SpawnReturnAndReuseRetainExactLeaseOwnership`. Release validation records candidate Git pins, compiled source fingerprint, test results and acceptance limits in [AIUsabilityValidation.json](AIUsabilityValidation.json). Read that evidence when validating a release, not as mandatory onboarding.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.objectpooling",
  "packageVersion": "0.8.3",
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

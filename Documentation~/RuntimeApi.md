# Runtime API — Object Pooling 0.2.1 / God 0.8.0
Resolve `IForgeObjectPooling` through `BrickContext.TryGet`, `BrickHost.Current.TryGet`, or `ObjectPoolingRuntime.Service`. The facade resolves the current God capability on every call. It does not cache providers or create a second registry.

| Operation | Actual signature/semantics |
|---|---|
| Spawn | `ForgePoolResult TrySpawn(string definitionId, in ForgePoolSpawnRequest request, out ForgePoolLease lease)` |
| Direct asset spawn | `ObjectPoolingRuntime.TrySpawn(ObjectPoolObject definition, in ForgePoolSpawnRequest request, out ForgePoolLease lease)` validates lazy registration. |
| Return | `ForgePoolResult TryReturn(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason = EXPLICIT)` accepts the first matching use only. |
| Resolve | `ForgePoolResult TryGetInstance(ForgePoolLease lease, out GameObject instance)` returns active usable generations only. |
| Prepare | `Task<ForgePoolResult> PrepareAsync(string definitionId, Scene owner, CancellationToken cancellationToken = default)` shares a multi-waiter producer. Cancelling one waiter does not cancel other ownership. |
| Scene preparation | `Task<ForgePoolResult> PrepareSceneAsync(Scene scene, CancellationToken cancellationToken = default)` awaits active required declarations. |
| Unload | `ForgePoolResult PrepareForSceneUnload(Scene scene)` closes admission before native unload; `ReopenSceneScope(Scene scene)` is only for a confirmed settled failed/cancelled unload. |
| Transfer | `ForgePoolResult TryTransferOwner(ForgePoolLease lease, Scene owner)` supports persistent active leases with compatible physical parents. |
| Inspect | `ForgePoolResult CopySnapshots(List<ForgePoolSnapshot> destination)` clears/fills caller-owned storage. |
| Adapter reservation | `AcquireInactive(string, in ForgePoolSpawnRequest, out ForgePoolLease, out GameObject)` then `CommitActivation(lease)` or `AbortReservation(lease)`. |
| Deferred adapter return | `CompleteDeferredReturn(lease)` acknowledges the exact pending external-lifetime request. |

All object/scene operations are main-thread only. Unsupported worker entry returns WRONG_THREAD before Unity object inspection. Dispose is main-thread only. A lease contains service Guid epoch, monotonic pool ID, slot index and use generation. Slot generation exhaustion retires the slot rather than issuing an ambiguous identity. Scope and service restarts never revive old leases.

The spawn request requires an explicit loaded owner scene, world position/rotation, optional compatible parent, optional local scale override, optional ignored owner hierarchy, and synchronous `Action<GameObject, ForgePoolLease> Initialize`. Root authored scale is used otherwise. The initializer runs inactive, after supported reset and preparation hooks, before activation. Parent inactivity is allowed and does not imply return. Independent local-physics-scene migration is rejected. No convenience owner inference is exposed in this version.

```csharp
var request = new ForgePoolSpawnRequest(gameObject.scene, muzzle.position, muzzle.rotation);
request.Initialize = (clone, captured) =>
    clone.GetComponent<Geurts.GameForge.ObjectPooling.Samples.PoolProjectileExample>()
         .InitializeShot(muzzle.forward, gameObject);
var result = ObjectPoolingRuntime.TrySpawn(projectile, request, out var lease);
```

The example initializer allocates a closure; it is excluded from the warmed core allocation claim. Cache a suitable delegate when useful. The compiled sample demonstrates explicit enemy health/target reset and captured delayed returns. All expected failures use `FORGE_POOL_RESULT`; unexpected extension exceptions are logged and retire unsafe instances. `Created` in a preparation result is actual successful creation count for that producer's pool lifetime, not scene-loading progress.

Counters distinguish active, inactive, pending and total stock, plus capacity failures, peak active, creations, reuse, shrink/external destruction and last failure. Text formatting occurs only for explicit inspection or enabled detailed logs. No pool-memory byte estimate is claimed.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.objectpooling",
  "packageVersion": "0.8.0",
  "dependencies": {
    "com.geurts.gameforge.god": "0.35.0",
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.physics": "1.0.0",
    "com.unity.modules.physics2d": "1.0.0",
    "com.unity.modules.particlesystem": "1.0.0",
    "com.unity.modules.audio": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

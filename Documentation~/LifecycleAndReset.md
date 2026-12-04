# Lifecycle and reset — 0.9.11

For prefabs with child objects, the pool reuses temporary component lists while pairing the authored prefab and clone. The pairing still verifies hierarchy, component order and types before invoking lifecycle hooks.

## Help

The God-owned pool service manages bounded prefab reuse in each logical scene scope. In Unity, enable Object Pooling, create an [Object Pool Object definition](ObjectPoolObjectReference.md), assign an inactive prefab and set its capacity. Add the supported spawner and return rules through [Getting Started](GettingStarted.md). For example, assign one projectile definition to a scene spawner and use an automatic lifetime or contact rule to return each projectile.

A code adapter can acquire and return a generation-bound lease through the existing God service. Follow the [game integration recipe](GameIntegration.md) for ownership, reset hooks and stale-lease handling. If a spawn reaches capacity, inspect outstanding leases and pending returns. The scheduler releases a returned slot at the next safe frame boundary.

Snapshots report current active slots and the highest active count observed after a successful activation. Live inspection uses the slot counts and checks active instances for external deactivation when the snapshot is requested. Nested callbacks can change membership before the peak is recorded. A return controller's temporary deferral removes that lease from the active count until it denies the return.

## Runtime lifecycle
God owns startup/stop. Editor registration does not create gameplay objects. One runner owns the runtime scheduler. Stop immediately rejects operations, cancels preparations, disposes subscriptions/registrations and deactivates owned clones before Unity's deferred destruction settles. Re-enable uses a new epoch.

Creation reserves capacity before Instantiate or extension callbacks. Clones are instantiated beneath an inactive staging root and explicitly made inactive before reparenting. Structural-index/component-order bindings handle duplicate names without ambiguous lookups. Bindings and authored reset baselines are captured once. Missing components retire corrupt clones; the system does not reconstruct arbitrary destroyed hierarchies.

`IPoolLifecycle` order: `PoolInitialize()` once while inactive; `PoolPrepare(lease)` for each use; caller initializer; root activation; `PoolSpawned(lease)` if still usable. `PoolReturning(lease, reason)` runs in reverse order, including partial preparations. `PoolDispose()` runs once on final retirement. Individual teardown exceptions do not skip remaining hooks. Unsafe stock is never put back on the free list.

The runner checks shared preparation work only while a scope has a pending request. Pending scopes share the existing frame creation budget. Healthy stock is counted at slot transitions. Creation selects the lowest settled vacant index before extending a ledger, preserving lease generations. A vacancy becomes reusable after the retiring clone's callbacks settle. Every frame advances lease, lifetime, destruction and return handling. Frame maintenance skips trailing slots after their destruction settles, while retaining their indices and generations for later reuse. Shrink selection uses the current inactive count to skip ineligible slot scans. It still evaluates idle age and retires the oldest eligible clone within the healthy-stock floor and frame budget.

Prewarming does not promise to run Awake or OnEnable. Pool-aware code must explicitly initialize idempotently and may call the same helper from Awake. First activation and subsequent reuse are separate test cases.

Return first changes state to RETURN_PENDING and disarms that generation's rules. Physical cleanup/reuse occurs no earlier than the next scheduler frame. Coordinated scene unload cleans up before native destruction but still withholds stock until the safe reuse boundary. Destruction remains counted until the native observation has crossed a scheduler boundary. The system cannot intercept arbitrary external calls to Unity Destroy; it invalidates/accountably retires the clone when destruction becomes observable.

Particle completion remembers the start for the current lease. Each reuse starts with a fresh observation, and paused particles keep their lease.

Reset clears supported body motion, selected particles, trails and explicit child transform/active-state bindings. Root spawn values win over captured defaults. It does not guess health, inventory, targets, navigation, animator-controller state or third-party fields. Hooks must release the game-owned attachments, subscriptions, references and async work they create.

External SetActive(false), or an inactive parent, does not return a lease. Inspection labels externally disabled active objects. Unsupported reparenting/scene movement retires the instance. Stored GameObject references remain the caller's responsibility: only a captured immutable lease protects a delayed lifecycle operation.

Completion is polled only for active leases with selected rules, after at least one activation frame. Required unstarted and paused participants remain pending; a configured warning grace interval is not a guessed timeout. Natural all/first completion is distinct from lifetime, contacts and explicit return. FAILED participants use COMPLETION_FAILED. New game audio can use Audio's optional backend-neutral AudioPoolCompletion with built-in Unity audio by default; FMOD is optional. Existing AudioSource content must use adapter-owned playback/pause, with arbitrary external manipulation explicitly unsupported.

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

# Object Pool Object reference — 0.9.11
An Object Pool Object is a definition asset, not a spawned instance. Each pool captures an immutable definition snapshot. Editing a definition during Play affects a future pool lifetime; editing scalar settings affects the next service lifetime.

| Fields | Meaning and default |
|---|---|
| Identifier, DisplayName, Description, Prefab | Explicit stable ID; readable authoring metadata; prefab asset only. Multiple definitions may use one prefab independently. |
| Initial / Minimum / Maximum | 10 / 10 / 100. Validate `0 <= minimum <= initial <= maximum`, maximum at least one. Initial is the total preparation target; minimum is the healthy total shrink floor. Maximum includes pending return, reservations and pending destruction. |
| Preparation | OWNER_ACTIVATION by default. FIRST_USE schedules the remaining target after first demand; EXPLICIT never automatically prewarms. Ordinary lazy spawn remains available in all modes. |
| SpreadPreparation / BlockReadiness | true / false. Spread uses shared count/time budgets. Synchronous preparation is explicitly allowed to cost a frame spike. Required readiness fails if pooling is unavailable. |
| Lifetime / KeepActiveAcrossScenes | SCENE_LOCAL / false. Persistent pools share stock, but active leases normally return with their logical scene owner. Keep Active places them in the persistent scene from first activation. |
| Shrink / IdleSeconds | true / 30 unscaled seconds. Each inactive object's age is independent. Shrinking never destroys active/reserved/returning stock. |
| ReturnAfterLifetime / LifetimeSeconds / UnscaledLifetime | false / 5 / false. Starts on successful activation. Zero expires at the first scheduler boundary. |
| ReturnOnCompletion / FirstCompletion | false / false. At least one selected participant is required. All selected participants must complete unless First is explicitly enabled. |
| Particles | Explicit prefab particle roots. Overlapping subtree selections are invalid. Selected clone Destroy/Disable stop actions become None; source prefabs remain untouched. Paused, delayed and looping effects do not imply completion. |
| CompletionSources | Explicit unique prefab behaviours implementing IPoolCompletionSource. WAITING_TO_START and PAUSED remain pending; FAILED returns with a distinct failure reason. |
| CompletionGraceSeconds | 10 unscaled seconds before a once-per-lease unstarted warning. It is not an automatic timeout. |
| Collision2D / Collision3D / Trigger2D / Trigger3D | All false. Each family uses clone-only relays on authored colliders and attached bodies. |
| AllowedLayers / RequiredTag / MinimumImpact | Nothing / empty / zero. Optional exact tag; relative speed threshold only for collision events. Triggers with positive impact thresholds are rejected. Self and explicit spawn-owner hierarchy contacts are ignored. No global collision settings or ignore pairs are changed. |
| ResetMotion / ClearTrails / ClearParticles | All true. Reset cached supported motion/geometry and selected particles. Body types, gravity, damping and constraints stay authored. |
| ResetTransforms / ResetActiveStates | Explicit selected children only; never indiscriminately resets the hierarchy or activates the root early. |
| OrderedHooks | Optional authored hook prefix; remaining hooks follow stable hierarchy/component order. Return/disposal uses reverse order. |
| ExternalLifetime | false. When true, every acquisition needs a lifetime controller. Automatic return requests pass through its allow/defer/deny decision. |

`ObjectPoolCatalogue.Definitions` supplies identifier registration; `PersistentStartup` selects persistent owner-activation startup preparation. `ObjectPoolSceneConfiguration.Definitions` declares actual scene-owned usage; repeated references share a producer.

Settings defaults: catalogue key `GeurtsGameForge/ObjectPoolCatalogue`; four preparation creations or two milliseconds per frame across all pools; shrink interval one second and two destructions per frame while eligible candidates remain; detailed logging off; creation draft capacities 10/10/100. Timing must be finite and nonnegative; scheduler budgets must be strictly positive. A single Instantiate cannot be interrupted to enforce a hard frame-time ceiling.

Presets change only their displayed return/motion fields. General disables automatic lifetime/contact/completion; projectile presets enable lifetime and the appropriate collision family with layer mask Nothing; One-shot Effect proposes finite particle roots. Identity, capacity and advanced hook configuration are preserved.

## Cached authoring feedback

Collapsed sections retain their severity text and distinct icon. The inspector and window use all applicable shared definition/project rules before controls open; correcting values or Undo clears the affected scope. `Validate()` preserves the runtime first-error contract; `ValidateIssues()` exposes read-only section/field messages for authoring. Nothing is automatically fixed or logged for routine invalid data. See [the authoring API and validation scope](AuthoringValidation.md).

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

# Scene and adapter integration — 0.9.10
Core Object Pooling requires only God as a Geurts brick. Scene Loading 0.2.1 adds optional God-contract hooks; neither package references the other's implementation assembly. Diagnostics remains an optional renderer/policy owner. No concrete networking framework is installed or inferred.

Scene-local keys distinguish definition, runtime scene handle and service epoch. Persistent stock is shared, while each lease separately tracks its logical owner and physical Unity scene/parent. Runtime ownership never uses scene names or paths as instance keys. Existing Scene Loading logical/runtime Play-copy mapping remains untouched.

Before native unload call `PrepareForSceneUnload(scene)`. It closes admission, cancels scene-local preparation, cleans up outgoing active instances and moves reusable persistent stock to its owned root. Keep Active instances are placed persistently from first activation and notify `IPoolOwnerChanged` with an invalid scene when their old owner goes away. Game code clears obsolete references; pooling does not guess a new target. Scene-local parents are rejected for Keep Active.

Uncoordinated `SceneManager.UnloadSceneAsync` destroys scene-owned objects before the notification. The fallback invalidates/accountably retires them and reports the bypass; it cannot preserve those clones for reuse. Already persistent stock survives. No unbounded regrowth loop runs after external destruction.

Scene Loading discovers `IForgePoolScenePreparation` once at its readiness-capture boundary, including when the pooling provider is absent. Required declarations fail readiness when unavailable. Readiness runs after scene activation and does not block arbitrary destination Awake/OnEnable; game code that requires prepared pools must await readiness. No declaration leaves Scene Loading's existing behavior intact.

After pre-unload, a failed native operation may reopen a still-loaded scope only when accepted native work has settled. Reopening creates fresh scene-local scope identities; it does not undo returned objects, reset gameplay effects, or revive leases. A raw loader must observe the same rule.

An external lifetime adapter can reserve with `AcquireInactive`, configure its framework, then `CommitActivation` or `AbortReservation`. Reservations count toward capacity and carry cancellation. `IForgePoolLifetimeController.RequestReturn` can ALLOW, DEFER or DENY; `CompleteDeferredReturn` acknowledges an exact deferred lease. Scope close/stop forcibly cancels unresolved ownership. This is local lifetime coordination, not a replicated network identity or multiplayer implementation.

For optional sound completion, use Audio's current `AudioPoolCompletion` component on the inactive prefab and select it in the pool definition's completion sources with ReturnOnCompletion. It observes the immutable active lease, starts a prepared authored sound and reports natural completion through God's backend-neutral contracts. Audio uses built-in Unity audio by default; FMOD is optional. Keep Audio absent when sound is unnecessary. Looping/paused/unstarted sounds do not imply completion: use an explicit return or authored lifetime as appropriate. Audio owns voice release on return. The retired Pooling FMOD subpackage is not an installation path; use the current Audio guide and catalogue for optional backend setup.

Read-only commands: `GeurtsGameForge.ObjectPooling.Help`, `.List`, `.Describe identifier`, `.Validate`. They carry real QC declarations and Developer classification. God's restrictive fallback command gate is preserved: without an active Diagnostics command-policy owner, use the public API or Editor inspection. No unrestricted spawn/kill console command was added.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.objectpooling",
  "packageVersion": "0.9.10",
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

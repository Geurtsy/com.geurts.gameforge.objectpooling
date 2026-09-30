# Scene and adapter integration — 0.2.1

Core Object Pooling requires only God as a Geurts brick. Scene Loading 0.2.1 adds optional God-contract hooks; neither package references the other's implementation assembly. Diagnostics remains an optional renderer/policy owner. No concrete networking framework is installed or inferred.

Scene-local keys distinguish definition, runtime scene handle and service epoch. Persistent stock is shared, while each lease separately tracks its logical owner and physical Unity scene/parent. Runtime ownership never uses scene names or paths as instance keys. Existing Scene Loading logical/runtime Play-copy mapping remains untouched.

Before native unload call `PrepareForSceneUnload(scene)`. It closes admission, cancels scene-local preparation, cleans up outgoing active instances and moves reusable persistent stock to its owned root. Keep Active instances are placed persistently from first activation and notify `IPoolOwnerChanged` with an invalid scene when their old owner goes away. Game code clears obsolete references; pooling does not guess a new target. Scene-local parents are rejected for Keep Active.

Uncoordinated `SceneManager.UnloadSceneAsync` destroys scene-owned objects before the notification. The fallback invalidates/accountably retires them and reports the bypass; it cannot preserve those clones for reuse. Already persistent stock survives. No unbounded regrowth loop runs after external destruction.

Scene Loading discovers `IForgePoolScenePreparation` once at its readiness-capture boundary, including when the pooling provider is absent. Required declarations fail readiness when unavailable. Readiness runs after scene activation and does not block arbitrary destination Awake/OnEnable; game code that requires prepared pools must await readiness. No declaration leaves Scene Loading's existing behavior intact.

After pre-unload, a failed native operation may reopen a still-loaded scope only when accepted native work has settled. Reopening creates fresh scene-local scope identities; it does not undo returned objects, reset gameplay effects, or revive leases. A raw loader must observe the same rule.

An external lifetime adapter can reserve with `AcquireInactive`, configure its framework, then `CommitActivation` or `AbortReservation`. Reservations count toward capacity and carry cancellation. `IForgePoolLifetimeController.RequestReturn` can ALLOW, DEFER or DENY; `CompleteDeferredReturn` acknowledges an exact deferred lease. Scope close/stop forcibly cancels unresolved ownership. This is local lifetime coordination, not a replicated network identity or multiplayer implementation.

The optional source package is `Integrations~/FMOD/package.json` (0.1.1). Install its Git subpackage explicitly after installing FMOD Unity 2.03.14; use `https://github.com/Geurtsy/com.geurts.gameforge.objectpooling.git?path=/Integrations~/FMOD#v0.2.1`. See its own guide and validation record.

Read-only commands: `GeurtsGameForge.ObjectPooling.Help`, `.List`, `.Describe identifier`, `.Validate`. They carry real QC declarations and Developer classification. God's restrictive fallback command gate is preserved: without an active Diagnostics command-policy owner, use the public API or Editor inspection. No unrestricted spawn/kill console command was added.

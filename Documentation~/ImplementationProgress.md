# Object Pooling 0.2.1 delivery

The functional implementation is a pre-1.0 preview. The preserved 0.2.0 work is retained in Git history; this continuation uses God 0.20.0 and Git-only installation.

- Prefab definitions, Editor creation/catalogues/presets, public spawn/return API and reset examples are implemented.
- Hard-cap reservations, epoch/generation leases, delayed reuse, failure containment and optional lifetime adapters are implemented.
- Shared preparation budgets, prewarm policy, idle shrinking, explicit owner scenes and immutable pool snapshots are implemented.
- Lifetime, particle and owned audio completion, 2D/3D contact filtering, reset hooks and scene cleanup are implemented.
- Scene Loading 0.2.1 supplies optional readiness and pre-unload cooperation using God contracts.
- FMOD integration 0.1.1 owns only its event. Install its Git subpackage separately with FMOD Unity 2.03.14.
- Returned/disposed audio generations cannot restart; stale cleanup cannot stop a reused event. Native destruction cancels an external lifetime controller exactly once.
- Background Git resolution, Editor/Play and Windows player results are recorded in [Validation](Validation.md).

The user selected background-only validation. Historical normal/narrow dark-host native review remains historical evidence; docked/light/high-DPI and complete native input review remain unverified. No live consumer package, scene or setting is modified by release validation. Publish the Git release/catalogue first, then choose Update through Game Forge God.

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

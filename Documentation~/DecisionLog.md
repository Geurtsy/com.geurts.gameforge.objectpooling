# Implementation decisions — 0.8.0
- Authority: the exact project-local entry/manifest copy requested by the user, documentation 0.24.2; selected Technical 0.12.13, Brick Contract 1.7.0/catalogue 0.24.2, Editor Theme 1.2.0, Diagnostics 0.3.10, Automation 0.9.1, Folder Structure 0.13.1. The live snapshot is read-only. Generic documentation and catalogue pins are unchanged pending publication.
- Inspected source baselines: Object Pooling `8158f3e2c46b7754edf45a6d12258c5d6b969ea7`; God `427bec2159a171cf811fa12792b7275f44f04b79`; Scene Loading `5da198a2202c0138b2af9d202adbd57468ce7981`. Fresh separate source checkouts preserve unrelated local branches and integration-project edits.
- God supplies only contracts and a public scoped event subscription boundary; core implementation stays in Object Pooling. Existing JSON, lifecycle, theme, QC commands and optional Diagnostics contracts are reused. The Audio starter has no playback service to reuse.
- Internal class layout is smaller than the illustrative handoff tree. Slot state, immutable snapshots, structural clone bindings and one scheduler remain separate responsibilities.
- The simple spawn request always requires an explicit owner scene. Omitting a convenience inferred-owner overload avoids ambiguous ownership; the approved required explicit operation is provided.
- Core preview rejects arbitrary custom lifecycle/audio hooks and audio sources because Editor execution can have external side effects. Those prefabs use the marked isolated Play/player fixture. Safe lifecycle preview supports spawn, return, repeated reuse and bounded capacity testing. No fake audio backend is introduced.
- Direct-asset-only projects may omit a Resources catalogue. A configured matching catalogue is checked for ambiguity and invalid definitions; string lookups still fail when unregistered. Resources content is explicitly build-included.
- Contacts filter self/owner hierarchies instead of creating Physics.IgnoreCollision pairs. No temporary ignore state can leak across leases.
- Initial inspection found no FMOD integration in the core fixture. A fresh check later found FMOD Unity 2.02.35 in the live project; a separate fixture now compiles the optional adapter and passes two failure-boundary tests. No compatible bank fixture is configured. Installed Studio 2.03.14 differs from the Unity runtime version; successful playback remains unverified and no live upgrade was attempted.
- Validation discovered that inactive Edit Mode clones may never receive OnDestroy, so explicit retirement accounts for immediate destruction without relying on that callback. Runtime destruction remains reserved until a safe scheduler boundary.
- Native Awake/OnEnable ordering is tested in actual Play/player execution. Edit Mode preview tests establish explicit hook sequencing, not native runtime lifecycle evidence.
- No published package source, live project manifest, scene, Build Profile, AI route, documentation snapshot, GDD or commercial asset was changed. Source release numbers are provisional until all publication gates and catalogue updates have completed.

- Allocation evidence uses a positive control. Unity's managed-byte counter failed that control; its initial zero readings were superseded by a calibrated main-thread GC.Alloc recorder. No release-player allocation claim is made where instrumentation is unavailable.

## 0.2.1 release continuation

The release continuation follows the exact installed documentation 0.29.0 and uses published God 0.20.0 contracts. The original 0.2.0 and plan records above remain historical evidence. Current installation and reproduction use immutable Git sources only. Audio is now available as an optional peer, but this adapter owns one completion event and does not duplicate Audio bank preparation or category mixing. The application may load banks through Audio; core pooling continues to compile without Audio, FMOD or Diagnostics.

Returned/disposed AudioSource and FMOD participants now invalidate playback permission; stale cleanup cannot stop a reused generation. Unexpected Unity destruction also cancels its external lifetime controller once. New regression checks cover those defects and real collision thresholds, selected resets, raw unload, Undo and FMOD event resource lifetime.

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

# Implementation progress — Object Pooling 0.2.0

This is a local implementation, compiled and tested on the recorded surfaces, **not a published or fully release-certified package**. See [Validation](Validation.md) for exact evidence and remaining acceptance variants.

- [x] Milestone 0: read the user-selected documentation entry/manifest and relevant techniques; inspect the installed brick inventory and actual baseline source; isolate work from live scenes/settings.
- [x] Milestone 1: `ObjectPoolObject`, catalogue/settings, God contracts and bounded spawn/return vertical slice.
- [x] Milestone 2: generation/epoch leases, inactive preparation, reset hooks, callback failure containment, stale/external object handling and safe next-frame reuse.
- [x] Milestone 3: shared count/time preparation budgets, independent preparation modes, healthy-total idle shrink floor and snapshot configuration.
- [x] Milestone 4 source: selected clocks, particles, completion aggregation, owned AudioSource compatibility, 2D/3D contacts and optional FMOD adapter. Exact FMOD validation state is in Validation; full physical/audio variant coverage is still incomplete.
- [x] Milestone 5 source: scene-local/persistent pools, Keep Active, owner transfer, coordinated unload and optional God-only Scene Loading readiness cooperation.
- [x] Milestone 6 source: existing Forge window authoring, explicit create/duplicate/presets/validation/scene setup, owned preview, Odin inspectors and read-only diagnostics/commands. Native normal/narrow floating review completed; remaining presentation and command-console variants are listed.
- [ ] Milestone 7 release acceptance: final player evidence is recorded in Validation; remaining FMOD/event-bank and acceptance variants, full profiling, authoritative documentation/catalogue publication and fresh install/update validation are not certified complete.

## Source owners

| Checkout | Changed version | Main changes |
|---|---|---|
| God | 0.15.0 → 0.16.0 | `Runtime/ForgeObjectPoolingContracts.cs`, public scoped registry subscription, metadata and contract guide. |
| Object Pooling | 0.1.0 → 0.2.0 | Runtime service/data/reset/rules, Editor authoring/preview, tests, gameplay samples, isolated validation tools and complete API/reference documentation. |
| Scene Loading | 0.1.4 → 0.2.0 | God-contract required preparation and pre-unload cooperation; no mandatory pooling peer. |
| Optional FMOD source | New 0.1.0 | Separate `Integrations~/FMOD` package. No FMOD dependency in core. |

All development uses the `codex/object-pooling` source branches. No remote publication, tags, catalogue pins or live consumer install was performed. No GDD or licensed binary is part of the changed source.

## Remaining delivery gates

Finish the unverified acceptance variants in Validation, provide compatible FMOD event banks for real playback, and run the complete presentation/Diagnostics/install matrix before declaring the full first release accepted. Publication must then follow God → core → optional cooperation/integration → authoritative documentation/catalogue with verified immutable commits. Re-read current remote versions before publishing because other work may advance them.

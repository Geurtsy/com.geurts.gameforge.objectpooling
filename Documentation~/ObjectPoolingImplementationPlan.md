# Geurts Game Forge Object Pooling
## Codex Implementation Plan and Handoff

**Document version:** 1.0.0<br>
**Prepared:** 29 September 2026, Australia/Perth<br>
**Status:** Ready for implementation, not an implementation or validation report<br>
**Owning package:** `com.geurts.gameforge.objectpooling`<br>
**Owning repository:** `Geurtsy/com.geurts.gameforge.objectpooling`<br>
**Reviewed starter:** 0.1.0 at `8158f3e2c46b7754edf45a6d12258c5d6b969ea7`<br>
**Proposed first functional release:** 0.2.0, subject to the actual release state at implementation time

## TDLR

Extend the existing Object Pooling starter into a reusable prefab and GameObject pooling brick. Provide Inspector-authored **Object Pool Objects**, an Editor creation workflow, a documented code interface, and extensive configurable automation. Support 2D and 3D physics, scene-local and persistent pools, bounded growth, prewarming, idle shrinking, safe reset hooks, and automatic return from lifetime, particle completion, audio completion, and filtered collision/trigger events.

The first release is **local pooling**, not network spawning. God remains the only mandatory Geurts brick. Optional cooperation must not turn Scene Loading, Diagnostics, Audio, or a networking framework into compulsory dependencies.

The interview decisions below are approved. Remaining policies and numeric defaults are recommendations selected under the user's instruction to use recommended settings for the rest. They are not claims about existing implementation. No Unity compilation, runtime testing, package release, or repository modification was performed while preparing this handoff.

---

## Contents

1. [Start here: instruction to Codex](#section-1)
2. [Approved decision register](#section-2)
3. [Verified repository baseline and gaps](#section-3)
4. [Release scope and deliberate exclusions](#section-4)
5. [Designer workflow and Editor experience](#section-5)
6. [Data model, storage and recommended defaults](#section-6)
7. [Architecture and shared contract boundary](#section-7)
8. [Instance lifecycle, leases and correctness invariants](#section-8)
9. [Automatic return rules](#section-9)
10. [Reset profile and gameplay extension responsibilities](#section-10)
11. [Prewarming, growth and shrinking](#section-11)
12. [Scene ownership and persistence](#section-12)
13. [Local-only networking boundary](#section-13)
14. [Diagnostics and developer operation](#section-14)
15. [Lifecycle, threading and failure containment](#section-15)
16. [Source layout and change footprint](#section-16)
17. [Implementation milestones](#section-17)
18. [Acceptance test matrix](#section-18)
19. [Performance and evidence requirements](#section-19)
20. [Versioning and release order](#section-20)
21. [Required documentation and final delivery](#section-21)
22. [Source register](#section-22)

---

<a id="section-1"></a>

## 1. Start here: instruction to Codex

> Implement this plan in the existing standalone Object Pooling repository. First read the applicable repository instructions and the current Geurts documentation through `AI_READ_FIRST.md` and `GeurtsTechniqueManifest.md`, using one validated documentation snapshot and ForgeDevelopment reading mode. Inspect actual source, package manifests, installed dependencies, and consuming-project settings before making changes.
>
> Preserve the approved interview decisions. Use the selected defaults for unanswered details rather than restarting the interview. Implement in the milestone order below, beginning with an end-to-end vertical slice and continuing through the full agreed feature set. A working vertical slice is an intermediate checkpoint, not permission to call the complete release finished.
>
> Reuse God lifecycle, JSON settings, logging, inspection, and shared Editor presentation. Add only the narrow shared contracts and optional Scene Loading cooperation identified in this plan. Do not build a second package manager, diagnostics console, scene loader, or audio system.
>
> Preserve package identities, existing asset GUIDs, user-authored scenes and settings, commercial assets, and unrelated work. Validate in a marked isolated Unity project. Do not use the live integration project as a destructive test fixture. Keep a decision log, progress checklist, version-accurate examples, and evidence of actual tests.
>
> Do not claim that compilation, native UI interaction, Windows players, FMOD playback, or multiplayer has passed without executing the corresponding checks. Finish every unblocked part and identify concrete remaining blockers. Do not publish, change catalogue pins, or upgrade the user's live project merely because the source implementation is complete; follow the authorised delivery workflow.

### 1.1 Authority and provenance

This is a **brick-specific implementation specification**, not a replacement for generic Geurts techniques. The live documentation entry and manifest govern document selection and subject ownership. The user's explicit interview answers define this brick's intended behaviour. Sections labelled as selected defaults resolve decisions delegated to this plan. Proposed names and APIs are **new work**, unless explicitly identified as existing. [R1, R2]

The older attached Technical Guidelines 0.3.0 and Diagnostics scope/milestone documents provide historical project context. Do not copy their old technical priority order, compulsory networking choice, logging interfaces, overlay policy, package paths, or version baseline into the new pooling implementation. The reviewed current documentation selects the applicable technical and brick owners. [R1, R2]

Do not add a new `AGENTS.md`, rewrite native AI routes, install a documentation snapshot, or alter `Docs/GameDesign/` as a side effect of implementing pooling. Read relevant existing instructions; leave their installation and update workflows separate. [R8]

---

<a id="section-2"></a>

## 2. Approved decision register

| Identifier | Interview decision | Implementation requirement |
|---|---|---|
| U01 | Prefer prefab and GameObject instances. | Pool instantiated prefab hierarchies. Do not expand this release into a generic C# object/collection pooling product. |
| U02 | Inspector-authored definitions with a code interface. | Create a project-owned ScriptableObject definition type and a supported runtime interface. |
| U03 | An Editor section to create new Object Pool Objects. | Extend the existing Object Pooling window with **Object Pool Objects** and **Create New**. |
| U04 | As much automatic behaviour as possible. | Automate configuration assistance, preparation, return, reset, shrinking, cleanup and inspection, without inventing game-specific rules. |
| U05 | Scene persistence selectable per pool. | Each definition selects scene-local or persistent pool lifetime. |
| U06 | Grow automatically to a configurable maximum, then clear failure. | Enforce a hard maximum on total owned instances. Do not steal active instances or silently instantiate beyond it. |
| U07 | Local pooling with integration points. | No network spawning, transport, ownership replication or required networking package. |
| U08 | Prewarming selectable per Object Pool Object. | Expose preparation timing, initial quantity, and completion policy per definition. |
| U09 | Configurable shrinking with minimum retained quantity and idle timeout. | Destroy only surplus inactive instances. Minimum retention and maximum capacity remain separate settings. |
| U10 | All four automatic return categories. | Include lifetime, particle completion, audio completion, and collision/trigger return. Always retain explicit code return. |
| U11 | Configurable component resets plus custom hooks. | Reset supported state and provide explicit game-specific preparation, spawn, return and disposal hooks. |
| U12 | Both 2D and 3D. | Include both physics families for supported reset and collision/trigger rules. |
| U13 | Recommended active-object scene cleanup with override. | Persistent stock survives. Active objects normally return when their owner scene unloads. **Keep Active Across Scenes** overrides that active-object policy. |
| U14 | Recommended settings for remaining decisions. | Use the defaults and detailed policies below, including waiting for all selected effect-completion participants by default. |

### 2.1 Selected defaults, not independently interviewed requirements

These choices are now the working implementation baseline. Codex may refine private class decomposition without changing observable behaviour, but must record any substantive deviation.

- **Definition terminology:** `ObjectPoolObject` in code; **Object Pool Object** in the interface. This is a definition asset, not an individual spawned object.
- **Pool lifetime:** scene-local by default. Persistent is selectable.
- **Prewarming:** on owner activation, spread across frames. Blocking gameplay readiness is an explicit per-definition option and starts off.
- **Effect completion:** wait for all selected participants; **Return on First Completion** is an override. A matching collision, explicit return, or enabled lifetime may end the lease earlier.
- **Reset:** supported transient component state is reset automatically; arbitrary gameplay fields are not reflected over or guessed.
- **Shrinking:** enabled for new definitions, with conservative finite defaults and the retention rules below.
- **Configuration changes:** apply on the next pool lifetime/Play session, not silently to already-active leases.
- **Editor preview:** isolated, explicit and bounded. Opening the window or selecting a definition does not spawn objects or write assets.
- **Return safety:** return is a request with a clear acceptance result. Physical cleanup and reuse may be deferred to a documented safe frame boundary.

---

<a id="section-3"></a>

## 3. Verified repository baseline and gaps

### 3.1 Reviewed facts

| Surface | Reviewed state | Consequence |
|---|---|---|
| Object Pooling | 0.1.0 starter, same identity and package manifest. | Extend it, do not create a replacement brick. [R3] |
| Existing pooling source | `Runtime/ObjectPoolingBrick.cs` has empty `Start` and `Stop`; Editor window is informational. | There is no current gameplay service to preserve, but identities, metadata, menu and lifecycle behaviour matter. [R3] |
| Existing starter tests | Package/preservation, dependency waiting, lifecycle safety and read-only menu checks. | Retain applicable checks and replace starter-only assertions deliberately. [R3] |
| Authoritative documentation | 0.24.2 at `918a6768179ca284e3940706378d3e0357b4d612`. | This is newer than the documentation reviewed at the beginning of the interview. [R1] |
| Catalogue God release | 0.15.0 at `427bec2159a171cf811fa12792b7275f44f04b79`. | Reviewed shared-contract baseline; not proof of the user's installed version. [R2] |
| Catalogue Scene Loading | 0.1.4 at `5da198a2202c0138b2af9d202adbd57468ce7981`. | Existing readiness and scene identity mapping can be extended, not replaced. [R2, R6] |
| Catalogue Diagnostics | 0.6.1; optional provider. | Use God logging and diagnostic contracts, not a hard Diagnostics dependency. [R2, R7] |
| Audio | 0.1.0 informational starter. | Do not assume a working Audio-brick playback service exists. [R2] |
| Integration Unity project | Committed Editor version `6000.3.24f1`; manifest includes Input System 1.20.0, Universal Render Pipeline 17.3.0 and Test Framework 1.6.0. | Preserve its chosen Editor and pipeline unless an explicit migration is authorised. [R9] |

The committed integration manifest and inspected lockfile entries pin older/different God, Documentation and Diagnostics commits than the current catalogue. Object Pooling and Scene Loading are not listed in the inspected committed manifest. This is **repository state**, not an inspection of the user's currently open Unity Editor. Codex must inspect actual local installations before validation. [R9]

The starter requires God 0.14.2, licensed Odin Inspector and Quantum Console. A newer catalogue release does not silently change the starter's declared minimum. New shared contracts introduced by this implementation will require a corresponding God version increase. [R2, R3]

### 3.2 Real APIs already verified

Use these existing boundaries where relevant:

| Existing surface | Verified use |
|---|---|
| `IBrick`, `[Brick]`, `[Preserve]`, `link.xml` | God discovery, lifecycle and stripped-player preservation. [R3, R4] |
| `BrickContext.Provide<T>`, `TryGet<T>`, `Subscribe<T>`, `Publish<T>` | Scoped optional capabilities and events. [R5] |
| `BrickContext.Own(IDisposable)` | Scoped registration cleanup. [R5] |
| `CapabilityChanged` | Notification that a capability became available or unavailable. [R5] |
| `BrickSettingsStore.Load<T>` and `Save<T>` | Per-brick JSON configuration; God preserves the enabled flag. [R5] |
| `ForgeEditorTheme.ApplyToolkit`, `OpenWindow<T>`, `ForgeThemedEditor` | Shared UI Toolkit styling, window geometry and Odin authoring. [R10] |
| `SceneReadinessBehaviour.PrepareAsync(CancellationToken)` and `SceneLoadingRuntime.Readiness.Register` | Existing Scene Loading readiness model. These types belong to Scene Loading, not God. [R6] |
| `UnitySceneBackend.Logical` and `RuntimePath` | Existing dirty-scene Play-copy path mapping. [R6] |
| `ForgeLog`, `ForgeDiagnostics`, `ForgeHealthCheck`, `ForgeInspection`, `[ForgeCommand]` | Shared logging, read-only diagnostics and command policy. [R7] |

**Not yet verified or implemented:** a shared pooling capability, pooling definitions, pooling runtime, FMOD pooling adapter, or the optional pooling-specific Scene Loading hooks proposed below. Do not write examples as though those APIs already exist.

---

<a id="section-4"></a>

## 4. Release scope and deliberate exclusions

### 4.1 Full first functional release

Deliver the runtime pool service, authored definitions, catalogues, creation tools, safe code-facing leases, prewarming, hard-cap failure, shrinking, reset profiles, four automatic return categories, 2D/3D event support, scene ownership, persistence, optional scene preparation cooperation, diagnostic inspection, tests, examples and documentation.

Provide audio completion through a backend-independent participant contract. Supply a small optional FMOD integration, and explicitly labelled compatibility support for existing Unity AudioSource content. This is lifecycle integration, not development of the unfinished Audio brick.

### 4.2 Outside this release

Do not implement network spawning or despawning, Addressables or AssetBundle loading, arbitrary C# collection pools, automatic conversion of every `Instantiate`/`Destroy` call, adoption of arbitrary live scene objects, save/load of pool internals, a global spawn-director system, automatic enemy/health/inventory reset by reflection, or a new profiler/console/audio manager.

Do not pool ScriptableObject configuration assets themselves. Do not turn off collision rules, change physics settings, upgrade Unity, import every brick, or modify commercial assets to make demonstrations work.

Do not promise specialised local-physics-scene migration, Visual Effect Graph completion, animation-controller resetting, or arbitrary third-party component reset in this release. Leave explicit extension points. Ordinary 2D and 3D GameObjects remain in scope.

---

<a id="section-5"></a>

## 5. Designer workflow and Editor experience

### 5.1 Primary workflow

Keep the existing menu: **Tools > Geurts Game Forge > Object Pooling**. Preserve its `BrickEditorMenu` registration and usable access while the brick is disabled.

The main window contains:

| Section | Purpose |
|---|---|
| Overview | Installed version, runtime availability, active catalogue, warnings and setup status. |
| Object Pool Objects | Searchable definition list and **Create New**, **Duplicate**, **Select Asset**, **Validate** actions. |
| Scene Pools | Explicit authoring of which definitions a scene owns and prepares. |
| Live Pools | Read-only runtime counts, state, preparation, capacity failures and last return reasons. |
| Settings | God-owned global settings and definition-creation defaults. |
| Help and Examples | Supported workflow, API examples, limitations and optional integration status. |

Do not introduce a second standalone dashboard for every subsection.

### 5.2 Create New Object Pool Object

1. Create an in-memory draft, not an asset immediately.
2. Enter a readable name and assign a prefab asset. Reject scene-object references as the source template.
3. Show the selected defaults and a compact prefab analysis: supported physics, particles, audio participants, incompatible stop actions and missing references.
4. Choose a preset or edit settings. Show exactly which return rules are enabled; detection is a suggestion, not an invisible configuration change.
5. Select a valid project destination and catalogue registration.
6. **Create Object Pool Object** writes a unique asset and adds it to the selected project catalogue as one explicit operation.
7. Select/ping the result and show its supported code reference and next setup step.

Cancellation and draft changes write nothing. Never overwrite an existing same-name asset. Support Undo where Unity supports the operation, dirty tracking, prefab recording where applicable, safe containment, and clear reporting when an operation is only partly completed. Do not claim an atomic rollback framework exists.

### 5.3 Inspector

Use Odin grouping and validation through the shared themed Inspector. Suggested groups are **Identity**, **Prefab**, **Capacity**, **Preparation**, **Scene Lifetime**, **Automatic Return**, **Reset Profile**, **Advanced**, and **Validation**.

Expose actionable errors beside invalid fields. Display invalid combinations, such as minimum above maximum, a missing prefab, no selected completion source, and persistence overrides on a scene-local pool. Tooltips explain meanings, not just repeat field labels.

The live Inspector may show lease state and owner information read-only. It must not serialise runtime counts into the definition or save Play Mode mutations back to source assets.

### 5.4 Preview and scene setup

Use an isolated Unity preview/test environment. Offer explicit single spawn, return, repeated reuse and bounded capacity-test operations. Closing preview, assembly reload, failure or leaving the owning context disposes its objects and callbacks. It must not play new game audio through a hidden fallback backend or alter the active user's scene.

**Add Scene Pool Configuration** is an explicit authoring action against the selected scene, with Undo. Do not silently edit bootstrap or gameplay scenes merely because a definition was created. An existing scene configuration is reused rather than duplicated.

Reuse the existing shared theme, including visible failure/disabled explanations, normal and narrow docked layouts, keyboard focus and readable scaling. Do not copy the theme palette into a private pooling theme. [R10]

---

<a id="section-6"></a>

## 6. Data model, storage and recommended defaults

### 6.1 Definition: `ObjectPoolObject`

Proposed project-owned ScriptableObject fields:

| Group | Fields / behaviour |
|---|---|
| Identity | Stable definition identifier, readable display name, description and prefab reference. |
| Capacity | Initial quantity, minimum retained quantity, maximum total quantity. |
| Preparation | On owner activation / on first use / explicit preparation only; initial target; frame spreading; block readiness. |
| Pool lifetime | Scene-local or persistent. |
| Active-object lifetime | Return with owner scene, or Keep Active Across Scenes for persistent pools. |
| Shrinking | Enabled, idle timeout and optional per-definition retention override. |
| Return | Lifetime, clock choice, selected completion sources, all/first completion, 2D/3D collision and trigger filters. |
| Reset | Explicit supported state selections and component bindings. |
| Integration | Optional authored completion/reset participants and validation metadata. |

A stable identifier is assigned on the explicit creation operation. Duplicating through the tool creates a new identifier. Duplicates introduced through external asset copying are validation errors with an explicit repair action; do not silently change identifiers on import or in `OnValidate`.

Multiple definitions may reference the same prefab with different policies. They remain independent pools.

### 6.2 Catalogue and scene configuration

`ObjectPoolCatalogue` contains references to the definitions available by identifier and a list of persistent definitions selected for startup preparation. It is project content, not the remote brick release catalogue.

`ObjectPoolSceneConfiguration` is an explicitly added scene component with definition references for that scene. It registers the actual loaded scene identity and its scene-owned preparation requirements. Multiple configurations may contribute definitions; duplicate references are deduplicated for the same pool key.

Scene-local pool keys are `(definition identifier, runtime scene handle, service epoch)`. Persistent pool keys are `(definition identifier, service epoch)`. Each active lease separately records its logical owner scene. Each newly created pool/scope also receives a unique runtime identity, never reused within that service epoch. Reloading a scene or reusing a Unity scene handle must not revive a previous pool's leases.

Never use only a scene name or path as a runtime instance key. A scene may be loaded more than once, and Play-copy paths are not stable saved identities.

### 6.3 Storage boundary

Use these **proposed**, domain-appropriate locations; confirm against the actual project before authoring:

```text
Assets/_Project/Data/ObjectPooling/                    # Definition assets
Assets/_Project/Settings/Resources/GeurtsGameForge/     # Selected catalogue asset
Assets/_Project/Scenes/Test/                          # Explicit test scenes only
Assets/_Project/Testing/ObjectPooling/                # User-selected sample/test content
ProjectSettings/GeurtsGameForge/
    com.geurts.gameforge.objectpooling.json            # God-owned brick settings
```

The documented folder meanings place structured data under `Data`, configuration under `Settings`, and generated assets under `Assets/_Generated`. These pooling subfolders are new feature placements, not existing members of the generic managed-folder registry. Create only needed parents during an explicit authoring action; do not run or expand the full project folder generator. [R11]

Use an authored Resources catalogue for this first release, consistent with an existing project pattern for runtime-resolved authored assets. Store its Resources key, plus global scalar settings, in God's JSON store. Resolve the key in players through normal Unity asset references. **Do not serialise Unity instance IDs into JSON or use AssetDatabase in runtime code.** [R5, R6]

The catalogue holds direct references to definitions, which hold prefab references. Validate missing/duplicate Resources keys and build inclusion. Describe the trade-off: Resources-backed catalogue content is build-included; this is not an on-demand streaming solution. Addressables are a separate future extension, not a hidden dependency. [E8]

Definition assets and catalogues are game-authored content. Removal deletes only the brick's God-owned JSON settings through God's existing confirmed removal flow, not user definitions or prefabs. Do not export removed-brick settings into subsequent builds. Explain retained game assets and missing-type implications during uninstall documentation rather than deleting content automatically. [R4]

### 6.4 Recommended numeric defaults

These are conservative starting settings, **not measured performance guarantees**.

| Setting | Selected default |
|---|---|
| Initial quantity | 10 |
| Minimum retained quantity | 10 |
| Maximum total quantity | 100 |
| Preparation timing | On owner activation |
| Spread preparation across frames | On |
| Block gameplay readiness | Off |
| Shared preparation budget | Up to 4 creations or 2 milliseconds per frame, whichever is reached first |
| Automatic shrinking | On |
| Idle timeout | 30 seconds, measured with unscaled time |
| Shrink maintenance interval | 1 second |
| Shared shrink destruction budget | 2 instances per frame |
| Lifetime automatic return | Off in the General preset; 5-second editable starting value when enabled |
| Lifetime clock | Scaled gameplay time |
| Completion combination | All selected completion participants |
| Completion checks | Once per frame for leases with enabled completion rules only |
| Collision and trigger return | Off until selected; initial allowed-layer mask is Nothing |
| Persistent active-object override | Off |
| Detailed per-spawn logging | Off |
| Editor live-table refresh | 4 times per second while visible |

Validate `0 <= minimum <= initial <= maximum`, with `maximum >= 1`, finite nonnegative timing values and positive scheduler budgets. An explicitly zero lifetime means return at the first safe boundary, never recursively during preparation.

The initial quantity is the preparation target at the start of a pool lifetime. The minimum is the shrink retention floor, not a promise to maintain that many *idle* instances. Neither creates objects before the selected preparation/first-use trigger. Do not constantly regrow a quiet pool solely because normal external destruction left it below the floor.

The shared frame budget applies across all pools, not separately to every pool. A single `Instantiate` cannot be interrupted midway, so a time budget limits work between creations rather than guaranteeing an absolute frame-time ceiling.

### 6.5 Presets

Provide **General**, **Projectile 2D**, **Projectile 3D**, and **One-shot Effect** presets. Presets are authoring conveniences, not new runtime types.

General remains safe without automatic expiry or collision return. Projectile presets enable appropriate motion reset and offer lifetime/collision fields, but require explicit layer selection. One-shot Effect proposes detected finite particle completion and compatible audio participants. Show a summary before applying a preset to an existing definition; retain Undo and do not overwrite hidden custom fields silently.

---

<a id="section-7"></a>

## 7. Architecture and shared contract boundary

### 7.1 Responsibilities

| Owner | Responsibility |
|---|---|
| God | Existing lifecycle, settings and optional capabilities; new minimal common pooling contract/data types. |
| Object Pooling runtime | Definitions, catalogue resolution, pool registry, instance lifecycle, scheduling, reset and return rules. |
| Object Pooling Editor | Creation, Odin authoring, validation, preview and live inspection. |
| Scene Loading, optionally | Invoke the shared pooling preparation/unload hooks at its real preparation and unload boundaries. |
| Diagnostics, optionally | Render the God-owned inspection and health registrations; enforce command policy. |
| Optional FMOD integration | Adapt owned FMOD playback lifetime to the generic completion/reset contract. |
| Game code | Gameplay fields, game-specific spawn data, authoritative networking decisions and meaningful gameplay readiness. |

### 7.2 Required narrow God extension

Add a small God-owned `IForgeObjectPooling` contract and associated request, lease, result and return-reason types. These are **proposed additions**, not existing APIs. They must reference only God-compatible runtime/Unity types, never `ObjectPoolObject`, Object Pooling implementation classes, FMOD, or Scene Loading implementation types.

Publish the implementation through the existing `BrickContext.Provide<IForgeObjectPooling>`. Use `CapabilityChanged` to handle optional availability changes and `Own` for diagnostic registrations. Core Object Pooling continues to declare only God as its Geurts package dependency. [R4, R5]

Peer bricks call by stable definition identifier. The Object Pooling package additionally offers a typed facade accepting `ObjectPoolObject`, with validated lazy registration for explicitly referenced definitions. Thus game code can use direct assets without making the God contract depend on the concrete asset type.

Do not introduce a global service locator separate from God. A convenience facade may resolve the current God capability, but must not cache a stopped provider or create its own registry.

For optional scene readiness, also add a narrow God-owned `IForgePoolScenePreparation` declaration interface implemented by `ObjectPoolSceneConfiguration`. It exposes whether that scene requires blocking pool preparation and a cancellable preparation operation, without exposing concrete pooling assets. Scene Loading discovers these declarations in the arriving scene once at its existing readiness-capture boundary. It must invoke a required declaration even when the pooling service is disabled, so a missing required service produces a real readiness failure rather than silently revealing gameplay. With no declaration, Scene Loading retains normal behaviour. This is not a second global readiness registry.

Scene configurations must handle being enabled before the capability is published, provider replacement, and disable/enable. Subscribe through a scoped registration, start each producer once per owner/service lifetime, and dispose that registration on teardown. Direct preparation and readiness await the same deduplicated operation.

### 7.3 Proposed public operations

Final signatures must compile against the inspected source. Document them and compile their examples in tests.

| Operation | Required semantics |
|---|---|
| `TrySpawn` | Validate definition, owner and request; acquire or create within the cap; prepare before activation; return a generation-bound lease or structured failure. |
| `TryReturn` | Accept a return only for a live matching lease. Explain rejected or duplicate requests. Does not promise immediate free-list availability. |
| `TryGetInstance` | Resolve a currently usable lease to its GameObject; stale leases fail. |
| `PrepareAsync` | Prepare a definition/scope to its initial target; report actual created count; honour cancellation. |
| `PrepareSceneAsync` | Await blocking scene preparation selected by that scene's configuration. Nonblocking preparation remains scheduled. |
| `PrepareForSceneUnload` | Close the outgoing scope to new spawns and detach/return eligible active instances before native scene destruction. |
| `ReopenSceneScope` | Recover a still-loaded scene after an aborted/failed unload. Confirm native work has settled, establish a fresh scope identity, and never revive old leases. |
| `TryTransferOwner` | Explicitly change a live persistent lease's logical scene owner, with scene/parent validation. |
| `GetSnapshot` / `CopySnapshots` | Read-only diagnostics, using caller-owned buffers for bulk reads where practical. |

The spawn request carries world position/rotation, optional scale override, explicit owner scene, optional parent, and an optional synchronous initialiser. The convenience overload may infer the owner from a valid scene parent or the active scene, but must document that inference and reject invalid/unloading scenes.

Do not expose a default public `Return(GameObject)` that looks up whichever generation happens to be current. Delayed callers must return their captured lease, not a mutable component's latest lease.

### 7.4 Structured failures

At minimum distinguish:

```text
SERVICE_UNAVAILABLE       INVALID_DEFINITION        DEFINITION_NOT_REGISTERED
INVALID_OWNER_SCENE       SCENE_UNLOADING           INVALID_PARENT
CAPACITY_REACHED          CREATION_FAILED           PREPARATION_FAILED
INITIALISATION_FAILED     RETURNED_DURING_SPAWN     INVALID_LEASE
STALE_LEASE               ALREADY_RETURNING         INSTANCE_DESTROYED
UNSUPPORTED_CONFIGURATION WRONG_THREAD              CANCELLED
```

Expected outcomes use result codes and useful messages, not exceptions as normal control flow. Unexpected extension exceptions are captured, attributed and reported without corrupting ownership. A capacity failure never silently becomes ordinary `Instantiate`.

### 7.5 Extensibility hooks

Provide interfaces or a small optional base component for:

- Once-per-instance pool initialisation.
- Per-lease preparation while inactive.
- Notification after successful activation.
- Before-return cleanup with a reason.
- Final instance disposal.
- Optional completion-state reporting and supported reset participation.

Cache participants once per created instance. Specify order explicitly, using an authored order followed by a stable hierarchy/component order. Do not rely on reflection-order accidents. Invoke teardown participants in reverse preparation order where appropriate.

A prefab without custom hooks is valid. Hooks are required only for game-specific reset/cleanup. Do not require a manually added helper on every prefab when the runtime can add a private tracking component to the clone without changing the source asset.

---

<a id="section-8"></a>

## 8. Instance lifecycle, leases and correctness invariants

### 8.1 Lease identity

A lease identifies the service lifetime, pool/scope, instance slot and monotonically increasing use generation. Increment the generation on every acquisition. Restarting the service changes its epoch; stale callbacks from a previous Play session or enabled lifetime cannot address a new lease.

A copied lease can request return at most once. Timer entries, collision queues, audio completions, async continuations and public calls must validate the captured identity. A generation check protects lifetime operations; it is not a security/authentication mechanism, and it cannot make a raw GameObject reference safe after return.

### 8.2 State model

```text
CREATING -> INACTIVE -> PREPARING -> ACTIVE
                                      |
                                      v
INACTIVE <- RETURNING <- RETURN_PENDING

Any owned state -> DESTROY_PENDING -> DESTROYED
Preparation/hook failure -> retire the affected instance, never publish it as healthy stock.
```

Keep state transitions central. Do not let each automatic-return component independently toggle objects and push into an inactive collection.

### 8.3 Capacity accounting

For each pool:

```text
owned = creating reservations + inactive + preparing + active
        + return pending + returning + destruction pending

owned <= maximum total quantity
```

Reserve capacity before invoking creation or user code. Account for deferred Unity destruction before making that slot available again. Report inactive, active, pending and total counts separately; do not label return-pending objects reusable.

Unity's `ObjectPool<T>` constructor documents internal storage capacity and handling of returned objects; it is not the required all-instance admission policy. Its `defaultCapacity` also does not pre-create objects. Implement the hard cap and real prewarming explicitly. [E1]

**Selected backend:** a small private slot store, free-index collection and instance lookup, not a new general-purpose public pooling framework. This accommodates scoped identities, delayed returns, stale-reference checks, selective idle shrinking and external destruction. Unity's pool utility may be reused internally only where it does not duplicate or undermine the ownership ledger.

### 8.4 Creation and spawn sequence

1. Validate service, definition snapshot, scope, owner, parent and available capacity.
2. Reserve a healthy inactive slot, or reserve creation capacity first.
3. Instantiate under an inactive staging root so the clone cannot begin gameplay before preparation. Do not instantiate active and deactivate afterwards.
4. While still beneath the inactive staging root, set the clone root inactive explicitly before any reparenting. Set up private tracking, cache component bindings, capture supported authored baselines and run explicit pool initialisation.
5. Allocate the new generation and apply scene placement, parent and transform policy while inactive.
6. Reset supported transient state and invoke preparation hooks and the caller's synchronous initialiser.
7. Commit activation state and enable the root. Invoke post-spawn hooks only on a still-valid lease.
8. Arm return monitoring after activation and return success only if the lease remains usable.

Unity's inactive instantiation behaviour can defer `Awake` and `OnEnable`. Therefore prewarming must **not** claim to execute every prefab script's first-use work. Pool-aware preparation must not depend on `Awake` having run; examples should use an idempotent explicit initialisation method that can also be called from `Awake`. Never manually invoke Unity lifecycle messages. Test first activation and later reuse separately. [E2]

If `OnEnable` or a hook immediately requests return or destroys the object, do not return a success result containing an already-invalid lease. Complete cleanup and report the corresponding failure. Reentrant attempts to spawn, stop the service or return another lease must not corrupt reservations.

### 8.5 Return and reuse sequence

1. Validate the captured lease and atomically accept the first return request.
2. Mark it `RETURN_PENDING`, disarm its generation's automatic rules and reject further gameplay access through that lease.
3. Queue one cleanup operation. Collision/trigger callbacks do not directly mutate physics collections or recursively spawn/reuse the same slot.
4. At the safe main-thread boundary, invoke before-return hooks, stop owned effects, clear transient state, deactivate and reparent to the correct inactive root.
5. Clear owner/context references and timestamps that belong to the prior use.
6. Place healthy instances on the free list only after the documented reuse boundary. Faulted instances are retired.

**Selected safety rule:** accepted returns become reusable no earlier than the next frame. This avoids reissuing the same GameObject during the current frame's native callback batch. The API and live counts must disclose that accepted return is not immediate capacity availability. Warm-loop tests must advance the scheduler rather than assume immediate same-stack reuse.

For ordered scene teardown and brick stop, run an explicit cleanup path before destruction; do not leave objects dependent on a runner that is itself being stopped. Suppress recursive `OnDisable`/`OnDestroy` requests arising from the pool's own operations.

### 8.6 External changes

`SetActive(false)` by unrelated code is not automatically a legitimate pool return. Display it as externally disabled while its lease remains owned; require explicit return unless a future explicit policy says otherwise. Parent inactivity is not return either.

Unexpected `Destroy`, missing required components, reparenting outside supported boundaries and pool-root destruction must update bookkeeping exactly once and invalidate affected leases. Do not immediately recreate destroyed objects in an unbounded recovery loop. Retire corrupt instances and report useful warnings.

There is no promise of arbitrary hierarchy reconstruction. Game-owned attachments, event subscriptions and async work must be cleaned up through the custom hooks that created them.

---

<a id="section-9"></a>

## 9. Automatic return rules

### 9.1 Common rule contract

Rules submit a return request containing the captured lease and a specific reason. Only the central runtime can accept the request and move the instance through cleanup. Rules never call ordinary `Destroy` to return a pooled object.

Bind component selections once per clone. A definition may reference components on its prefab asset; resolve those bindings to the corresponding clone components using validated hierarchy/component identities, not ambiguous names or references back to the source prefab. Validate nested prefabs, duplicate child names and variants. Structural changes invalidate cached assumptions rather than silently selecting a different target.

### 9.2 Lifetime

Start the countdown on successful activation, not at definition creation, prewarming or reservation. Support scaled and unscaled clocks, selected per definition. A scaled timer naturally stops progressing when gameplay time does; unscaled expiry continues. Console input focus is not an instruction to pause either clock.

Store deadlines or remaining time in the scheduler. Do not create a coroutine, closure or cancellation source for every ordinary lifetime rule. Returning, destroying, stopping or issuing a new generation invalidates the previous timer.

### 9.3 Particle completion

Support Unity `ParticleSystem` roots and their selected child systems. Use cached live-state checks rather than assuming emission having stopped means every particle is gone. Unity's `IsAlive` also considers whether a system can still produce particles; verify the selected child-handling behaviour. [E4]

Do not double-count overlapping selected subtrees. Account for start delay, finite particles, sub-emitters and paused/looping systems in validation and tests. A known loop with no bounded return route must produce an actionable warning, not a claim that it will complete automatically.

A source prefab's `Destroy` or `Disable` stop action may bypass pool ownership. Validate that condition and configure only the instantiated clone's selected systems for pooling-safe behaviour; never rewrite the user's source prefab automatically. Preserve intentional callback-based user behaviour where compatible.

Do not rely on an uncorrelated `OnParticleSystemStopped` event as sole authority to return a newly reused generation. Polled state and the current generation's arming boundary are the default implementation.

### 9.4 Audio completion

Use `IPoolCompletionSource` or an equivalent explicit participant interface with states:

```text
WAITING_TO_START -> RUNNING <-> PAUSED
                       |
                       v
                   COMPLETED

Any participating state -> FAILED
```

A required participant that has not started is not complete. A paused participant is not complete. An enabled completion rule with no valid selected participants is a validation error, not a vacuously successful condition.

New Geurts game audio uses FMOD under the current technical guidance. Keep FMOD-specific types in a dedicated optional integration, not God or core pooling. Do not treat the Audio starter as an available playback implementation. [R2, R12]

**Selected optional FMOD delivery:** a distinct integration package source under `Integrations~/FMOD/` in the owning repository, ignored by the root package until explicitly installed. Its identity, provisionally `com.geurts.gameforge.objectpooling.fmod`, and version are new proposed work. It declares its real God/Object Pooling dependencies and requires the actual licensed/compatible FMOD integration assemblies. Verify the final package identity and install source before advertising it. Do not invent a Git repository or already-published installation URL.

The FMOD adapter observes the exact event instance owned by that lease. It differentiates paused/starting/stopping/playing/stopped state, checks validity and API result codes, and releases only instances it owns. A failed start is a failure, not successful natural completion. Prefer main-thread polling for this first adapter; native callback optimisation is unnecessary scope. FMOD exposes playback and pause state separately, and release is an asynchronous lifecycle operation. [E6]

For existing Unity AudioSource content, provide an explicitly labelled compatibility participant. `AudioSource.isPlaying == false` alone is insufficient because pausing also returns false. Require adapter-owned playback or explicit pause/start/stop notifications; do not claim reliable inference for arbitrary external AudioSource manipulation. This adapter does not author a new alternative game-audio system. [E3]

Forced return stops the lease's owned playback before reuse. Natural completion can preserve its normal tail because the participant waits for actual completion. Do not stop unrelated music, global buses or sounds owned by another object. Clear old playback references on return.

### 9.5 Completion combination

The selected participant set is frozen for one lease after preparation.

- **All selected completion participants:** the default. Return only when every selected participant has completed successfully.
- **First selected completion participant:** the explicit override. Return on the first successful completion.
- **Independent terminating conditions:** explicit return, lifetime and matching collision/trigger requests do not wait for completion aggregation.

Arm completion monitoring after activation, with at least one frame boundary before interpreting an unstarted finite effect as finished. Explicitly reported zero-duration completion remains valid once the arming boundary has passed. Do not use guessed clip duration as a substitute for observed playback state.

A required participant reporting `FAILED` produces a safe return with reason `COMPLETION_FAILED` and a diagnostic. It must not increment the natural-completion success counter. A participant that simply has not started remains pending, with a warning after a configurable diagnostic grace period; only an enabled lifetime or explicit request ends it automatically.

### 9.6 Collision and trigger return

Support 3D collision/trigger enter and 2D collision/trigger enter as separately selectable rules. Use relay components only for the selected physics family and relevant collider/rigidbody locations.

Filters include allowed layers, optional tag matching, and optional minimum impact threshold where the selected event supplies a meaningful value. Reject unsupported filter combinations rather than substituting fabricated data. Validate tags through supported Editor APIs.

Ignore contacts inside the same pooled hierarchy and optionally an explicitly supplied spawn owner. Any temporary physics-ignore pairs created by this feature must be owned and restored, never left attached to the next lease.

Multiple contacts can arrive during the same simulation step. Coalesce requests per lease and retain the first accepted cause. Queue cleanup until the safe boundary; never release and reacquire the slot recursively inside a physics callback.

The collider body's required setup remains authored game content. Validation explains missing components; it does not silently add a dynamic Rigidbody, change layers, or alter the project's collision matrix.

---

<a id="section-10"></a>

## 10. Reset profile and gameplay extension responsibilities

### 10.1 Supported baseline

| Component/state | Selected behaviour |
|---|---|
| Root transform | Apply spawn pose and optional scale override while inactive. Explicit spawn values win over stored defaults. |
| Selected child transforms | Restore captured local position, rotation and scale when enabled; do not reset every child indiscriminately. |
| Rigidbody / Rigidbody2D motion | Clear supported linear and angular motion; respect kinematic/static body rules. Restore selected authored options only when configured. |
| ParticleSystem | Stop and clear owned particles on return; restore configured playback preparation for the next lease. |
| TrailRenderer | Clear old geometry before showing the next spawn. |
| Owned audio participant | Stop/clear previous playback and prepare new generation tracking. |
| Selected active-state overrides | Restore explicitly selected child states; avoid activating the root before preparation. |
| Custom gameplay state | Call declared hooks. Health, inventory, targets, navigation and subscriptions remain game-owned. |

Use the Unity 6.3-compatible physics property names identified by the active technical guidance. Do not change damping, constraints, collision mode, body type, simulation mode, or gravity merely because motion reset is enabled. [R12]

The initial captured baseline is configuration, not mutable per-lease state. Do not update it from a dirty returned instance. Preserve the source asset and shared materials, meshes and ScriptableObjects.

### 10.2 Ordering

During acquisition: safe physical/transform preparation, supported reset, custom preparation, caller spawn initialiser, activation, post-spawn notification, rule arming.

During return: accept/invalidate use, disarm rules, custom before-return cleanup, stop owned effects/physics participation, clear transient component state, deactivate, remove owner references, inactive storage.

Participants must be able to clean up a partially prepared instance. A failure in one cleanup participant must not prevent the remaining owned resources from being released. Retire the affected instance when a safe reusable state cannot be established.

### 10.3 Custom-code examples to deliver

Provide compiled examples for a projectile receiving direction/owner data before activation, an enemy restoring health and clearing its target, and an effect combining particle and audio completion. Examples must use the actual final interfaces, not placeholders copied from this plan.

Show how a delayed action captures a lease and returns that exact generation. Explain that a saved GameObject reference or a tracking component's current lease can refer to a later use and must not be substituted by a late callback.

An optional per-lease cancellation helper may be offered for custom async work. Document its allocation cost and dispose it on every exit. Built-in timers and completion polling must not allocate such a helper for every spawn.

---

<a id="section-11"></a>

## 11. Prewarming, growth and shrinking

### 11.1 Preparation modes

| Mode | Behaviour |
|---|---|
| On owner activation | Scene configurations schedule their definitions when the owning scene is registered. Persistent startup entries schedule once per service epoch. |
| On first use | The first spawn creates the instance it needs within the cap, then schedules the remaining initial target without blocking that caller. |
| Explicit preparation only | Nothing prewarms automatically. Normal `TrySpawn` still grows lazily within the cap; game code may call preparation ahead of time. |

The target is a healthy **total created quantity**, not an extra idle quantity on top of active instances. Concurrent requests for the same pool share/deduplicate the preparation work. Persistent pools do not re-prewarm every time another scene refers to them.

An explicit preparation result distinguishes completed, cancelled, invalid, capacity-limited and failed creation. Show actual progress such as **6 of 10 initial instances created**. Do not imply the figure measures FMOD bank loading, game readiness, asset downloads or total scene loading.

### 11.2 Scheduling

Use one runtime-owned scheduler with fair progress between pools. Obey both a creation-count budget and elapsed-time budget between calls. Allow preparation to spread across frames even while game time is paused; it must honour owner/service cancellation independently of scaled gameplay timers.

`TrySpawn` may need one immediate creation when no reusable object exists. State clearly that this cold/growth path can cost a frame-time spike; prewarming mitigates it, but a configured cap is not a performance guarantee.

Deduplicate the producer separately from its awaiters. Cancelling one waiter must not cancel work still owned by another live scene/scope. Owner destruction, scope close or service stop cancels the corresponding producer. Never share one single-use Unity Awaitable instance between multiple callers; use an appropriate multi-waiter operation representation and explicit ownership.

### 11.3 Idle shrinking

Record each inactive instance's unscaled return time. An instance becomes eligible after its own idle timeout, not merely because some other instance returned long ago.

At maintenance time, retire only eligible inactive instances while total healthy retained stock would remain at or above the minimum. Active, preparing, return-pending and returning instances are never reclaimed by shrinking. Destruction-pending instances are not counted as healthy retained stock, but still occupy a physical capacity reservation until destruction settles.

Select oldest-idle candidates first so frequently reused stock remains available. Suspend shrinking for a pool while its initial preparation is still filling the same target. Do not oscillate between repeated prewarming and shrinking.

Example acceptance: initial 10, minimum 10, maximum 100. After growth to 60, with 5 active and 55 idle past the timeout, shrinking may retain 5 active plus 5 inactive. It must not force 10 idle instances or destroy any of the 5 active ones.

### 11.4 Configuration edits

Capture an immutable validated definition snapshot when creating a pool. Editing the source asset during Play Mode affects the next pool lifetime, not in-flight objects. The Editor should show **Changes apply next session**.

Do not add live capacity migration, reset-profile conversion or a rollback framework. A future explicit recreate operation is separate scope; this release must not silently destroy active objects because someone edited a maximum value.

---

<a id="section-12"></a>

## 12. Scene ownership and persistence

### 12.1 Distinguish three identities

1. **Pool lifetime:** scene-local or persistent.
2. **Logical lease owner:** the gameplay scene responsible for a spawned object.
3. **Physical Unity scene/parent:** where the instance actually lives and receives physics/lifecycle behaviour.

Do not conflate those identities or infer ownership anew from whichever scene is active when the object returns.

### 12.2 Default placement

Scene-local inactive roots belong to their owning scene. Persistent inactive stock belongs under a pool-owned persistent root. Active instances normally move into the requested gameplay scene and preserve the explicit parent/pose contract. This keeps ordinary scene membership meaningful.

**Keep Active Across Scenes** is available only on persistent definitions. Place such active instances under a valid persistent root or compatible persistent parent from their first activation, not only in response to an unload notification. `DontDestroyOnLoad` preserves root objects and their children; calling it on an arbitrary scene child is not a general solution. [E5]

Reject a persistent-active request that requires parenting under a scene-local object while promising to survive that parent's destruction. Do not silently change the requested parent. Nonuniform scaling and parent changes require dedicated tests and documented transform semantics.

Specialised independently simulated local physics scenes are not a first-release migration guarantee. Reject incompatible persistence/migration requests visibly rather than moving an object into the wrong physics world. Both ordinary 2D and 3D physics remain supported.

### 12.3 Coordinated unload

At the pre-unload boundary:

1. Mark the scene scope closing and reject new scene-owned spawns/prewarm work.
2. Cancel its owned pending preparation and awaiters.
3. Return active objects whose policy is return-with-owner-scene.
4. Move persistent reusable stock out before native destruction; destroy scene-local stock as part of scope teardown.
5. Preserve active instances using the explicit Keep Active override and clear/notify obsolete logical-owner references.
6. Unregister scene configuration, subscriptions and readiness ownership.
7. Permit the underlying scene loader to continue its real unload.

Keep Active does not preserve arbitrary references to destroyed scene objects. A custom ownership-change notification lets game code clear those references. The pooling service does not guess new targets or migrate gameplay state.

Pre-unload preparation is idempotent for one scene/scope identity. If a requested unload is cancelled or fails after that preparation, keep the scope closed until the loader confirms there is no accepted native unload still in progress. It may then explicitly reopen the still-loaded scene as a fresh scope. Already returned/destroyed instances and gameplay effects are not rolled back, and old leases remain invalid. Document that reopening restores the ability to use pools, not the outgoing world's previous gameplay state.

### 12.4 Important limitation: raw Unity unload

Unity's native unload destroys GameObjects associated with the scene. A `sceneUnloaded` notification is therefore too late to promise that an already-destroyed clone was returned for reuse. [E7]

**Selected implementation:** provide a real `PrepareForSceneUnload` hook and call it from optional Scene Loading cooperation before the native unload. Other scene systems must call the same hook before their unload.

For an uncoordinated raw `SceneManager.UnloadSceneAsync` call, safely invalidate leases and remove destroyed instances from accounting. Preserve already-persistent stock, report that reuse-preserving pre-unload was bypassed, and recreate only on later normal demand/preparation. Do not claim this fallback preserved destroyed instances.

### 12.5 Optional Scene Loading cooperation

Add a narrow God-contract-based integration to the existing Scene Loading implementation:

- Before revealing a newly activated scene, collect God-owned `IForgePoolScenePreparation` declarations and await required work within the existing readiness operation. The declaration resolves `IForgeObjectPooling`; a required declaration must fail visibly when that provider is unavailable. Do not schedule a second independent preparation producer.
- Before an outgoing native unload, invoke the optional provider's pre-unload preparation.
- Use runtime scene handles for ownership and existing logical/runtime path mapping only where saved scene paths are needed.
- Propagate real cancellation and preparation failure into the existing readiness/failure path. Do not build a second scene transition, recovery UI or input suspension system.
- Preserve absence/disabled behaviour: Scene Loading still works without Object Pooling. A scene component that explicitly requires blocking pooling readiness must report missing pooling rather than falsely declaring its requested work complete.

These are new hooks, not features verified in Scene Loading 0.1.4. Keep its dependencies God-only with respect to Geurts peers. If direct concrete APIs from both optional bricks become necessary, isolate that part in a separate integration package instead of adding a mandatory peer dependency. [R4, R6]

Existing Scene Loading readiness runs after scene activation and does not prevent destination `Awake`/`OnEnable`. Game code requiring prepared pools must await readiness or explicitly check pool availability. Do not advertise prewarming as a universal barrier before arbitrary scene scripts execute. [R6]

Without Scene Loading, scene markers and explicit preparation still work, and game code can await the same task. Do not seize God's startup capability or replace the normal bootstrap merely to add pooling.

---

<a id="section-13"></a>

## 13. Local-only networking boundary

Pool leases and generation numbers are local bookkeeping, not network identities. No lease is serialised or sent over a transport in this release.

Provide a documented two-phase extension seam where a future networking adapter can acquire an inactive instance, perform its framework-specific setup, then commit activation; it can also veto/defer a requested return until its own despawn work is complete. Keep these low-level operations separate from the simple automatic local `TrySpawn` path.

Reserved inactive instances count toward the maximum and cannot enter normal reuse until the adapter commits or aborts their captured lease. Give each pending adapter operation an explicit cancellation/owner token; scope close or service stop retires unresolved reservations without waiting indefinitely for external work. A late commit fails as stale.

This seam must have tests using a fake adapter, including cancellation and failure. A fake proves local lifetime coordination only, not multiplayer correctness. Do not implement a concrete Netcode adapter, remote procedure calls, replicated authority, host migration or a transport.

Definitions bound to externally controlled lifetime must not silently use local automatic return to bypass the external controller. Local visual effects can continue using ordinary automatic pooling without pretending to be network-spawned objects.

No automatic Unity `Destroy`/network despawn substitution, and no attempt to discover and call arbitrary networking libraries through reflection.

---

<a id="section-14"></a>

## 14. Diagnostics and developer operation

Register an **Object Pooling** topic before logging. Emit through God `ForgeLog`; optional Diagnostics receives it when available, with the established Unity fallback otherwise. Do not emit duplicate output into multiple sinks. [R7]

Per-pool snapshots should expose definition/name, scope and owner identity, service state, active/inactive/pending/total counts, initial/minimum/maximum, peak active count, creations, reuses, shrink destructions, unexpected destructions, capacity failures, preparation progress and last failure.

Count success/failure at the actual transition, not at the start of an operation. Do not report estimated GPU/byte memory usage as measured pool memory.

Register read-only `ForgeInspection` and `ForgeHealthCheck` entries through `ForgeDiagnostics`, owning the tokens through `BrickContext.Own`. Health validation must not spawn objects merely to inspect configuration. A requested destructive stress test is a separate isolated test workflow. [R5, R7]

Proposed command set:

```text
GeurtsGameForge.ObjectPooling.Help
GeurtsGameForge.ObjectPooling.List
GeurtsGameForge.ObjectPooling.Describe
GeurtsGameForge.ObjectPooling.Validate
```

Use actual Quantum Console declarations, descriptions and God's explicit Developer classification. The first release needs no unrestricted runtime spawn/kill/clear command. Avoid creating a new permission system.

**Fallback policy matters:** the reviewed God/Diagnostics contract allows only God's exact verified inventory command when no command-policy owner is active. Registering a pooling command does not mean it can execute with Diagnostics absent. Preserve that gate and show the limitation; use the code interface and Editor inspection instead. Do not weaken fallback policy to make a demo command work. [R7]

Rate-limit repeated capacity, invalid lease and failed participant diagnostics while retaining counters. Normal successful spawning/returning is not logged once per instance by default. Live Editor refresh work stops when the window closes or its runtime context ends.

---

<a id="section-15"></a>

## 15. Lifecycle, threading and failure containment

God owns service startup and stop. Constructors and Editor-only registration do not spawn gameplay objects. Runtime startup creates at most one owned scheduler/root set per service epoch; Editor authoring stays usable without a runtime service. [R4]

On stop, immediately withdraw usable operations, reject new work, invalidate leases, cancel owned preparation, disarm rules, release owned registrations, stop/return or retire owned instances, and dispose the runtime runner. Unity destruction may settle at its normal engine boundary; no owned gameplay behaviour may continue in the meantime. Re-enable must not overlap usable old and new roots or reuse an old epoch.

Support partial startup failure, repeated stop, stop before start, disable during preparation, disable during a return callback, and shutdown with a failing cleanup hook. Continue remaining cleanup after an individual disposal failure.

All GameObject, Transform, component and scene operations run on Unity's main thread. Return a specific thread error before touching Unity state on an unsupported worker-thread call. Adapter callbacks that originate elsewhere must enqueue captured immutable lease data through a supported main-thread boundary.

Reset static facade/provider state for repeated Play sessions, including domain reload disabled. Test all four combinations of domain and scene reload. Do not retain a reference to a stopped God context, stale scene configuration, previous preview, or previous application lifetime.

Keep pooled object state, definition data and service bookkeeping separate. Neither per-lease data nor runtime counters belongs in the God settings file or the source ScriptableObject.

---

<a id="section-16"></a>

## 16. Source layout and change footprint

Preserve existing root package layout and existing assembly identities. The following is a proposed decomposition, not a command to create empty classes or one file per trivial field.

```text
com.geurts.gameforge.objectpooling/
  package.json
  README.md
  CHANGELOG.md
  Runtime/
    ObjectPoolingBrick.cs                         # Extend existing file
    Geurts.GameForge.ObjectPooling.asmdef         # Preserve identity
    link.xml                                     # Update necessary preservation
    Configuration/
      ObjectPoolObject.cs
      ObjectPoolCatalogue.cs
      ObjectPoolingSettings.cs
      ObjectPoolSceneConfiguration.cs
      ObjectPoolResetProfile.cs
    Core/
      ObjectPoolingRuntime.cs
      ObjectPoolingService.cs
      ObjectPoolRegistry.cs
      ObjectPoolInstance.cs
      ObjectPoolScheduler.cs
      ObjectPoolScope.cs
    Lifecycle/
      ObjectPoolLifecycleContracts.cs
      ObjectPoolLeaseController.cs
      ObjectPoolResetPipeline.cs
    AutomaticReturn/
      ObjectPoolReturnScheduler.cs
      ObjectPoolCompletionContracts.cs
      ObjectPoolParticleCompletion.cs
      ObjectPoolAudioSourceCompatibility.cs
      ObjectPoolCollisionRelay2D.cs
      ObjectPoolCollisionRelay3D.cs
    Diagnostics/
      ObjectPoolingDiagnostics.cs
      ObjectPoolingCommands.cs
  Editor/
    ObjectPoolingWindow.cs                       # Extend existing file
    Geurts.GameForge.ObjectPooling.Editor.asmdef  # Preserve identity
    Authoring/
      ObjectPoolAssetCreator.cs
      ObjectPoolObjectEditor.cs
      ObjectPoolSceneAuthoring.cs
    Validation/
      ObjectPoolDefinitionValidator.cs
      ObjectPoolingBuildValidator.cs
    Preview/
      ObjectPoolingPreview.cs
  Tests/
    Editor/                                      # Preserve existing test identity
    PlayMode/
    Shared/
  Samples~/
    Basic Pooling/
    Projectiles and Effects/
    Scene Lifetime/
    Custom Reset and Completion/
  Integrations~/
    FMOD/
      package.json
      Runtime/
      Tests/
      Documentation~/
  Documentation~/
    ObjectPoolingImplementationPlan.md
    GettingStarted.md
    ObjectPoolObjectReference.md
    RuntimeApi.md
    LifecycleAndReset.md
    SceneAndAdapterIntegration.md
    Validation.md
    ImplementationProgress.md
    DecisionLog.md
```

God receives a small new runtime contract/data file and focused tests, not a pooling implementation. Scene Loading receives only the optional preparation and pre-unload hooks plus focused regression checks. Documentation receives the necessary shared contract/release-catalogue changes in its authoritative source repository.

The starter documents required real Quantum Console and Sirenix assembly references. Inspect and preserve or adjust its assembly definitions against the installed assemblies, not imaginary registry packages. Keep all UnityEditor, Odin Editor and shared Editor-theme dependencies out of runtime assemblies. Add the actual required Unity built-in module dependencies for the features used and verify them with Unity resolution.

Use the active technical compliance header for reusable first-party scripts, XML summaries for public APIs, tooltips for serialised fields, private-field underscores, and the prescribed enum style. Author new/edited first-party text as CRLF. Preserve existing asset metadata and leave untouched files alone. [R12]

---

<a id="section-17"></a>

## 17. Implementation milestones

Each milestone includes source, focused tests and relevant documentation. Update the progress checklist with actual evidence, not just files created.

### Milestone 0: inspect and establish the implementation baseline

Read repository instructions and one current manifest-selected documentation snapshot. Inspect the standalone pooling package, God source, optional Scene Loading, actual Unity project version, manifests/lockfile, licensed assembly availability, build profiles and Enter Play Mode settings.

Record which versions are actually local, which are only catalogued, and which source repositories are writable. Establish a dedicated branch and a marked isolated validation project using the supported Windows Editor. Preserve a clean pre-change test baseline and record any pre-existing failures.

Do not open an opted-in Game Forge God dashboard casually in the live project: the reviewed 0.15.0 version has a saved-consent automatic-update-on-opening option. Read/test settings in the isolated fixture rather than accidentally initiating unrelated live updates. [R4]

**Exit gate:** source/installation facts and the bounded change footprint are written down; no unknown dependency is represented as working.

### Milestone 1: definitions and first vertical slice

Add the shared God contract, definition/catalogue types, global settings model, a minimal real creation workflow, and one runtime pool that spawns a prefab, returns by lease and reuses it after the safe boundary.

Implement hard capacity, structured failure, default pose preparation, minimal custom hooks, stale generation protection and stop cleanup from the start. Preserve the existing menu and God registration.

**Exit gate:** create a definition through the real Editor workflow, spawn it through the code interface, return it, reuse the same instance, hit the cap predictably, and disable without leaked behaviour. This is not full release completion.

### Milestone 2: robust lifetime and reset

Complete ownership accounting, pending/destruction states, first-use lifecycle ordering, callback failure containment, cached reset participants, 2D/3D motion reset, trails, selected transforms and custom spawn/return data.

Add tests for reentrant hooks, stale delayed returns, unexpected destruction, disabled parents and repeated service epochs.

**Exit gate:** no invalid or duplicate lease can release a currently reused object; corrupt instances cannot re-enter healthy stock.

### Milestone 3: prewarming, growth and idle shrinking

Implement the three preparation modes, fair shared scheduler, count/time budgets, cancellation, deduplication, per-scene registration, idle age tracking and bounded inactive-only shrinking.

Add real status snapshots. Separate creation target, minimum retention, maximum ownership, and currently reusable count in code and UI.

**Exit gate:** preparation, cancellation, demand during preparation, maximum pressure and shrinking all maintain capacity and lifecycle invariants under deterministic tests.

### Milestone 4: automatic return

Implement lifetime, finite particle completion, completion aggregation, generation-bound participants, 2D/3D filtered collision/trigger relays and existing AudioSource compatibility rules.

Implement the optional FMOD package without introducing core FMOD references. Use actual installed FMOD APIs and own test playback. Preserve failed/paused/not-started distinctions.

**Exit gate:** all four return categories work; all/first aggregation behaves correctly; stale and duplicated completion events cannot affect a later lease. Record real versus unavailable FMOD validation separately.

### Milestone 5: scene lifetime and optional scene preparation

Implement scene-local/persistent stock, logical owner transfer, Keep Active override, safe physical parenting, scope closure, pre-unload cleanup and raw-unload fallback accounting.

Add optional God-contract-based hooks to Scene Loading at its existing readiness and native-unload boundaries. Preserve its cancellation, path mapping, bootstrap behaviour, unsaved scenes and optional dependency boundary.

**Exit gate:** scene tests pass with Scene Loading present and absent, including additive scenes, repeated loads, dirty/untitled Play copies and unload during preparation. No destroyed object is falsely reported as reused.

### Milestone 6: authoring completion and diagnostics

Complete the creation draft workflow, presets, duplicate handling, scene authoring, live tables, isolated preview, build validation, code examples, God-owned health/inspection and the minimal classified command set.

Review actual normal/narrow, docked/floating, light/dark-host, focus, disabled and failure states. Verify opening/selecting is read-only.

**Exit gate:** a designer can create, configure, test and inspect a working pool without hand-editing package source or JSON.

### Milestone 7: integration, performance and release evidence

Run the full acceptance matrix, Windows Editor tests, Windows Mono player checks and non-development Windows IL2CPP/High stripping checks in the isolated fixture. Measure steady-state allocations and reuse behaviour with diagnostic noise disabled.

Finish reference docs, compiled examples, optional adapter instructions and evidence. Remove obsolete starter wording only for functionality actually delivered. Reconcile release versions and real immutable sources before any authorised publication.

**Exit gate:** every required surface is either supported by executed evidence or explicitly marked blocked/unverified. No overall complete-release claim while a required functional category remains unimplemented.

---

<a id="section-18"></a>

## 18. Acceptance test matrix

These are **required planned cases**, not tests already authored or executed. Combine parameterised cases where sensible, but retain traceability to the behaviours. Use deterministic fake clocks, creation faults and callback ordering for logic tests, then verify Unity-specific behaviour in Play Mode and players.

### 18.1 Definitions, ownership and core lifetime

| Case | Scenario | Pass condition |
|---|---|---|
| T01 | New General definition | All defaults are valid; no unselected expiry/collision rule is silently enabled. |
| T02 | Negative, nonfinite or inverted settings | Validation rejects the exact field combination with an actionable message. |
| T03 | Missing prefab or scene-object template | Creation/registration fails without mutating existing content. |
| T04 | Two definitions use one prefab | Independent policy, capacity and counters. |
| T05 | Duplicate definition identity | Detected deterministically; explicit repair, no silent import-time rewrite. |
| T06 | Capacity one | First spawn succeeds; second fails; accepted return is pending; reuse succeeds only after the safe boundary. |
| T07 | Capacity under nested spawn callbacks | Creation reservations prevent the total exceeding maximum. |
| T08 | Creation throws or yields invalid object | Reservation is released/retired correctly, no ghost active slot. |
| T09 | Duplicate return | One acceptance and one rejection; no duplicate free entry or cleanup. |
| T10 | Old timer after reuse | New generation remains active. |
| T11 | Old completion after stop/re-enable | New service epoch is unaffected. |
| T12 | Wrong pool/service lease | Rejected without touching another instance. |
| T13 | Return or destroy during initialiser/OnEnable | Caller does not receive an already-invalid successful lease. |
| T14 | Stop during spawn/return hook | Cleanup completes without reentrant ledger corruption. |
| T15 | Deferred destruction then new spawn | Capacity reservation remains until destruction settles. |
| T16 | External destruction, active and inactive | Exactly one removal from bookkeeping, no automatic infinite recreation loop. |
| T17 | Parent or root externally disabled | No accidental implicit return; visible diagnostic state. |
| T18 | Main-thread violation | Specific failure before Unity state access. |
| T19 | First activation versus reused activation | Correct explicit pool initialisation and preparation ordering; no claim that prewarm invoked Awake. |
| T20 | Generation/slot identity boundaries | No wraparound can issue an ambiguous live identity; retire a slot on simulated exhaustion. |

### 18.2 Preparation, growth and shrinking

| Case | Scenario | Pass condition |
|---|---|---|
| T21 | On-owner-activation prewarm | Exactly one shared initial target per pool scope. |
| T22 | On-first-use | First spawn is valid; remaining preparation is scheduled within the cap. |
| T23 | Explicit-only mode | No automatic prewarming; explicit preparation and lazy demand both work. |
| T24 | Several pools prepare together | Shared count/time budgets and fair progress; no per-pool multiplication of the budget. |
| T25 | Several callers prepare one pool | No duplicate instances beyond the requested total target. |
| T26 | Cancel one waiting caller | Other owned preparation remains valid. |
| T27 | Scene unload or stop while preparing | Producer and ownership terminate cleanly; cancelled is not reported ready. |
| T28 | Demand during prewarm | Active plus inactive plus pending ownership stays within maximum. |
| T29 | Shrink after idle timeout | Only eligible inactive surplus is removed. |
| T30 | Shrink with active objects | The Section 11 example retains 5 active plus 5 inactive, not 10 inactive. |
| T31 | One inactive object is reused repeatedly | Its idle age resets; older eligible stock shrinks first. |
| T32 | Minimum zero | Fully idle stock may shrink to zero without destroying active leases. |
| T33 | Game time paused | Unscaled preparation/shrink progress and selected lifetime clock behave independently. |
| T34 | Repeated maintenance | No shrink/prewarm oscillation or unbounded work on one frame. |
| T35 | Definition edited during Play | Current snapshot stays stable; next lifetime sees the edit. |

### 18.3 Return and reset

| Case | Scenario | Pass condition |
|---|---|---|
| T36 | Scaled/unscaled lifetime | Expiry respects the selected clock and starts at activation. |
| T37 | Zero lifetime | Safe queued return, no recursive acquisition failure or stack overflow. |
| T38 | Particle emission stops before last particle dies | Return waits for the selected live particles to finish. |
| T39 | Delayed, child and looping particles | Correct state or visible unsupported/unbounded warning; no false completion. |
| T40 | Particle stop action originally destroys/disables | Clone-safe behaviour works; source prefab bytes remain unchanged. |
| T41 | Particle finishes before audio | All-completion default retains the lease until both finish. |
| T42 | First-completion override | The first successful selected participant causes one return. |
| T43 | Required participant unstarted/paused/failed | No false natural completion; failure follows the documented diagnostic return policy. |
| T44 | Empty or broken completion binding | Validation fails rather than instantly returning. |
| T45 | Native audio paused | Compatibility adapter does not equate `isPlaying == false` with successful completion. |
| T46 | Real FMOD playback, pause and stop | Correct state transitions, ownership and release with the exact installed integration version. |
| T47 | FMOD start failure/invalid handle | Explicit failure, no silent natural-completion success. |
| T48 | FMOD absent | Core pooling compiles and runs; optional integration is clearly unavailable. |
| T49 | 2D and 3D collision/trigger filters | Selected valid contacts return; disallowed contacts do not. |
| T50 | Child colliders and several contacts per step | Exactly one accepted return, no stale callback affecting a later use. |
| T51 | Self/owner collision ignore | Behaviour is scoped; created ignore pairs are restored before reuse. |
| T52 | Spawn position, rotation, scale and parent | Request precedence is correct; no first-frame appearance at the previous pose. |
| T53 | Dynamic and kinematic/static bodies | Motion reset is valid without unwanted body-type or project-setting changes. |
| T54 | Trails, particles and owned audio reuse | No previous-generation trail, particle or sound is carried over. |
| T55 | Enemy custom reset | Health/target example resets through its explicit hook, not reflection. |
| T56 | Reset/cleanup hook throws | Other cleanup continues; faulty object never returns as healthy stock. |
| T57 | Source assets/shared resources | No mutation of original prefab, shared material or definition. |

### 18.4 Scenes, integration and preservation

| Case | Scenario | Pass condition |
|---|---|---|
| T58 | Two additive scenes use one scene-local definition | Separate scopes/caps; unloading one leaves the other valid. |
| T59 | Persistent pool, default active policy | Active outgoing-scene leases return before coordinated unload; stock survives. |
| T60 | Persistent pool, Keep Active override | Active object survives with safe physical parent and valid lease. |
| T61 | Keep Active with incompatible scene-local parent | Rejected visibly rather than promising impossible persistence. |
| T62 | Logical owner transfer | Only the new owner's unload affects the transferred lease. |
| T63 | Raw uncoordinated Unity unload | Destroyed instances are invalidated/accounted for, not falsely described as reused. |
| T64 | Scene Loading absent/disabled | Core scene markers and explicit code preparation work without a compile dependency. |
| T65 | Optional blocking readiness and failed unload | Required declarations fail when pooling is unavailable; reveal waits for real work; cancellation/failure does not become success. A settled failed unload can explicitly reopen a fresh scope without reviving old leases. |
| T66 | Dirty/untitled Play copies | Runtime ownership uses handles; existing logical-path mapping is respected; original scene bytes/unsaved work stay intact. |
| T67 | Same scene loaded more than once | Handles distinguish instances; path/name alone does not merge their pools. |
| T68 | All four Enter Play Mode reload combinations | Repeated sessions produce no old providers, duplicate runners or callbacks. |
| T69 | Disable/enable and partial start | No simultaneous usable old/new service and no stale lease revival. |
| T70 | External-lifetime fake adapter | Reservations count toward the cap; inactive acquisition, commit, cancellation, stale commit, deferred return and failure clean up locally; no network claim. |

### 18.5 Authoring, diagnostics and deployment

| Case | Scenario | Pass condition |
|---|---|---|
| T71 | Open window/select definition | No assets, settings or scenes are written and no gameplay objects are created. |
| T72 | Create/cancel/duplicate/Undo | Exact intended assets and identifiers; cancellation preserves the project. |
| T73 | Existing asset name and concurrent file changes | No silent overwrite or mutation outside the selected destination. |
| T74 | Scene configuration authoring | Explicit scene edit with Undo; existing configurations reused. |
| T75 | Preview close/reload/failure | Only preview-owned resources are disposed; current game scene is unchanged. |
| T76 | Editor theme and layout | Actual normal/narrow/docked/floating, focus and failure states remain readable. |
| T77 | JSON persistence | God enabled state retained; global settings persist; runtime data not written into assets. |
| T78 | Build asset resolution | Selected catalogue, definitions, prefabs and samples work in a player without AssetDatabase. |
| T79 | Diagnostics present/absent | One log route, useful Editor/code inspection, no forbidden fallback-command bypass. |
| T80 | Health/inspection/command metadata | Read-only checks do not spawn; classification and actual command execution agree. |
| T81 | Package disable/remove/update | Settings/lifecycle semantics preserved; unrelated and game-authored assets untouched. |
| T82 | Windows Mono and IL2CPP High stripping | Discovery, hooks, prefabs and return rules function in the real resulting players. |
| T83 | Warm steady-state profiling | Scope-specific allocation and creation/destruction measurements are recorded, not assumed. |
| T84 | No required peer packages | Core package resolves/runs with only its required God/licensed dependencies and relevant Unity modules. |

### 18.6 Interview traceability

| Decisions | Main cases |
|---|---|
| U01 prefab/GameObjects | T03, T04, T19, T52, T57 |
| U02/U03 Inspector and creation workflow | T01-T05, T71-T78 |
| U04 extensive automation | T21-T51, T59-T65 |
| U05 pool lifetime | T58-T67 |
| U06 bounded growth | T06-T08, T15, T28 |
| U07 local-only integration points | T48, T64, T70, T84 |
| U08 configurable prewarming | T21-T28, T65 |
| U09 shrinking | T29-T35 |
| U10 automatic returns | T36-T51 |
| U11 reset/hooks | T13-T20, T52-T57 |
| U12 2D/3D | T49-T53, T82 |
| U13 active persistence override | T59-T63 |
| U14 delegated defaults | T01, T30, T41-T44 and relevant configuration cases |

---

<a id="section-19"></a>

## 19. Performance and evidence requirements

### 19.1 Required measurements

Use an isolated fixture with the exact Editor/player version, backend, build configuration, hardware and enabled rules recorded. Separate these paths:

| Workload | What to record |
|---|---|
| Cold first spawn | Creation/preparation cost and first activation behaviour. |
| Prewarmed steady reuse | Pool-owned managed allocation, instance reuse count and no unnecessary creation/destruction. |
| Burst growth | Peak owned count, cap failures and frame-time distribution during creation. |
| Particle/audio monitoring | Cost versus number of active selected participants, with real backend details. |
| Idle shrinking | Maintenance cost, destruction count and retained floor. |
| Repeated scene changes | Root/component counts, live subscriptions and stable resource ownership after teardown. |

Exercise small and larger author-configured capacities, for example 100 and 1,000, and a 10,000-cycle reuse sequence. These are test workloads, not promises of supported object counts on every machine. Advance the frame boundary between return and reuse.

Target zero avoidable managed allocations in the warmed core spawn/return bookkeeping path and idle scheduler. Measure that target. Exclude and report cold creation, explicit async preparation, optional cancellation helpers, user hooks and requested diagnostic formatting separately. Do not publish a blanket **zero allocations** claim for the entire GameObject hierarchy or FMOD integration.

No LINQ, repeated `GetComponents`/scene-wide discovery, dynamic reflection or string formatting in the normal per-lease hot path. Cache bindings and participants, reuse working buffers, and enable polling only for active rules that require it. Private storage may grow deliberately outside steady state; do not preallocate arbitrary huge arrays just to make a benchmark appear allocation-free.

No forceful global garbage collection or `Resources.UnloadUnusedAssets` during ordinary return/shrink. A reduction in instance count is not proof of a corresponding operating-system memory reduction.

### 19.2 Evidence locations and truthful reporting

Store package-specific instructions/results in `Documentation~/Validation.md`. Store larger integration fixtures, reports, screenshots and player logs in the existing integration repository's `Evidence/ObjectPooling/<version>/` when authorised. This is a proposed new evidence subfolder, not an existing record.

Evidence should include exact commands/runner methods, selected project/build profile, start/end versions, source commits, test result files, fail/skip explanations, screenshots from actual UI, and measured profiling conditions. Do not put licensed third-party binaries, credentials, machine secrets or user-specific absolute paths into public evidence.

A useful result table is:

| Surface | Status | Evidence | Remaining limitation |
|---|---|---|---|
| Source/static review | Pass / fail / not run | Exact checks | What static review cannot establish |
| Edit Mode | Pass / fail / not run | Test output | Skips and environment limits |
| Play Mode | Pass / fail / not run | Test output | Missing matrix cases |
| Windows Mono | Pass / fail / not run | Build/player output | Backend-specific gaps |
| Windows IL2CPP | Pass / fail / not run | Build/player output | Stripping/adapter gaps |
| Native Editor presentation | Pass / fail / not run | Screenshots and interactions | Untested skin/scaling |
| FMOD playback | Pass / fail / not run | Exact FMOD/test event setup | Missing integration/banks |
| Performance | Measured / not measured | Profiler capture | Workload/hardware limits |

This handoff itself has **not run** any of these implementation checks.

---

<a id="section-20"></a>

## 20. Versioning and release order

The document version is separate from every package version. Do not publish changed package contents under the old number. One unreleased implementation update can share one new version across intermediate edits; separately published checkpoints need their own new versions. [R1]

| Owner | Proposed version action, assuming reviewed baseline still holds |
|---|---|
| Object Pooling 0.1.0 | Advance to 0.2.0 for the first complete functional implementation. |
| God 0.15.0 | Advance to a new compatible minor release, provisionally 0.16.0, if adding the shared pooling contract. |
| Scene Loading 0.1.4 | Advance to a new compatible minor release, provisionally 0.2.0, for optional preparation/unload cooperation. |
| Optional FMOD integration | First independently versioned package, provisionally 0.1.0; not an existing published product. |
| Authoritative documentation 0.24.2 | Advance as required for changed shared contract guidance and catalogue metadata, provisionally 0.25.0 when publishing new contract functionality. |

These numbers are planning candidates, not claims of release availability. Re-read actual versions before making changes and choose a version greater than the latest published one. Do not downgrade unrelated repositories or falsely claim a version that another concurrent update has already used.

Required metadata alignment includes each affected `package.json`, runtime-reported version, README/version references, changelog, minimum God dependency, tests that assert metadata, and the authoritative catalogue's verified immutable source.

Suggested publication dependency order, only when publication is authorised:

1. Finalise and validate the God contract update.
2. Validate Object Pooling against that real God release and finalise its package.
3. Validate optional Scene Loading cooperation against the same contract without making Object Pooling mandatory.
4. Finalise the optional FMOD package only with its real prerequisites and recorded validation state.
5. Update the authoritative documentation/catalogue to the exact published identities and commits/tags; run its validators.
6. Perform a fresh installation and update-from-starter check in an isolated project.

Do not add Git URLs to package dependency fields, mark invented sources released, or change the user's live package pins without the relevant explicit operation. Local sibling sources may be used in the marked validation project through supported Unity Package Manager development workflows. [R4]

This Markdown delivery does not bump or modify any repository package; its own document version is 1.0.0.

---

<a id="section-21"></a>

## 21. Required documentation and final delivery

Codex must deliver the implemented source and the following documentation, proportionate to the actual final API:

| Document | Required content |
|---|---|
| Getting Started | Dependencies, creation workflow, scene configuration, first working spawn/return and failure handling. |
| Object Pool Object Reference | Every field, selected defaults, validation, preset behaviour, scope and asset ownership. |
| Runtime API | Real signatures, result semantics, lease validity, deferred reuse, initialiser and prepared-scene examples. |
| Lifecycle and Reset | First activation versus reuse, supported component reset, custom hooks, cleanup and external modification limitations. |
| Scene and Adapter Integration | Pre-unload requirement, raw-unload fallback, readiness boundary, local-only networking seam and optional FMOD setup. |
| Validation | Actual results and unavailable checks, exact tools/versions and reproduction steps. |
| Implementation Progress | Milestone checklist linked to tests and changed files, not unsupported completion percentages. |
| Decision Log | Substantive changes from this plan with reasons and affected behaviour. |
| Changelog | Real package changes and version alignment, distinguishing starter from functional release. |

### 21.1 Definition of done

- [ ] All approved decisions U01-U14 are implemented or explicitly identified as a remaining blocker.
- [ ] The designer creates Object Pool Objects through the existing Editor window.
- [ ] Prefab instances prepare, spawn, return and safely reuse through the real code interface.
- [ ] Hard-cap failures and every ownership state preserve the maximum.
- [ ] Scene-local/persistent pools and the active-object override have verified semantics.
- [ ] Prewarming and shrinking honour their independent settings and budgets.
- [ ] Lifetime, particle, audio and collision/trigger return are delivered, including both physics families.
- [ ] Automatic supported reset and custom hooks are reliable on first use and reuse.
- [ ] Stale callbacks, duplicate returns, destroyed objects and reentrant failures cannot corrupt live leases.
- [ ] God remains the only mandatory Geurts dependency of the core package.
- [ ] Optional integrations are genuinely optional and their real validation limits are stated.
- [ ] Editor authoring preserves user content, Undo, package identities and the shared theme.
- [ ] Applicable acceptance cases and Windows player/stripping checks have executed evidence.
- [ ] Performance statements match measured conditions.
- [ ] Package metadata, docs, examples and any authorised catalogue changes agree.
- [ ] No new networking implementation, competing manager, unrequested live upgrade or commercial asset redistribution was introduced.

### 21.2 Human-only blockers, when actually encountered

The user may need to provide licensed Odin, Quantum Console or FMOD access, an installed Windows Unity module, authenticated private repository access, or a usable FMOD event/bank fixture. Do not assume these are missing; inspect first.

Do not shift automatable source work, asset creation or validation steps to the user when Codex has the correct tools and authority. Where a tool or licensed dependency is genuinely unavailable, complete unblocked work, report the exact missing capability and do not mark the affected surface passed.

### 21.3 Final Codex report format

Use a brief summary followed by changed repositories/versions, completed milestones, actual tests and player results, unresolved blockers, and the exact run/install instructions. Include source paths and evidence locations. Clearly distinguish **implemented**, **compiled**, **tested**, and **published**.

---

<a id="section-22"></a>

## 22. Source register

Repository facts above derive from the following reviewed sources. The architecture, new APIs, defaults, file decomposition and test cases are this plan's selected implementation design, not assertions that the repositories already contain those features.

### R1. Documentation entry and manifest

Repository: `Geurtsy/GeurtsGameForge_Documentation`<br>
Commit: `918a6768179ca284e3940706378d3e0357b4d612`<br>
Documentation version: 0.24.2.

- `https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/918a6768179ca284e3940706378d3e0357b4d612/AI_READ_FIRST.md`
- `https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/918a6768179ca284e3940706378d3e0357b4d612/GeurtsTechniqueManifest.md`

### R2. Current release catalogue

- `https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/918a6768179ca284e3940706378d3e0357b4d612/GeurtsTechniques/GeurtsBrickCatalogue.json`

The catalogue records advertised immutable release sources; it is not proof of installation in the user's current Editor.

### R3. Object Pooling starter source

Repository: `Geurtsy/com.geurts.gameforge.objectpooling`<br>
Commit: `8158f3e2c46b7754edf45a6d12258c5d6b969ea7`.

- `https://github.com/Geurtsy/com.geurts.gameforge.objectpooling/blob/8158f3e2c46b7754edf45a6d12258c5d6b969ea7/README.md`
- `https://github.com/Geurtsy/com.geurts.gameforge.objectpooling/blob/8158f3e2c46b7754edf45a6d12258c5d6b969ea7/package.json`
- `https://github.com/Geurtsy/com.geurts.gameforge.objectpooling/blob/8158f3e2c46b7754edf45a6d12258c5d6b969ea7/Runtime/ObjectPoolingBrick.cs`
- `https://github.com/Geurtsy/com.geurts.gameforge.objectpooling/blob/8158f3e2c46b7754edf45a6d12258c5d6b969ea7/Editor/ObjectPoolingWindow.cs`
- `https://github.com/Geurtsy/com.geurts.gameforge.objectpooling/blob/8158f3e2c46b7754edf45a6d12258c5d6b969ea7/Tests/Editor/ObjectPoolingStarterTests.cs`

The default-branch package manifest was checked again during this handoff and still reports 0.1.0; its blob SHA is `1c19cb32be2d2cf299b21288e820cd7a2722d945`.

### R4. Brick Contract

Version 1.7.0, from the same R1 documentation commit.

- `https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/918a6768179ca284e3940706378d3e0357b4d612/GeurtsTechniques/GeurtsBrickContract.md`

### R5. God runtime interfaces

God 0.15.0 source at `427bec2159a171cf811fa12792b7275f44f04b79`.

- `https://github.com/Geurtsy/com.geurts.gameforge.god/blob/427bec2159a171cf811fa12792b7275f44f04b79/Runtime/BrickContext.cs`
- `https://github.com/Geurtsy/com.geurts.gameforge.god/blob/427bec2159a171cf811fa12792b7275f44f04b79/Runtime/BrickSettings.cs`
- `https://github.com/Geurtsy/com.geurts.gameforge.god/blob/427bec2159a171cf811fa12792b7275f44f04b79/Documentation~/GettingStarted.md`

### R6. Scene Loading integration guide

Scene Loading 0.1.4 at `5da198a2202c0138b2af9d202adbd57468ce7981`.

- `https://github.com/Geurtsy/com.geurts.gameforge.sceneloading/blob/5da198a2202c0138b2af9d202adbd57468ce7981/Documentation~/GettingStarted.md`

### R7. Diagnostics Technique

Version 0.3.10, from the R1 documentation commit.

- `https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/918a6768179ca284e3940706378d3e0357b4d612/GeurtsTechniques/GeurtsDiagnosticsTechnique.md`

### R8. AI Agent Setup Technique

Version 2.0.2, from the R1 documentation commit.

- `https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/918a6768179ca284e3940706378d3e0357b4d612/GeurtsTechniques/GeurtsAIAgentSetupTechnique.md`

### R9. Integration-project files

Read from the default branch on 29 September 2026. The blob fingerprints distinguish the inspected contents from later changes; these are not claimed as the user's local installed state.

- `https://github.com/Geurtsy/GeurtsGameForge/blob/main/UNITY_TEST_GeurtsGameForge/ProjectSettings/ProjectVersion.txt`<br>
  Blob: `d670d0dc927e27dfee1fa8a4fb46a29d656df006`.
- `https://github.com/Geurtsy/GeurtsGameForge/blob/main/UNITY_TEST_GeurtsGameForge/Packages/manifest.json`<br>
  Blob: `1394effbe319c9bdc879d048e4d61976fb51ca4f`.
- `https://github.com/Geurtsy/GeurtsGameForge/blob/main/UNITY_TEST_GeurtsGameForge/Packages/packages-lock.json`<br>
  Blob: `dfaf537fbf6e0a075863ca938dd354e8980102e4`; relevant leading package entries inspected.

### R10. Editor UI Theme Technique

Version 1.2.0, from the R1 documentation commit.

- `https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/918a6768179ca284e3940706378d3e0357b4d612/GeurtsTechniques/GeurtsEditorUIThemeTechnique.md`

### R11. Folder Structure Technique

Version 0.13.1, from the R1 documentation commit. Codex must also read the corresponding Folder Structure Definition before implementing a managed-folder operation; this plan does not expand that operation's authority.

- `https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/918a6768179ca284e3940706378d3e0357b4d612/GeurtsTechniques/GeurtsFolderStructureTechnique.md`

### R12. Technical and Automation Techniques

Technical version 0.12.13; Automation version 0.9.1, from the R1 documentation commit.

- `https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/918a6768179ca284e3940706378d3e0357b4d612/GeurtsTechniques/GeurtsTechnicalTechnique.md`
- `https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/918a6768179ca284e3940706378d3e0357b4d612/GeurtsTechniques/GeurtsGameForgeAutomationTechnique.md`

### Engine and audio reference checks

The following primary references were checked to resolve specific implementation hazards. They supplement project guidance; they do not supply the user's design decisions. FMOD's reference version is not a prescription to upgrade the installed integration.

| Identifier | Primary reference | Relevant point |
|---|---|---|
| E1 | Unity 6.3 ObjectPool constructor | Internal capacity is not actual prewarming; returned-object storage limits do not implement this plan's total ownership gate. |
| E2 | Unity 6.3 Object.Instantiate | Inactive hierarchy instantiation and first lifecycle callbacks. |
| E3 | Unity 6.3 AudioSource.isPlaying | Pause is not distinguishable from completion by this property alone. |
| E4 | Unity 6.3 ParticleSystem.IsAlive | Child checks and remaining/live particle completion. |
| E5 | Unity 6.3 DontDestroyOnLoad | Persistent root and child hierarchy behaviour. |
| E6 | FMOD Studio EventInstance API 2.03 | Playback/pause state, validity and event release ownership. |
| E7 | Unity 6.3 SceneManager.UnloadSceneAsync | Native scene unload destroys its GameObjects. |
| E8 | Unity 6.3 Resources system introduction | Build inclusion and runtime Resources loading. |

```text
E1 https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Pool.ObjectPool_1-ctor.html
E2 https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Object.Instantiate.html
E3 https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AudioSource-isPlaying.html
E4 https://docs.unity3d.com/6000.3/Documentation/ScriptReference/ParticleSystem.IsAlive.html
E5 https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Object.DontDestroyOnLoad.html
E6 https://www.fmod.com/docs/2.03/api/studio-api-eventinstance.html
E7 https://docs.unity3d.com/6000.3/Documentation/ScriptReference/SceneManagement.SceneManager.UnloadSceneAsync.html
E8 https://docs.unity3d.com/6000.3/Documentation/Manual/LoadingResourcesatRuntime.html
```

## Fun Fact

The planned lease system gives each reuse a new identity. The same projectile GameObject can come back for another job without an old timer being allowed to return its new lease.

# Object Pooling Editor authoring — 0.6.0

This scoped adoption uses God 0.32.0 and Commandments 0.44.3 at cbffabf018121b118ee84318b95b996836bc822a. It preserves the package identity, public Validate/Create/Configure/preview/runtime APIs, serialized field names and existing asset GUIDs/identifiers. Users install released updates manually.

## Workflows and shared rules

The standalone window and its God-owned embedded view use Authoring, Scenes and runtime, Preview, and Settings and help tabs. Inactive tabs expose current descendant findings through text and distinct severity icons. Every content section is boxed and collapsible; status, Cancel creation draft and Close preview remain outside the collapsible content. Switching tabs or expansion keeps draft values; view reconstruction retains its existing settings draft and selected catalogue. Selection, active-scene/Play context, Undo, project and object changes invalidate owned caches. Close/reconstruction disposes callbacks, schedules, draft inspectors, previews and property trees.

Definition inspectors use the same all-applicable rule core as runtime validation. `ObjectPoolObject.Validate()` retains the fail-fast first-message contract and avoids allocating the new issue records on its runtime path. `ValidateIssues()` returns read-only contextual results for authoring. `ObjectPoolAuthoring.ValidateIssues()` adds the same project prefab/tag/duplicate-identity checks used by explicit Create/Validate. Inspectors and window summaries consume those results without logging or changing data. Capacity and automatic-return findings can be shown even when the Prefab section is independently invalid.

Catalogue/scene inspectors include per-entry definition and startup-scope checks. Identical repeated references remain supported. AudioSource compatibility describes missing playback content and external-source review without replacing its existing runtime behavior. Settings uses its existing pure validation; informational or unselected workflows retain explicit Not checked/Unavailable evidence.

Routine missing-selection, invalid-draft/settings and preview-prerequisite cases explain inline before admission. Unexpected operational failures retain ForgeLog; appearance does not suppress genuine failures or change Diagnostics capture. Fixes remain explicit and keep Undo. Existing authored assets and chosen destinations are untouched. New suggested names use DATA_ObjectPooling_Catalogue, DATA_ObjectPooling_<Description> and CTRL_ObjectPooling_SceneConfiguration. Keep existing Resources keys for existing content; for a newly named catalogue, explicitly save its actual Resources key in Settings.

## Recorded validation

Final source candidate: 62372ece0bde8f3fdc9fd7e67b08b9106740d47e. Windows Unity 6000.6.3f1, Odin 4.0.2.4, Quantum Console 2.6.7, God 0.32.0 at 9be6c1c6f8bd3d7a7d2e598fe600276b9fae2ec1, Diagnostics 0.8.0 and Scene Loading 0.5.0 at their published immutable revisions. Exact package pins, probe checks and changed binary hashes are in AuthoringValidationEvidence.json.

All 70 current Pooling Editor cases passed, with no failures/skips. Seven new regressions cover independent hidden findings, first-error API preservation, Undo/clearing, multi-object context, catalogue startup/entry context, mutation/log-free checks, preview admission, native window navigation, collapsed draft findings and inactive Settings warnings, preserved draft values, always-reachable cancellation and new default naming. Existing core, asset creation/Undo, preview and audio ownership checks remain present.

Diagnostics 67/67 and Scene Loading 129/0/1 passed against 041a8bf, whose runtime/shared definition rules are identical to the final candidate; the SceneLoading symlink case lacked Windows privilege 1314. Actual integrated Editor Play passed 34/34 against 058b94d, also with identical runtime rule code. Later production changes affect Editor preview/scene summaries, context invalidation and a retained-bootstrap tooltip. Final Mono Low and IL2CPP High builds each succeeded (0 errors, 13/16 warnings); both final players passed 34/34 and exited 0. Native application identity uses the owner Mono assembly and IL2CPP GameAssembly hashes, not Unity's generic launcher executable.

The first native window test assumed immediate navigation dispatch, corrected with focused controls and bounded native-time waits. V2 exposed empty foldout identities when an empty finding filter was used; the window now declares stable native section names. The first broad command omitted Diagnostics due an incorrect assembly name; the corrected exact three-assembly run included266 cases. All failed attempts remain in the isolated evidence folder, with no assertion removal or vendor/cache patch. The extra embedded-probe helper initially needed fully qualified PackageManager.PackageInfo; owning production source was unaffected.

Native God-embedded verification also passed 9/9 on the final candidate: independent view identity, pinned Back outside owner scrolling, workflow navigation and all eight sections, reachable cancellation, inactive preview warning, embedded cleanup and retained standalone view. It uses supported native window/control APIs with synthetic navigation; it does not represent physical keyboard or the full rendered matrix.

## Remaining acceptance and human path

The complete rendered normal/narrow, docked/floating, light/dark and normal/high-scale matrix remains unverified, along with physical keyboard/input/device acceptance. Synthetic native control events and successful control/behavior checks do not certify that matrix.

In a separate licensed project after manual installation: open Pooling standalone and inside God; select invalid definitions, collapse capacity/automatic-return groups and switch away from affected tabs; correct fields and Undo/Redo, compare multi-object context, create/cancel/duplicate definitions, configure a scene and start/close bounded preview. Check text and distinct icons, long names/findings, scrolling/focus, disabled/busy/Play explanations, safe cancellation and pinned Back navigation across the full matrix. Confirm assets, prefab modifications, IDs and authored values are preserved; unexpected real failures must still reach the established log route.

This package supplies scoped verified adoption. Remaining God settings/tool surfaces, other owner adoption, full rendered acceptance and optional FMOD vendor lifetime are separate compliance programme work. This record does not certify the whole framework.

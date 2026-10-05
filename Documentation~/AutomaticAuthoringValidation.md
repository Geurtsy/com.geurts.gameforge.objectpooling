# Automatic authoring and readable help — Object Pooling 0.7.0

Unity 6000.6.3f1 on Windows passed **86/86 Edit Mode checks**, with no failures or skips, using Git candidate `bfba00aaed60e3269e27c1fbb0447bef36a3b85d`, God 0.33.3 at `24c332edcba6b26c191469724a20386d94f1e151`, Unity Test Framework 1.8.0, licensed Odin Inspector 4.0.2.4 and Quantum Console 2.6.7. Final publication adds only this evidence and guide links; the tested Runtime, Editor, Tests and package manifest trees are unchanged.

The private fixture at `C:/gf/ph7` resolved both Forge packages from immutable HTTPS Git commits. Its result XML and complete logs remain in `Evidence/EditorTestsV2.xml` and `Evidence/EditorV2.log`; Unity reported test completion with exit code 0. The earlier candidate `af1ae3a851da328079800a65b0ceae16a3e75044` passed 84 checks before two additional preservation/settings cases were added. Licensed plugins and fixture content are not distributed.

The new checks exercise actual AssetDatabase creation, missing parent folders, catalogue reuse through Resources, exact existing paths/GUIDs/metadata, duplicate Resources-key rejection, wrong-type and unimported metadata collisions, invalid relative keys, unique Naming-compatible definition filenames, prefab byte preservation and Undo registration. The native window's Create callback creates and registers a definition without a save dialog, connects the configured catalogue key, retains God's disabled flag and unrelated persisted settings, and leaves unsaved settings edits in memory. Opening and cancelling remain read-only.

Native UI Toolkit checks verify four padded help sections, 18-point headings, 14-point wrapped body text and paragraph gaps at 1000-point and 360-point window widths. The shared God theme, existing sections, statuses, Odin drafts, navigation, preview and cancellation remain in use. These checks verify native layout and callback behavior; they do not certify rendered pixels, actual docking, both host skins, high DPI or physical keyboard/pointer behavior. Those visual environments remain **unverified** and need review in the user's normal Editor. No desktop control was used for testing and no live consumer was changed.

There is no runtime pooling behavior or dependency change. Earlier player, optional-peer and ownership evidence remains at its originally tested revisions and is not relabelled as this release.

## Supported automatic authoring APIs

- `ObjectPoolAuthoring.GetOrCreateCatalogue(resourceKey)` reuses exactly one project-owned catalogue at that key or creates it below `Assets/_Project/Settings/Resources`. It rejects ambiguous keys, other asset types, occupied raw destinations, traversal and reparse points. The default authored key is `GeurtsGameForge/DATA_ObjectPooling_Catalogue`.
- `ObjectPoolAuthoring.CreateInStandardFolder(draft, catalogue)` validates first, creates only needed project parents, chooses an unused filename below `Assets/_Project/Data/Definitions/ObjectPooling`, then uses the existing creation/Undo/registration operation. Existing assets are never moved or overwritten.
- Explicit-path `Create` and `CreateCatalogue` remain available for existing integrations. The window saves only its catalogue lookup through God's settings store during its explicit Create actions; other settings still require Save settings. Existing direct-reference catalogues outside Resources remain supported without changing their lookup.
- The legacy runtime default Resources key remains unchanged. Only an explicit authoring action chooses the new catalogue name when a legacy-default catalogue is absent. Opening the window performs no asset/folder/settings creation.

Source guidance was selected through the user's exact installed `GeurtsGameForgeDocumentation/AI_READ_FIRST.md` and manifest 0.36.4. Catalogue publication uses the current authoritative owning documentation repository and preserves its other releases; project-local guidance and package installation remain manual.

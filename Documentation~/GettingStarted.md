# Object Pooling 0.9.11
Source implementation requiring God **0.38.3**, Unity **6000.6.3f1**, licensed Odin Inspector and Quantum Console. Scene Loading, Diagnostics and FMOD are optional. Historical automatic-authoring validation passed 86/86 Editor checks; see [the exact candidate and scope](AutomaticAuthoringPatchValidation.md). Earlier native, embedded and Windows results retain their original revisions in [historical authoring validation](AuthoringValidation.md). The full rendered/physical-input matrix remains unverified. This source does not upgrade any live project.

1. Install God 0.38.3 or later from Git, then install Object Pooling from its published Git release through Game Forge God. Import licensed tools through their supported distributions.
2. Open the saved `SCN_BigBang` scene and choose **Tools > Geurts Game Forge > Object Pooling**. Opening the window is read-only. Select an existing project catalogue and choose **Use selected catalogue in bootstrap**, or choose **Create or reuse catalogue** to create one at `Assets/_Project/Settings/DATA_ObjectPooling_Catalogue.asset`. Definition creation can also create and connect a catalogue when the bootstrap is open and has no assignment. Save `SCN_BigBang` to retain the typed reference.
3. Select **Create New**, assign a prefab asset, and inspect the draft. The General preset has no automatic expiry or contacts. Projectile presets still require explicit contact layers. Detection is a suggestion, not an automatic source-prefab edit.
4. Select **Create Object Pool Object**. The brick saves a uniquely named asset in `Assets/_Project/Data/Definitions/ObjectPooling` and registers it in the catalogue. There is no location prompt. Cancel writes nothing. The stable identifier is assigned explicitly; duplicate identifiers require explicit repair.
5. Select the intended loaded scene and definition, then **Add Scene Pool Configuration**. Save the scene explicitly. The action supports Undo and reuses an existing configuration.
6. Enter Play from the retained bootstrap scene. Runtime pooling requires one unambiguous loaded Forge Bootstrap; content can then become active additively. Use the direct asset facade below. Check every result; capacity failures never silently instantiate an extra object.

**Scenes and runtime** refreshes live pool counts as soon as you open it during Play Mode. Background tallying stops when you switch tabs or leave Play Mode.

```csharp
using Geurts.GameForge.God;
using Geurts.GameForge.ObjectPooling;
using UnityEngine;

var request = new ForgePoolSpawnRequest(gameObject.scene, transform.position, transform.rotation);
var result = ObjectPoolingRuntime.TrySpawn(definition, request, out ForgePoolLease lease);
if (result.Success)
{
    // Store this exact value for delayed work.
    ForgePoolLease captured = lease;
    ObjectPoolingRuntime.TryReturn(captured);
}
```

Accepted return invalidates lease access immediately. Reuse becomes available no earlier than the next frame; a capacity-one pool can reject a same-frame replacement. A saved GameObject reference is not a lease and cannot safely address a later use.

God's JSON settings contain the scalar budgets and retain the old catalogue Resources key for upgrades. Without a typed binding, an existing Resources key still resolves as before. With a binding, startup requires its assigned Object Pool Catalogue. Keep a single binding in `SCN_BigBang`; the catalogue's Unity asset references include its definitions and their prefabs in the player. Projects that use only direct asset references can omit the binding. Missing string identifiers fail explicitly.

Removing the package uses God's normal confirmed flow and removes only its JSON settings. Project-owned definitions, catalogue assets and prefabs are retained and can show missing script types until the package is reinstalled. No scene, commercial asset or game-design document is rewritten by package startup.

For current APIs read the public [runtime facade](../Runtime/ObjectPoolingRuntime.cs), [service](../Runtime/ObjectPoolingService.cs) and [lifecycle extension contracts](../Runtime/ObjectPoolLifecycle.cs). Continue with the [checked game integration](GameIntegration.md), [field reference](ObjectPoolObjectReference.md), [lifecycle](LifecycleAndReset.md) and [integration](SceneAndAdapterIntegration.md). RuntimeApi.md and Validation.md retain historical evidence and are not current API routing.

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

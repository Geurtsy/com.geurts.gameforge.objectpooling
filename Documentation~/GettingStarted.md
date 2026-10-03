# Object Pooling 0.6.0

Source implementation requiring God **0.32.0**, Unity **6000.6.3f1**, licensed Odin Inspector and Quantum Console. Scene Loading, Diagnostics and FMOD are optional. Earlier validation used Unity 6000.3.24f1, Odin 4.0.2.4 and Quantum Console 2.6.7; that historical record is separate from the current 70/70 native Editor, 9/9 God-embedded and 34/34 Mono/IL2CPP checks. See [current scoped validation](AuthoringValidation.md); the full rendered/physical-input matrix remains unverified. This source does not upgrade any live project or catalogue pin.

1. Install God 0.32.0 or later from Git, then install Object Pooling from its published Git release through Game Forge God. Import licensed tools through their supported distributions.
2. Open **Tools > Geurts Game Forge > Object Pooling**. Opening the window is read-only. Create a project folder under `Assets/_Project/Settings/Resources/GeurtsGameForge`, select **Create catalogue**, and use the suggested `DATA_ObjectPooling_Catalogue`. In **Settings and help**, set the catalogue Resources key to `GeurtsGameForge/DATA_ObjectPooling_Catalogue` and explicitly save settings. Existing catalogues keep their actual key.
3. Select **Create New**, assign a prefab asset, and inspect the draft. The General preset has no automatic expiry or contacts. Projectile presets still require explicit contact layers. Detection is a suggestion, not an automatic source-prefab edit.
4. Create the definition under `Assets/_Project/Data/ObjectPooling`. Creation writes a unique asset and registers it in the selected catalogue. Cancel writes nothing. The stable identifier is assigned explicitly; duplicate identifiers require explicit repair.
5. Select the intended loaded scene and definition, then **Add Scene Pool Configuration**. Save the scene explicitly. The action supports Undo and reuses an existing configuration.
6. Enter Play from the retained bootstrap scene. Runtime pooling requires one unambiguous loaded Forge Bootstrap; content can then become active additively. Use the direct asset facade below. Check every result; capacity failures never silently instantiate an extra object.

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

God's JSON settings contain the catalogue Resources key and scalar budgets. Resources references include the definitions and their prefabs in a player. This is not Addressables streaming. Projects that intentionally use only direct asset references need no catalogue; missing string identifiers fail explicitly.

Removing the package uses God's normal confirmed flow and removes only its JSON settings. Project-owned definitions, catalogue assets and prefabs are retained and can show missing script types until the package is reinstalled. No scene, commercial asset or game-design document is rewritten by package startup.

See [Runtime API](RuntimeApi.md), [field reference](ObjectPoolObjectReference.md), [lifecycle](LifecycleAndReset.md), [integration](SceneAndAdapterIntegration.md), and [validation](Validation.md).

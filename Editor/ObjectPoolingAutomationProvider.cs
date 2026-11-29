// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
namespace Geurts.GameForge.ObjectPooling.Editor
{
    /// <summary>Installed owner automation over existing source rules and explicit authoring services.</summary>
    public sealed class ObjectPoolingAutomationProvider : ForgeAutomationProvider
    {
        public override string OwnerPackageId => "com.geurts.gameforge.objectpooling";
        /// <summary>Runs definition/catalogue/scene-source rules without preparing pools or creating instances.</summary>
        /// <param name="targets">Caller-supplied IEnumerable&lt;Object&gt; input selecting the targets for this operation.</param>
        /// <returns>The IEnumerable&lt;ForgeAuthoringObjectResult&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public override IEnumerable<ForgeAuthoringObjectResult> Inspect(IEnumerable<Object> targets)
        {
            foreach (var value in ForgeAutomationUtility.Targets<ObjectPoolObject>(targets)) yield return Owned(ObjectPoolingAuthoringRules.Definition(value));
            foreach (var value in ForgeAutomationUtility.Targets<ObjectPoolCatalogue>(targets)) yield return Owned(ObjectPoolingAuthoringRules.Catalogue(value));
            foreach (var value in ForgeAutomationUtility.Targets<ObjectPoolSceneConfiguration>(targets)) yield return Owned(ObjectPoolingAuthoringRules.SceneConfiguration(value));
            foreach (var value in ForgeAutomationUtility.Targets<ObjectPoolAudioSourceCompatibility>(targets)) yield return Owned(ObjectPoolingAuthoringRules.AudioCompatibility(value));
        }
        /// <summary>Declares the guarded definition, catalogue, identity repair and scene configuration actions.</summary>
        /// <returns>The owner operations and their admission and execution delegates.</returns>
        protected override IEnumerable<ForgeOperation> Actions()
        {
            yield return new ForgeOperation("create_definition", "Create one explicit ObjectPoolObject draft at an unused path and add it to an explicit catalogue.",
                r => { var input = r.RequirePayload<ObjectPoolingAutomationCreate>(); return ForgeAutomationUtility.Available(r, ObjectPoolAuthoring.Validate(input.Draft)); },
                r => { var input = r.RequirePayload<ObjectPoolingAutomationCreate>(); return ForgeAutomationUtility.Author(r, () => new Object[] { ObjectPoolAuthoring.Create(input.Draft, r.Argument("path"), input.Catalogue) }); });
            yield return new ForgeOperation("create_catalogue", "Create a catalogue at an explicit unused asset path.",
                r => ForgeAutomationUtility.Available(r, "Path: " + r.Argument("path")), r => ForgeAutomationUtility.Author(r, () => new Object[] { ObjectPoolAuthoring.CreateCatalogue(r.Argument("path")) }));
            yield return new ForgeOperation("repair_identifier", "Explicitly repair the selected copied definition's identity through its Undo-aware owner API.",
                r => { r.RequireTarget<ObjectPoolObject>(); return ForgeAutomationUtility.Available(r, "Identity changes affect callers; explicitly review the selected copied asset."); },
                r => { var target = r.RequireTarget<ObjectPoolObject>(); return ForgeAutomationUtility.Author(r, () => { ObjectPoolAuthoring.RepairIdentifier(target); return new Object[] { target }; }); });
            yield return new ForgeOperation("configure_scene", "Configure one definition in an explicitly selected loaded scene without saving it automatically.",
                r => { r.RequirePayload<ObjectPoolingAutomationScene>(); return ForgeAutomationUtility.Available(r, "The owner revalidates loaded scene and persistent definition admission."); },
                r => { var input = r.RequirePayload<ObjectPoolingAutomationScene>(); return ForgeAutomationUtility.Author(r, () => new Object[] { ObjectPoolAuthoring.ConfigureScene(input.Scene, input.Definition) }); });
        }
    }
    /// <summary>Explicit unsaved definition draft and catalogue chosen by the caller.</summary>
    public sealed class ObjectPoolingAutomationCreate { public ObjectPoolObject Draft; public ObjectPoolCatalogue Catalogue; }
    /// <summary>Explicit loaded scene and authored definition; the owner retains scene-save authority.</summary>
    public sealed class ObjectPoolingAutomationScene { public UnityEngine.SceneManagement.Scene Scene; public ObjectPoolObject Definition; }
}

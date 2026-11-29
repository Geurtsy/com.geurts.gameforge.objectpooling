// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling.Editor
{
    /// <summary>Read-only shared rule adapters. Evaluation does not start services, change data or log routine findings.</summary>
    public static class ObjectPoolingAuthoringRules
    {
        /// <summary>Checks the selected pool definition using the owner source rules without cloning or preparing pooled objects.</summary>
        /// <param name="value">The ObjectPoolObject value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult Definition(ObjectPoolObject value)
        {
            if (!value) return Unavailable("Definition");
            var findings = new List<ForgeAuthoringFinding>();
            foreach (var issue in ObjectPoolAuthoring.ValidateIssues(value)) findings.Add(ForgeAuthoringFinding.Detailed(issue.Section, issue.Field, issue.Message, ruleId: "definition_configuration", ownerPackageId: "com.geurts.gameforge.objectpooling", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            return ForgeAuthoringObjectResult.Checked(value, findings.Select(finding => finding.Target.Label == "Missing object" ? finding.ForObject(value, finding.Field == "Source" ? "_source" : finding.Field) : finding).ToArray());
        }
        /// <summary>Checks catalogue entries and identity ownership without creating, repairing or preparing definitions.</summary>
        /// <param name="value">The ObjectPoolCatalogue value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult Catalogue(ObjectPoolCatalogue value)
        {
            if (!value) return Unavailable("Catalogue");
            var findings = new List<ForgeAuthoringFinding>();
            var identities = new Dictionary<string, ObjectPoolObject>(StringComparer.Ordinal);
            Definitions(value.Definitions, "Definitions", findings, identities, false, value, "Definitions");
            Definitions(value.PersistentStartup, "Startup", findings, identities, true, value, "PersistentStartup");
            return ForgeAuthoringObjectResult.Checked(value, findings.Select(finding => finding.Target.Label == "Missing object" ? finding.ForObject(value, finding.Field == "Source" ? "_source" : finding.Field) : finding).ToArray());
        }
        /// <summary>Checks authored scene-pool references without loading scenes or preparing runtime scopes.</summary>
        /// <param name="value">The ObjectPoolSceneConfiguration value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult SceneConfiguration(ObjectPoolSceneConfiguration value)
        {
            if (!value) return Unavailable("Scene configuration");
            var findings = new List<ForgeAuthoringFinding>();
            Definitions(value.Definitions, "Scene Pools", findings, new Dictionary<string, ObjectPoolObject>(StringComparer.Ordinal), false, value, "_definitions");
            return ForgeAuthoringObjectResult.Checked(value, findings.Select(finding => finding.Target.Label == "Missing object" ? finding.ForObject(value, finding.Field == "Source" ? "_source" : finding.Field) : finding).ToArray());
        }
        /// <summary>Checks authored definition entries and records missing, conflicting or incompatible references.</summary>
        /// <param name="definitions">The references to inspect.</param>
        /// <param name="section">The section owning these findings.</param>
        /// <param name="findings">The destination collection for actionable findings.</param>
        /// <param name="identities">The definition owners already seen by identifier.</param>
        /// <param name="persistent">Whether the list requires a persistent lifetime.</param>
        /// <param name="owner">The Unity object containing the list.</param>
        /// <param name="property">The serialized property path used in finding targets.</param>
        private static void Definitions(ObjectPoolObject[] definitions, string section, List<ForgeAuthoringFinding> findings, Dictionary<string, ObjectPoolObject> identities, bool persistent, UnityEngine.Object owner, string property)
        {
            if (definitions == null) { findings.Add(ForgeAuthoringFinding.Detailed(section, "Definitions", "Restore an empty list or assign the definitions; a null list cannot be used at startup.", target: ForgeTarget.Capture(owner, property), ruleId: "definitions_collection", ownerPackageId: "com.geurts.gameforge.objectpooling", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing.")); return; }
            for (int index = 0; index < definitions.Length; index++)
            {
                var definition = definitions[index]; string field = "Definition [" + index + "]";
                if (!definition) { findings.Add(ForgeAuthoringFinding.Detailed(section, field, "Assign a definition or remove the empty entry.", target: ForgeTarget.Capture(owner, property + ".Array.data[" + index + "]"), ruleId: "definition_reference", ownerPackageId: "com.geurts.gameforge.objectpooling", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing.")); continue; }
                foreach (var issue in ObjectPoolAuthoring.ValidateIssues(definition)) findings.Add(ForgeAuthoringFinding.Detailed(section, field + " / " + definition.name + " / " + issue.Field, issue.Message, target: ForgeTarget.Capture(definition, issue.Field), ruleId: "referenced_definition_configuration", ownerPackageId: "com.geurts.gameforge.objectpooling", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
                if (!string.IsNullOrWhiteSpace(definition.Identifier))
                {
                    if (identities.TryGetValue(definition.Identifier, out var previous) && previous != definition) findings.Add(ForgeAuthoringFinding.Detailed(section, field, "This identity belongs to another definition in the same catalogue/scope. Use explicit Repair Identifier on the copied asset.", target: ForgeTarget.Capture(owner, property + ".Array.data[" + index + "]"), ruleId: "duplicate_identifier", ownerPackageId: "com.geurts.gameforge.objectpooling", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
                    else identities[definition.Identifier] = definition;
                }
                if (persistent && definition.Lifetime != POOL_LIFETIME.PERSISTENT) findings.Add(ForgeAuthoringFinding.Detailed(section, field, "Startup pool definitions must be persistent. Choose a persistent definition or remove this startup entry.", target: ForgeTarget.Capture(owner, property + ".Array.data[" + index + "]"), ruleId: "startup_lifetime", ownerPackageId: "com.geurts.gameforge.objectpooling", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            }
        }
        /// <summary>Checks the authored AudioSource compatibility references without starting playback or leasing pooled objects.</summary>
        /// <param name="value">The ObjectPoolAudioSourceCompatibility value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult AudioCompatibility(ObjectPoolAudioSourceCompatibility value)
        {
            if (!value) return Unavailable("AudioSource compatibility");
            var data = new SerializedObject(value); var source = data.FindProperty("_source").objectReferenceValue as AudioSource;
            var findings = new List<ForgeAuthoringFinding>();
            if (!source) findings.Add(ForgeAuthoringFinding.Detailed("Playback", "Source", "Assign the local AudioSource owned by this participant while leased.", ruleId: "audio_source", ownerPackageId: "com.geurts.gameforge.objectpooling", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            else
            {
                if (!source.clip && data.FindProperty("_playOnSpawn").boolValue) findings.Add(ForgeAuthoringFinding.Detailed("Playback", "Source / Clip", "Assign a clip before automatic playback; the existing Play API reports missing content as failure.", ruleId: "audio_clip", ownerPackageId: "com.geurts.gameforge.objectpooling", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
                if (source.transform.root != value.transform.root) findings.Add(ForgeAuthoringFinding.Detailed("Playback", "Source", "Review this external source: pool clones need their own authored playback source.", FORGE_AUTHORING_SEVERITY.WARNING, ruleId: "audio_source_scope", ownerPackageId: "com.geurts.gameforge.objectpooling", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            }
            return ForgeAuthoringObjectResult.Checked(value, findings.Select(finding => finding.Target.Label == "Missing object" ? finding.ForObject(value, finding.Field == "Source" ? "_source" : finding.Field) : finding).ToArray());
        }
        /// <summary>Reads the supplied pool settings draft and reports validation issues without saving it.</summary>
        /// <param name="settings">Caller-supplied ObjectPoolingSettings input selecting the settings for this operation.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult Settings(ObjectPoolingSettings settings)
        {
            if (settings == null) return Unavailable("Pool settings");
            string error = settings.Validate();
            return new ForgeAuthoringObjectResult("Pool settings draft", FORGE_AUTHORING_STATE.CHECKED,
                error.Length == 0 ? Array.Empty<ForgeAuthoringFinding>() : new[] { ForgeAuthoringFinding.Detailed("Settings", "Scheduler budgets / Draft defaults", error, ruleId: "scheduler_configuration", ownerPackageId: "com.geurts.gameforge.objectpooling", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing.") });
        }
        /// <summary>Inspects the supplied preview source using the owner rules without applying changes.</summary>
        /// <param name="definition">Caller-supplied ObjectPoolObject input selecting the definition for this operation.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult Preview(ObjectPoolObject definition)
        {
            if (!definition) return new ForgeAuthoringObjectResult("Preview selection", FORGE_AUTHORING_STATE.NOT_CHECKED,
                new[] { ForgeAuthoringFinding.Detailed("Preview", "Definition", "Select a definition before starting an isolated preview.", FORGE_AUTHORING_SEVERITY.WARNING, ruleId: "preview_selection", ownerPackageId: "com.geurts.gameforge.objectpooling", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing.") });
            var findings = new List<ForgeAuthoringFinding>(Definition(definition).Findings);
            string availability = ObjectPoolingPreview.ValidateDefinition(definition);
            if (findings.Count == 0 && availability.Length != 0) findings.Add(ForgeAuthoringFinding.Detailed("Preview", "Availability", availability, FORGE_AUTHORING_SEVERITY.WARNING, ruleId: "preview_availability", ownerPackageId: "com.geurts.gameforge.objectpooling", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            return ForgeAuthoringObjectResult.Checked(definition, findings.ToArray());
        }
        /// <summary>Reports that an authored target is missing for the selected source scope.</summary>
        /// <param name="name">The label of the unavailable target.</param>
        /// <returns>An unavailable result with a selection remedy.</returns>
        private static ForgeAuthoringObjectResult Unavailable(string name) => new ForgeAuthoringObjectResult(name, FORGE_AUTHORING_STATE.UNAVAILABLE, detail: "Select an available authored object to check this scope.");
    }
}

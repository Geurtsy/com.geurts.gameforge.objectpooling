// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling.Editor
{
    /// <summary>Read-only shared rule adapters. Evaluation does not start services, change data or log routine findings.</summary>
    public static class ObjectPoolingAuthoringRules
    {
        public static ForgeAuthoringObjectResult Definition(ObjectPoolObject value)
        {
            if (!value) return Unavailable("Definition");
            var findings = new List<ForgeAuthoringFinding>();
            foreach (var issue in ObjectPoolAuthoring.ValidateIssues(value)) findings.Add(new ForgeAuthoringFinding(issue.Section, issue.Field, issue.Message));
            return ForgeAuthoringObjectResult.Checked(value, findings.ToArray());
        }
        public static ForgeAuthoringObjectResult Catalogue(ObjectPoolCatalogue value)
        {
            if (!value) return Unavailable("Catalogue");
            var findings = new List<ForgeAuthoringFinding>();
            var identities = new Dictionary<string, ObjectPoolObject>(StringComparer.Ordinal);
            Definitions(value.Definitions, "Definitions", findings, identities, false);
            Definitions(value.PersistentStartup, "Startup", findings, identities, true);
            return ForgeAuthoringObjectResult.Checked(value, findings.ToArray());
        }
        public static ForgeAuthoringObjectResult SceneConfiguration(ObjectPoolSceneConfiguration value)
        {
            if (!value) return Unavailable("Scene configuration");
            var findings = new List<ForgeAuthoringFinding>();
            Definitions(value.Definitions, "Scene Pools", findings, new Dictionary<string, ObjectPoolObject>(StringComparer.Ordinal), false);
            return ForgeAuthoringObjectResult.Checked(value, findings.ToArray());
        }
        private static void Definitions(ObjectPoolObject[] definitions, string section, List<ForgeAuthoringFinding> findings, Dictionary<string, ObjectPoolObject> identities, bool persistent)
        {
            if (definitions == null) { findings.Add(new ForgeAuthoringFinding(section, "Definitions", "Restore an empty list or assign the definitions; a null list cannot be used at startup.")); return; }
            for (int index = 0; index < definitions.Length; index++)
            {
                var definition = definitions[index]; string field = "Definition [" + index + "]";
                if (!definition) { findings.Add(new ForgeAuthoringFinding(section, field, "Assign a definition or remove the empty entry.")); continue; }
                foreach (var issue in ObjectPoolAuthoring.ValidateIssues(definition)) findings.Add(new ForgeAuthoringFinding(section, field + " / " + definition.name + " / " + issue.Field, issue.Message));
                if (!string.IsNullOrWhiteSpace(definition.Identifier))
                {
                    if (identities.TryGetValue(definition.Identifier, out var previous) && previous != definition) findings.Add(new ForgeAuthoringFinding(section, field, "This identity belongs to another definition in the same catalogue/scope. Use explicit Repair Identifier on the copied asset."));
                    else identities[definition.Identifier] = definition;
                }
                if (persistent && definition.Lifetime != POOL_LIFETIME.PERSISTENT) findings.Add(new ForgeAuthoringFinding(section, field, "Startup pool definitions must be persistent. Choose a persistent definition or remove this startup entry."));
            }
        }
        public static ForgeAuthoringObjectResult AudioCompatibility(ObjectPoolAudioSourceCompatibility value)
        {
            if (!value) return Unavailable("AudioSource compatibility");
            var data = new SerializedObject(value); var source = data.FindProperty("_source").objectReferenceValue as AudioSource;
            var findings = new List<ForgeAuthoringFinding>();
            if (!source) findings.Add(new ForgeAuthoringFinding("Playback", "Source", "Assign the local AudioSource owned by this participant while leased."));
            else
            {
                if (!source.clip && data.FindProperty("_playOnSpawn").boolValue) findings.Add(new ForgeAuthoringFinding("Playback", "Source / Clip", "Assign a clip before automatic playback; the existing Play API reports missing content as failure."));
                if (source.transform.root != value.transform.root) findings.Add(new ForgeAuthoringFinding("Playback", "Source", "Review this external source: pool clones need their own authored playback source.", FORGE_AUTHORING_SEVERITY.WARNING));
            }
            return ForgeAuthoringObjectResult.Checked(value, findings.ToArray());
        }
        public static ForgeAuthoringObjectResult Settings(ObjectPoolingSettings settings)
        {
            if (settings == null) return Unavailable("Pool settings");
            string error = settings.Validate();
            return new ForgeAuthoringObjectResult("Pool settings draft", FORGE_AUTHORING_STATE.CHECKED,
                error.Length == 0 ? Array.Empty<ForgeAuthoringFinding>() : new[] { new ForgeAuthoringFinding("Settings", "Scheduler budgets / Draft defaults", error) });
        }
        public static ForgeAuthoringObjectResult Preview(ObjectPoolObject definition)
        {
            if (!definition) return new ForgeAuthoringObjectResult("Preview selection", FORGE_AUTHORING_STATE.NOT_CHECKED,
                new[] { new ForgeAuthoringFinding("Preview", "Definition", "Select a definition before starting an isolated preview.", FORGE_AUTHORING_SEVERITY.WARNING) });
            var findings = new List<ForgeAuthoringFinding>(Definition(definition).Findings);
            string availability = ObjectPoolingPreview.ValidateDefinition(definition);
            if (findings.Count == 0 && availability.Length != 0) findings.Add(new ForgeAuthoringFinding("Preview", "Availability", availability, FORGE_AUTHORING_SEVERITY.WARNING));
            return ForgeAuthoringObjectResult.Checked(definition, findings.ToArray());
        }
        private static ForgeAuthoringObjectResult Unavailable(string name) => new ForgeAuthoringObjectResult(name, FORGE_AUTHORING_STATE.UNAVAILABLE, detail: "Select an available authored object to check this scope.");
    }
}

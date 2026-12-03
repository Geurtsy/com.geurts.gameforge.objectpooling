// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Geurts.GameForge.ObjectPooling.Editor
{
    /// <summary>Draws pool-definition configuration, local Help and shared validation while preserving Odin serialization and Undo.</summary>
    [CustomEditor(typeof(ObjectPoolObject)), CanEditMultipleObjects]
    public sealed class ObjectPoolObjectEditor : ObjectPoolHelpEditor
    {
        /// <summary>Checks all selected pool definitions using the owner's source rules.</summary>
        /// <returns>One source inspection result for each selected object.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (var item in targets) yield return ObjectPoolingAuthoringRules.Definition((ObjectPoolObject)item);
        }
    }
    /// <summary>Draws authored catalogue membership, local Help and shared validation without starting runtime pools.</summary>
    [CustomEditor(typeof(ObjectPoolCatalogue)), CanEditMultipleObjects]
    public sealed class ObjectPoolCatalogueEditor : ObjectPoolHelpEditor
    {
        /// <summary>Checks authored catalogue membership and identifiers across selected catalogues.</summary>
        /// <returns>One source inspection result for each selected object.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (var item in targets) yield return ObjectPoolingAuthoringRules.Catalogue((ObjectPoolCatalogue)item);
        }
    }
    /// <summary>Draws selected scene pool stock, local Help and shared validation while leaving scene saving explicit.</summary>
    [CustomEditor(typeof(ObjectPoolSceneConfiguration)), CanEditMultipleObjects]
    public sealed class ObjectPoolSceneConfigurationEditor : ObjectPoolHelpEditor
    {
        /// <summary>Checks the selected scene stock lists without preparing pools.</summary>
        /// <returns>One source inspection result for each selected object.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (var item in targets) yield return ObjectPoolingAuthoringRules.SceneConfiguration((ObjectPoolSceneConfiguration)item);
        }
    }
    /// <summary>Draws optional AudioSource completion compatibility, local Help and shared validation without requiring the Audio peer.</summary>
    [CustomEditor(typeof(ObjectPoolAudioSourceCompatibility)), CanEditMultipleObjects]
    public sealed class ObjectPoolAudioSourceEditor : ObjectPoolHelpEditor
    {
        /// <summary>Checks playback source and clip assignments for all selected participants.</summary>
        /// <returns>One source inspection result for each selected object.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (var item in targets) yield return ObjectPoolingAuthoringRules.AudioCompatibility((ObjectPoolAudioSourceCompatibility)item);
        }
    }

    /// <summary>Supplies local setup and extension guidance while preserving the shared Odin inspector and validation presentation.</summary>
    public abstract class ObjectPoolHelpEditor : ForgeThemedEditor
    {
        protected override string Help => "Purpose: reuse configured prefab instances with explicit capacity, reset and scene lifetime rules.\n\nPrerequisites and no-code setup: enable God and Object Pooling and complete Build Forge setup. Open the saved SCN_BigBang and use Object Pooling to select or create a catalogue, then bind and save the bootstrap. Select a prefab, review the creation draft and create its definition. Add it to the selected scene configuration.\n\nSettings and example: definitions choose stable identity, initial/minimum/maximum capacity, preparation and local or retained-bootstrap lifetime. The catalogue supplies definitions; the scene configuration selects its stock. Author a pool spawner and completion component for a no-code spawn/return example. Audio compatibility is optional and explicitly selected.\n\nProblems: the shared findings above expose missing prefabs, duplicate IDs, contradictory capacities and unavailable completion rules. Do not repair an identity merely to edit other settings. Save scene changes explicitly.\n\nExtensions: ObjectPoolAuthoring uses the same guarded creation and Undo workflow as the window. Custom code uses the registered pool service and generation-bound leases; return each owned lease once and reset custom state through the supported callbacks.";
    }

    /// <summary>Explicit project authoring operations. Opening the window never invokes these methods.</summary>
    public static class ObjectPoolAuthoring
    {
        /// <summary>Enforces the shared mutation guard before performing pool authoring work.</summary>
        private static void RequireAuthoring() { string reason = ForgeEditorOperations.MutationReason(ObjectPoolingBrick.PackageId); if (reason != null) throw new InvalidOperationException(reason); }
        /// <summary>Project-owned location for definitions created by the brick's automatic authoring workflow.</summary>
        public const string DefinitionFolder = "Assets/_Project/Data/Definitions/ObjectPooling";
        /// <summary>Default key of the legacy Resources catalogue creation API.</summary>
        public const string AuthoringCatalogueResource = "GeurtsGameForge/DATA_ObjectPooling_Catalogue";

        /// <summary>Creates a uniquely named definition in the standard data folder and registers it with Undo.</summary>
        /// <param name="draft">A valid in-memory creation draft.</param>
        /// <param name="catalogue">The project-owned catalogue receiving the definition.</param>
        /// <returns>The new saved definition. Existing definitions and folder metadata are preserved.</returns>
        public static ObjectPoolObject CreateInStandardFolder(ObjectPoolObject draft, ObjectPoolCatalogue catalogue)
        {
            RequireAuthoring();
            string error = Validate(draft); if (error.Length != 0) throw new InvalidOperationException(error);
            if (!catalogue || !AssetDatabase.Contains(catalogue)) throw new InvalidOperationException("Select a project-owned catalogue first.");
            ValidateDestination(AssetDatabase.GetAssetPath(catalogue));
            EnsureAssetFolder(DefinitionFolder);
            string stem = DefinitionFolder + "/" + ObjectPoolingWindow.SuggestedDefinitionName(draft.DisplayName);
            string path = stem + ".asset";
            for (int suffix = 1; File.Exists(ProjectPath(path)) || File.Exists(ProjectPath(path) + ".meta") || Directory.Exists(ProjectPath(path)); suffix++)
                path = stem + suffix.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".asset";
            return Create(draft, path, catalogue);
        }

        /// <summary>Reuses the unique catalogue at a Resources key, or explicitly creates it in the standard settings folder.</summary>
        /// <param name="resourceKey">A relative Resources key without an extension.</param>
        /// <returns>The project-owned catalogue. Ambiguous keys, occupied destinations and unsafe paths fail without overwriting content.</returns>
        public static ObjectPoolCatalogue GetOrCreateCatalogue(string resourceKey = AuthoringCatalogueResource)
        {
            RequireAuthoring();
            ValidateResourceKey(resourceKey);
            ObjectPoolCatalogue existing = null;
            foreach (string path in AssetDatabase.GetAllAssetPaths())
            {
                if (AssetDatabase.IsValidFolder(path) || ResourceKey(path) != resourceKey) continue;
                var catalogue = AssetDatabase.LoadAssetAtPath<ObjectPoolCatalogue>(path);
                if (!catalogue) throw new InvalidOperationException("The catalogue Resources key is occupied by another asset: " + path);
                if (existing) throw new InvalidOperationException("The catalogue Resources key is ambiguous. Keep one catalogue at " + resourceKey + ".");
                ValidateDestination(path); existing = catalogue;
            }
            if (existing) return existing;
            string destination = "Assets/_Project/Settings/Resources/" + resourceKey + ".asset";
            ValidateAssetPath(destination);
            if (File.Exists(ProjectPath(destination)) || File.Exists(ProjectPath(destination) + ".meta") || Directory.Exists(ProjectPath(destination)))
                throw new InvalidOperationException("The catalogue destination is occupied: " + destination + ". Existing content was preserved.");
            EnsureAssetFolder(Path.GetDirectoryName(destination).Replace('\\', '/'));
            return CreateCatalogue(destination);
        }

        /// <summary>The standard project asset created for typed startup catalogue authoring.</summary>
        public const string BootstrapCataloguePath = "Assets/_Project/Settings/DATA_ObjectPooling_Catalogue.asset";

        /// <summary>Reuses or creates the project-owned catalogue at its standard typed authoring destination.</summary>
        /// <returns>The catalogue referenced directly by the retained bootstrap.</returns>
        public static ObjectPoolCatalogue GetOrCreateBootstrapCatalogue()
        {
            RequireAuthoring();
            ValidateAssetPath(BootstrapCataloguePath);
            var existing = AssetDatabase.LoadAssetAtPath<ObjectPoolCatalogue>(BootstrapCataloguePath);
            if (existing)
            {
                if (AssetDatabase.GetAssetPath(existing) != BootstrapCataloguePath)
                    throw new InvalidOperationException("The catalogue path conflicts with an existing asset spelling.");
                return existing;
            }
            EnsureAssetFolder("Assets/_Project/Settings");
            string fullPath = ProjectPath(BootstrapCataloguePath);
            if (File.Exists(fullPath) || File.Exists(fullPath + ".meta") || Directory.Exists(fullPath))
                throw new InvalidOperationException("The standard catalogue destination is occupied. Select a different project catalogue.");
            EnsureAssetFolder(Path.GetDirectoryName(BootstrapCataloguePath).Replace('\\', '/'));
            return CreateCatalogue(BootstrapCataloguePath);
        }

        /// <summary>Returns the saved Build Forge bootstrap only when it is already open for authoring.</summary>
        /// <returns>A loaded bootstrap or an invalid scene when it has not been opened.</returns>
        public static Scene FindOpenBootstrap() => SceneManager.GetSceneByPath(BuildForgeSetup.BootScenePath);

        /// <summary>Connects the selected project asset to the loaded bootstrap with Undo and ordinary scene saving.</summary>
        /// <param name="catalogue">The project-owned catalogue selected in the Object Pooling window.</param>
        /// <returns>The single authored binding in the bootstrap scene.</returns>
        public static ObjectPoolBootstrapCatalogue BindBootstrapCatalogue(ObjectPoolCatalogue catalogue)
        {
            RequireAuthoring();
            if (!catalogue || !AssetDatabase.Contains(catalogue)) throw new InvalidOperationException("Select a saved project Object Pool Catalogue.");
            ValidateDestination(AssetDatabase.GetAssetPath(catalogue));

            Scene scene = FindOpenBootstrap();
            if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Open the saved SCN_BigBang bootstrap before binding its catalogue.");
            var binding = ObjectPoolBootstrapCatalogue.Find(scene);
            if (binding && binding.Catalogue == catalogue) return binding;
            const string label = "Assign Object Pooling Bootstrap Catalogue";
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(label);
            try
            {
                if (!binding)
                {
                    var owner = new GameObject("CTRL_ObjectPooling_BootstrapCatalogue");
                    SceneManager.MoveGameObjectToScene(owner, scene);
                    Undo.RegisterCreatedObjectUndo(owner, label);
                    binding = Undo.AddComponent<ObjectPoolBootstrapCatalogue>(owner);
                }
                Undo.RecordObject(binding, label);
                binding.Configure(catalogue);
                PrefabUtility.RecordPrefabInstancePropertyModifications(binding);
                EditorSceneManager.MarkSceneDirty(scene);
                return binding;
            }
            finally { Undo.CollapseUndoOperations(group); }
        }

        /// <summary>Returns an asset's exact Resources key, or an empty string when it is outside Resources.</summary>
        /// <param name="assetPath">Unity asset path including its extension.</param>
        /// <returns>The extensionless Resources key.</returns>
        public static string ResourceKey(string assetPath)
        {
            int marker = assetPath?.LastIndexOf("/Resources/", StringComparison.Ordinal) ?? -1;
            if (marker < 0) return "";
            string key = assetPath.Substring(marker + 11);
            return key.Substring(0, key.Length - Path.GetExtension(key).Length);
        }

        /// <summary>Creates an in-memory draft with a new stable identity. Nothing is written until Create is selected.</summary>
        /// <param name="source">Caller-supplied ObjectPoolObject input selecting the source for this operation.</param>
        /// <returns>The ObjectPoolObject result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ObjectPoolObject Draft(ObjectPoolObject source = null)
        { var value = source ? UnityEngine.Object.Instantiate(source) : ScriptableObject.CreateInstance<ObjectPoolObject>(); value.Identifier = Guid.NewGuid().ToString("N"); value.hideFlags = HideFlags.HideAndDontSave; return value; }

        /// <summary>Returns the first shared authored-content failure without changing data.</summary>
        /// <param name="value">The ObjectPoolObject value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>An actionable invalid-input reason, or an empty string/null for supported values as defined by this owner.</returns>
        public static string Validate(ObjectPoolObject value)
        {
            var issues = ValidateIssues(value); return issues.Count == 0 ? "" : issues[0].Message;
        }
        /// <summary>All applicable runtime and project authoring rules used by inspectors and explicit creation/validation.</summary>
        /// <param name="value">The ObjectPoolObject value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The IReadOnlyList&lt;ObjectPoolDefinitionIssue&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static IReadOnlyList<ObjectPoolDefinitionIssue> ValidateIssues(ObjectPoolObject value)
        {
            var issues = new List<ObjectPoolDefinitionIssue>();
            if (!value) { issues.Add(new ObjectPoolDefinitionIssue("Identity", "Definition", "Select a definition.")); return issues.AsReadOnly(); }
            issues.AddRange(value.ValidateIssues());
            if (value.Prefab && !PrefabUtility.IsPartOfPrefabAsset(value.Prefab)) issues.Add(new ObjectPoolDefinitionIssue("Prefab", "Prefab", "The template must be a prefab asset."));
            if (!string.IsNullOrEmpty(value.RequiredTag) && Array.IndexOf(UnityEditorInternal.InternalEditorUtility.tags, value.RequiredTag) < 0) issues.Add(new ObjectPoolDefinitionIssue("Automatic Return/Contacts", "Required Tag", "The required tag does not exist in this project."));
            foreach (string guid in AssetDatabase.FindAssets("t:ObjectPoolObject"))
            {
                var other = AssetDatabase.LoadAssetAtPath<ObjectPoolObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (other != value && other && !string.IsNullOrWhiteSpace(value.Identifier) && other.Identifier == value.Identifier) { issues.Add(new ObjectPoolDefinitionIssue("Identity", "Identifier", "Duplicate identifier. Select Repair Identifier explicitly on the copied definition.")); break; }
            }
            return issues.AsReadOnly();
        }
        /// <summary>Describes selected components and hazards; detection never silently changes return rules.</summary>
        /// <param name="value">The ObjectPoolObject value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static string Analyze(ObjectPoolObject value)
        {
            if (!value || !value.Prefab) return "Assign a prefab to inspect available components.";
            var text = new System.Text.StringBuilder();
            text.Append("2D colliders: ").Append(value.Prefab.GetComponentsInChildren<Collider2D>(true).Length).Append("; 3D colliders: ").Append(value.Prefab.GetComponentsInChildren<Collider>(true).Length).Append(". ");
            foreach (var particle in value.Prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (particle.main.loop) text.Append("Warning: looping particles need explicit or bounded lifetime return. ");
                if (particle.main.stopAction == ParticleSystemStopAction.Destroy || particle.main.stopAction == ParticleSystemStopAction.Disable) text.Append("Warning: select this particle system to make its clone stop action pool-safe. ");
            }
            text.Append("Enabled return rules: ").Append(value.ReturnAfterLifetime ? "lifetime; " : "").Append(value.ReturnOnCompletion ? "completion; " : "").Append(value.Collision2D || value.Collision3D || value.Trigger2D || value.Trigger3D ? "contacts; " : "").Append("explicit code return always available.");
            return text.ToString();
        }

        /// <summary>Applies the chosen authoring preset with Undo, preserving identity, capacity and unrelated advanced fields.</summary>
        /// <param name="value">The ObjectPoolObject value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <param name="preset">Caller-supplied POOL_PRESET input selecting the preset for this operation.</param>
        public static void ApplyPreset(ObjectPoolObject value, POOL_PRESET preset)
        {
            Undo.RecordObject(value, "Apply Object Pool preset");
            value.ReturnAfterLifetime = preset == POOL_PRESET.PROJECTILE_2D || preset == POOL_PRESET.PROJECTILE_3D;
            value.Collision2D = preset == POOL_PRESET.PROJECTILE_2D; value.Collision3D = preset == POOL_PRESET.PROJECTILE_3D;
            value.Trigger2D = false; value.Trigger3D = false; value.AllowedLayers = 0;
            value.ResetMotion = true; value.ReturnOnCompletion = false;
            if (preset == POOL_PRESET.ONE_SHOT_EFFECT && value.Prefab)
            {
                var roots = new List<ParticleSystem>();
                foreach (var particle in value.Prefab.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (particle.main.loop) continue;
                    bool nested = false; foreach (var root in roots) if (particle.transform.IsChildOf(root.transform)) { nested = true; break; }
                    if (!nested) roots.Add(particle);
                }
                value.Particles = roots.ToArray(); value.ReturnOnCompletion = value.Particles.Length + value.CompletionSources.Length > 0;
            }
            if (AssetDatabase.Contains(value)) EditorUtility.SetDirty(value);
        }

        /// <summary>Creates a unique project asset and explicitly registers it in the selected catalogue.</summary>
        /// <param name="draft">Validated creation draft, cloned without modifying the source.</param>
        /// <param name="desiredPath">Preferred .asset path beneath an existing project folder.</param>
        /// <param name="catalogue">Project-owned catalogue receiving the saved definition with Undo.</param>
        /// <returns>The uniquely named saved definition.</returns>
        public static ObjectPoolObject Create(ObjectPoolObject draft, string desiredPath, ObjectPoolCatalogue catalogue)
        {
            RequireAuthoring();
            string error = Validate(draft); if (error.Length != 0) throw new InvalidOperationException(error);
            if (!catalogue || !AssetDatabase.Contains(catalogue)) throw new InvalidOperationException("Select a project-owned catalogue first.");
            ValidateDestination(AssetDatabase.GetAssetPath(catalogue)); ValidateDestination(desiredPath);
            string path = AssetDatabase.GenerateUniqueAssetPath(desiredPath);
            ValidateDestination(path);
            if (File.Exists(ProjectPath(path)) || File.Exists(ProjectPath(path) + ".meta") || Directory.Exists(ProjectPath(path)))
                throw new InvalidOperationException("The definition destination is occupied: " + path + ". Existing content was preserved.");
            var created = UnityEngine.Object.Instantiate(draft); created.hideFlags = HideFlags.None; created.name = Path.GetFileNameWithoutExtension(path);
            int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Create Object Pool Object");
            try
            {
                AssetDatabase.CreateAsset(created, path); Undo.RegisterCreatedObjectUndo(created, "Create Object Pool Object");
                Undo.RecordObject(catalogue, "Register Object Pool Object");
                var definitions = new List<ObjectPoolObject>(catalogue.Definitions ?? Array.Empty<ObjectPoolObject>()) { created };
                catalogue.Definitions = definitions.ToArray(); EditorUtility.SetDirty(catalogue); AssetDatabase.SaveAssetIfDirty(created); AssetDatabase.SaveAssetIfDirty(catalogue); Undo.CollapseUndoOperations(group); return created;
            }
            catch (Exception exception) { throw new InvalidOperationException("Creation did not finish. Inspect the selected asset path and catalogue before retrying; existing assets were not overwritten.", exception); }
        }

        /// <summary>Creates only the explicitly chosen catalogue destination; existing assets receive a unique path.</summary>
        /// <param name="desiredPath">Preferred .asset path beneath an existing project folder.</param>
        /// <returns>The saved catalogue; existing content is preserved.</returns>
        public static ObjectPoolCatalogue CreateCatalogue(string desiredPath)
        {
            RequireAuthoring();
            ValidateDestination(desiredPath);
            var value = ScriptableObject.CreateInstance<ObjectPoolCatalogue>();
            AssetDatabase.CreateAsset(value, AssetDatabase.GenerateUniqueAssetPath(desiredPath)); Undo.RegisterCreatedObjectUndo(value, "Create pool catalogue"); AssetDatabase.SaveAssetIfDirty(value); return value;
        }

        /// <summary>Repairs only the selected definition's identity, with Undo.</summary>
        /// <param name="value">The ObjectPoolObject value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        public static void RepairIdentifier(ObjectPoolObject value)
        { RequireAuthoring(); if (!value || !AssetDatabase.Contains(value)) throw new InvalidOperationException("Select a project asset."); ValidateDestination(AssetDatabase.GetAssetPath(value)); Undo.RecordObject(value, "Repair pool identifier"); value.Identifier = Guid.NewGuid().ToString("N"); EditorUtility.SetDirty(value); AssetDatabase.SaveAssetIfDirty(value); }

        /// <summary>Adds definitions to one existing scene configuration or creates it explicitly, with Undo.</summary>
        /// <param name="scene">Caller-supplied Scene input selecting the scene for this operation.</param>
        /// <param name="definition">Caller-supplied ObjectPoolObject input selecting the definition for this operation.</param>
        /// <returns>The ObjectPoolSceneConfiguration result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ObjectPoolSceneConfiguration ConfigureScene(Scene scene, ObjectPoolObject definition)
        {
            RequireAuthoring();
            if (Application.isPlaying || !scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Select a loaded editable scene outside Play Mode.");
            ObjectPoolSceneConfiguration configuration = null;
            foreach (var root in scene.GetRootGameObjects()) { configuration = root.GetComponentInChildren<ObjectPoolSceneConfiguration>(true); if (configuration) break; }
            if (!configuration)
            {
                var owner = new GameObject("CTRL_ObjectPooling_SceneConfiguration"); SceneManager.MoveGameObjectToScene(owner, scene); Undo.RegisterCreatedObjectUndo(owner, "Add Scene Pool Configuration"); configuration = Undo.AddComponent<ObjectPoolSceneConfiguration>(owner);
            }
            if (definition)
            {
                var serialized = new SerializedObject(configuration); var list = serialized.FindProperty("_definitions"); bool found = false;
                for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == definition) found = true;
                if (!found) { list.InsertArrayElementAtIndex(list.arraySize); list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = definition; serialized.ApplyModifiedProperties(); PrefabUtility.RecordPrefabInstancePropertyModifications(configuration); }
            }
            EditorSceneManager.MarkSceneDirty(scene); return configuration;
        }

        /// <summary>Requires an asset destination under Assets with an existing imported parent.</summary>
        /// <param name="path">The proposed project-relative asset destination.</param>
        private static void ValidateDestination(string path)
        {
            if (Path.GetExtension(path) != ".asset") throw new InvalidOperationException("Choose an .asset destination below Assets.");
            ValidateAssetPath(path);
            if (!AssetDatabase.IsValidFolder(Path.GetDirectoryName(path).Replace('\\', '/'))) throw new InvalidOperationException("The asset's parent folder is unavailable.");
        }

        /// <summary>Resolves a project-relative path against the current Unity project root.</summary>
        /// <param name="path">The project-relative input path.</param>
        /// <returns>The normalized absolute path.</returns>
        private static string ProjectPath(string path) => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.dataPath), path));

        /// <summary>Rejects malformed paths and junction or symbolic-link traversal outside the Assets boundary.</summary>
        /// <param name="path">The proposed project-relative Unity path.</param>
        private static void ValidateAssetPath(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal) || path.Contains("\\") || path.Split('/').Any(part => part.Length == 0 || part == "." || part == ".."))
                throw new InvalidOperationException("Use a contained Unity asset path below Assets.");
            string full = ProjectPath(path); string assets = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(assets, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Destination escapes Assets.");
            if (File.Exists(full) && (File.GetAttributes(full) & FileAttributes.ReparsePoint) != 0) throw new IOException("Destination contains a junction or symbolic link.");
            for (var directory = new DirectoryInfo(full); directory != null; directory = directory.Parent)
                if (directory.Exists && (directory.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("Destination contains a junction or symbolic link.");
        }

        /// <summary>Rejects keys with extensions, invalid segments or filesystem-relative traversal.</summary>
        /// <param name="key">The Resources lookup key proposed for the catalogue.</param>
        private static void ValidateResourceKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key) || key.Contains("\\") || key.Split('/').Any(part => part.Length == 0 || part == "." || part == ".." || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || part.EndsWith(".") || part.EndsWith(" ")) || Path.HasExtension(key))
                throw new InvalidOperationException("Use a relative catalogue Resources key without an extension or traversal.");
        }

        /// <summary>Creates only missing parents required by the explicit asset operation and verifies their exact spelling.</summary>
        /// <param name="folder">The intended project-relative folder under Assets.</param>
        private static void EnsureAssetFolder(string folder)
        {
            ValidateAssetPath(folder);
            string parent = "Assets";
            foreach (string segment in folder.Substring(7).Split('/'))
            {
                string child = parent + "/" + segment;
                ValidateAssetPath(child);
                string full = ProjectPath(child);
                if (AssetDatabase.IsValidFolder(child))
                {
                    if (AssetDatabase.GUIDToAssetPath(AssetDatabase.AssetPathToGUID(child)) != child)
                        throw new InvalidOperationException("Folder spelling conflicts with " + child + ". Existing content was preserved.");
                }
                else
                {
                    if (File.Exists(full) || Directory.Exists(full) || File.Exists(full + ".meta"))
                        throw new InvalidOperationException("Folder destination is occupied or not imported: " + child + ". Existing content was preserved.");
                    string guid = AssetDatabase.CreateFolder(parent, segment);
                    if (string.IsNullOrEmpty(guid) || AssetDatabase.GUIDToAssetPath(guid) != child)
                        throw new InvalidOperationException("Could not create the exact project folder: " + child + ".");
                }
                parent = child;
            }
        }
    }

    /// <summary>Rejects missing/ambiguous runtime catalogues and broken prefab references before a build.</summary>
    public sealed class ObjectPoolingBuildValidator : IPreprocessBuildWithReport
    {
        /// <summary>Runs the pooling checks after the shared build setup.</summary>
        public int callbackOrder => 50;
        /// <summary>Checks saved settings and catalogue content on every build, including incremental builds.</summary>
        /// <param name="report">The active Unity build report.</param>
        public void OnPreprocessBuild(BuildReport report)
        {
            var store = new BrickSettingsStore(Path.Combine(Path.GetDirectoryName(Application.dataPath), "ProjectSettings/GeurtsGameForge"));
            if (!store.Read(ObjectPoolingBrick.PackageId).enabled) return;
            var settings = store.Load<ObjectPoolingSettings>(ObjectPoolingBrick.PackageId);
            string error = settings.Validate();
            if (error.Length != 0) throw new BuildFailedException(error);

            Scene preview = default;
            try
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BuildForgeSetup.BootScenePath))
                    preview = EditorSceneManager.OpenPreviewScene(BuildForgeSetup.BootScenePath);
                var binding = ObjectPoolBootstrapCatalogue.Find(preview);
                ValidateCatalogue(binding ? binding.RequireCatalogue() : ReadLegacyCatalogue(settings.CatalogueResource));
            }
            catch (InvalidOperationException failure) { throw new BuildFailedException(failure.Message); }
            finally { if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview); }
        }

        /// <summary>Checks the selected catalogue and the lifetime of each authored startup definition.</summary>
        /// <param name="selected">The optional catalogue selected by the project's startup configuration.</param>
        private static void ValidateCatalogue(ObjectPoolCatalogue selected)
        {
            if (!selected) return;
            if (selected.Definitions == null || selected.PersistentStartup == null) throw new BuildFailedException("Catalogue lists must not be null.");
            foreach (var definition in selected.Definitions) ValidateDefinition(definition);
            foreach (var definition in selected.PersistentStartup)
            {
                ValidateDefinition(definition);
                if (definition.Lifetime != POOL_LIFETIME.PERSISTENT) throw new BuildFailedException("Startup preparation requires a persistent definition.");
            }
        }

        /// <summary>Reads the unique Resources catalogue for a pre-existing saved configuration without a typed binding.</summary>
        /// <param name="resourceKey">The legacy lookup from God's settings envelope.</param>
        /// <returns>The compatible asset or null for a project that supplies definitions directly.</returns>
        private static ObjectPoolCatalogue ReadLegacyCatalogue(string resourceKey)
        {
            int matches = 0; ObjectPoolCatalogue selected = null;
            foreach (string guid in AssetDatabase.FindAssets("t:ObjectPoolCatalogue"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (ObjectPoolAuthoring.ResourceKey(path) != resourceKey) continue;
                matches++;
                selected = AssetDatabase.LoadAssetAtPath<ObjectPoolCatalogue>(path);
            }
            // Direct-asset-only projects deliberately need no catalogue. Ambiguous keys always fail.
            if (matches > 1) throw new BuildFailedException("Object Pooling Resources key is ambiguous.");
            return selected;
        }

        /// <summary>Rejects an invalid authored definition before it can enter the player.</summary>
        /// <param name="definition">The catalogue definition being checked.</param>
        private static void ValidateDefinition(ObjectPoolObject definition)
        {
            string error = ObjectPoolAuthoring.Validate(definition);
            if (error.Length != 0) throw new BuildFailedException(error);
        }
    }
}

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
    [CustomEditor(typeof(ObjectPoolObject)), CanEditMultipleObjects]
    public sealed class ObjectPoolObjectEditor : ForgeThemedEditor { protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return ObjectPoolingAuthoringRules.Definition((ObjectPoolObject)item); } }
    [CustomEditor(typeof(ObjectPoolCatalogue)), CanEditMultipleObjects]
    public sealed class ObjectPoolCatalogueEditor : ForgeThemedEditor { protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return ObjectPoolingAuthoringRules.Catalogue((ObjectPoolCatalogue)item); } }
    [CustomEditor(typeof(ObjectPoolSceneConfiguration)), CanEditMultipleObjects]
    public sealed class ObjectPoolSceneConfigurationEditor : ForgeThemedEditor { protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return ObjectPoolingAuthoringRules.SceneConfiguration((ObjectPoolSceneConfiguration)item); } }
    [CustomEditor(typeof(ObjectPoolAudioSourceCompatibility)), CanEditMultipleObjects]
    public sealed class ObjectPoolAudioSourceEditor : ForgeThemedEditor { protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return ObjectPoolingAuthoringRules.AudioCompatibility((ObjectPoolAudioSourceCompatibility)item); } }

    /// <summary>Explicit project authoring operations. Opening the window never invokes these methods.</summary>
    public static class ObjectPoolAuthoring
    {
        /// <summary>Project-owned location for definitions created by the brick's automatic authoring workflow.</summary>
        public const string DefinitionFolder = "Assets/_Project/Data/Definitions/ObjectPooling";
        /// <summary>Resources key used for a newly authored catalogue; existing configured keys remain supported.</summary>
        public const string AuthoringCatalogueResource = "GeurtsGameForge/DATA_ObjectPooling_Catalogue";

        /// <summary>Creates a uniquely named definition in the standard data folder and registers it with Undo.</summary>
        /// <param name="draft">A valid in-memory creation draft.</param>
        /// <param name="catalogue">The project-owned catalogue receiving the definition.</param>
        /// <returns>The new saved definition. Existing definitions and folder metadata are preserved.</returns>
        public static ObjectPoolObject CreateInStandardFolder(ObjectPoolObject draft, ObjectPoolCatalogue catalogue)
        {
            if (Application.isPlaying) throw new InvalidOperationException("Create assets outside Play Mode.");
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
            if (Application.isPlaying) throw new InvalidOperationException("Create catalogues outside Play Mode.");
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
        public static ObjectPoolObject Draft(ObjectPoolObject source = null)
        { var value = source ? UnityEngine.Object.Instantiate(source) : ScriptableObject.CreateInstance<ObjectPoolObject>(); value.Identifier = Guid.NewGuid().ToString("N"); value.hideFlags = HideFlags.HideAndDontSave; return value; }

        /// <summary>Returns the first shared authored-content failure without changing data.</summary>
        public static string Validate(ObjectPoolObject value)
        {
            var issues = ValidateIssues(value); return issues.Count == 0 ? "" : issues[0].Message;
        }
        /// <summary>All applicable runtime and project authoring rules used by inspectors and explicit creation/validation.</summary>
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
            if (Application.isPlaying) throw new InvalidOperationException("Create assets outside Play Mode.");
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
            if (Application.isPlaying) throw new InvalidOperationException("Create catalogues outside Play Mode.");
            ValidateDestination(desiredPath);
            var value = ScriptableObject.CreateInstance<ObjectPoolCatalogue>();
            AssetDatabase.CreateAsset(value, AssetDatabase.GenerateUniqueAssetPath(desiredPath)); Undo.RegisterCreatedObjectUndo(value, "Create pool catalogue"); AssetDatabase.SaveAssetIfDirty(value); return value;
        }

        /// <summary>Repairs only the selected definition's identity, with Undo.</summary>
        public static void RepairIdentifier(ObjectPoolObject value)
        { if (!value || !AssetDatabase.Contains(value)) throw new InvalidOperationException("Select a project asset."); ValidateDestination(AssetDatabase.GetAssetPath(value)); Undo.RecordObject(value, "Repair pool identifier"); value.Identifier = Guid.NewGuid().ToString("N"); EditorUtility.SetDirty(value); AssetDatabase.SaveAssets(); }

        /// <summary>Adds definitions to one existing scene configuration or creates it explicitly, with Undo.</summary>
        public static ObjectPoolSceneConfiguration ConfigureScene(Scene scene, ObjectPoolObject definition)
        {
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

        private static void ValidateDestination(string path)
        {
            if (Path.GetExtension(path) != ".asset") throw new InvalidOperationException("Choose an .asset destination below Assets.");
            ValidateAssetPath(path);
            if (!AssetDatabase.IsValidFolder(Path.GetDirectoryName(path).Replace('\\', '/'))) throw new InvalidOperationException("The asset's parent folder is unavailable.");
        }

        private static string ProjectPath(string path) => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.dataPath), path));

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

        private static void ValidateResourceKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key) || key.Contains("\\") || key.Split('/').Any(part => part.Length == 0 || part == "." || part == ".." || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || part.EndsWith(".") || part.EndsWith(" ")) || Path.HasExtension(key))
                throw new InvalidOperationException("Use a relative catalogue Resources key without an extension or traversal.");
        }

        // Create only parents needed by this explicit asset action; no general project-folder setup or relocation.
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
        public int callbackOrder => 50;
        /// <summary>Checks the active Resources key and each referenced definition without authoring content.</summary>
        public void OnPreprocessBuild(BuildReport report)
        {
            var store = new BrickSettingsStore(Path.Combine(Path.GetDirectoryName(Application.dataPath), "ProjectSettings/GeurtsGameForge"));
            if (!store.Read(ObjectPoolingBrick.PackageId).enabled) return;
            var settings = store.Load<ObjectPoolingSettings>(ObjectPoolingBrick.PackageId);
            if (settings.Validate().Length != 0) throw new BuildFailedException(settings.Validate());
            int matches = 0; ObjectPoolCatalogue selected = null;
            foreach (string guid in AssetDatabase.FindAssets("t:ObjectPoolCatalogue"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid); int marker = path.LastIndexOf("/Resources/", StringComparison.Ordinal);
                if (marker < 0) continue;
                string key = path.Substring(marker + 11); key = key.Substring(0, key.Length - Path.GetExtension(key).Length);
                if (key != settings.CatalogueResource) continue; matches++; selected = AssetDatabase.LoadAssetAtPath<ObjectPoolCatalogue>(path);
            }
            // Direct-asset-only projects deliberately need no catalogue. Ambiguous keys always fail.
            if (matches > 1) throw new BuildFailedException("Object Pooling Resources key is ambiguous.");
            if (selected) { if (selected.Definitions == null || selected.PersistentStartup == null) throw new BuildFailedException("Catalogue lists must not be null."); foreach (var definition in selected.Definitions) { string error = ObjectPoolAuthoring.Validate(definition); if (error.Length > 0) throw new BuildFailedException(error); } foreach (var definition in selected.PersistentStartup) { string error = ObjectPoolAuthoring.Validate(definition); if (error.Length > 0) throw new BuildFailedException(error); if (definition.Lifetime != POOL_LIFETIME.PERSISTENT) throw new BuildFailedException("Startup preparation requires a persistent definition."); } }
        }
    }
}

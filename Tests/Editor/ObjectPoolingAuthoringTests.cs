// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.ObjectPooling.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.ObjectPooling.Tests
{
    /// <summary>Exercises Object Pooling Authoring behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class ObjectPoolingAuthoringTests
    {
        /// <summary>Checks that the saved typed reference survives an asset move outside Resources.</summary>
        [Test]
        public void BootstrapCatalogueSurvivesMovingItsAsset()
        {
            string name = "GeurtsPoolingTest_" + Guid.NewGuid().ToString("N");
            string folder = "Assets/" + name;
            string originalPath = folder + "/Original.asset";
            string movedPath = folder + "/Moved.asset";
            string prefabPath = folder + "/Bootstrap.prefab";
            Scene scene = default;
            AssetDatabase.CreateFolder("Assets", name);
            try
            {
                var catalogue = ScriptableObject.CreateInstance<ObjectPoolCatalogue>();
                AssetDatabase.CreateAsset(catalogue, originalPath);
                scene = EditorSceneManager.NewPreviewScene();
                var host = new GameObject("CTRL_ObjectPooling_BootstrapCatalogue");
                SceneManager.MoveGameObjectToScene(host, scene);
                host.AddComponent<ObjectPoolBootstrapCatalogue>().Configure(catalogue);

                Assert.That(PrefabUtility.SaveAsPrefabAsset(host, prefabPath), Is.Not.Null);
                Assert.That(EditorSceneManager.ClosePreviewScene(scene), Is.True);
                Assert.That(AssetDatabase.MoveAsset(originalPath, movedPath), Is.Empty);

                scene = EditorSceneManager.NewPreviewScene();
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                PrefabUtility.InstantiatePrefab(prefab, scene);
                var binding = ObjectPoolBootstrapCatalogue.Find(scene);
                Assert.That(binding, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(binding.RequireCatalogue()), Is.EqualTo(movedPath));
            }
            finally
            {
                if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
                AssetDatabase.DeleteAsset(folder);
            }
        }

        /// <summary>Checks that absent configuration is distinguished from incomplete and ambiguous bindings.</summary>
        [Test]
        public void BootstrapCatalogueReportsIncompleteAndAmbiguousBindings()
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                Assert.That(ObjectPoolBootstrapCatalogue.Find(scene), Is.Null);
                var first = new GameObject("First Binding");
                SceneManager.MoveGameObjectToScene(first, scene);
                var incomplete = first.AddComponent<ObjectPoolBootstrapCatalogue>();
                Assert.That(ObjectPoolBootstrapCatalogue.Find(scene), Is.EqualTo(incomplete));
                Assert.That(() => incomplete.RequireCatalogue(), Throws.InvalidOperationException.With.Message.Contains("Assign"));

                var second = new GameObject("Second Binding");
                SceneManager.MoveGameObjectToScene(second, scene);
                second.AddComponent<ObjectPoolBootstrapCatalogue>();
                Assert.That(() => ObjectPoolBootstrapCatalogue.Find(scene), Throws.InvalidOperationException.With.Message.Contains("exactly one"));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        /// <summary>Verifies independent hidden rules run even when another section is invalid.</summary>
        [Test]
        public void IndependentHiddenRulesRunEvenWhenAnotherSectionIsInvalid()
        {
            var draft = ObjectPoolAuthoring.Draft();
            try
            {
                draft.Maximum = 0; draft.LifetimeSeconds = -1; draft.Particles = null;
                var issues = draft.ValidateIssues();
                Assert.That(issues.Any(i => i.Section == "Prefab"), Is.True);
                Assert.That(issues.Any(i => i.Section == "Capacity"), Is.True);
                Assert.That(issues.Any(i => i.Section == "Automatic Return/Lifetime"), Is.True);
                Assert.That(issues.Any(i => i.Section == "Automatic Return/Completion"), Is.True);
                Assert.That(draft.Validate(), Is.EqualTo(issues[0].Message));
                using (var cache = new ForgeAuthoringValidation(() => new[] { ObjectPoolingAuthoringRules.Definition(draft) }))
                {
                    Assert.That(cache.Summary("Capacity").FindingCount, Is.EqualTo(1));
                    Assert.That(cache.Summary("Automatic Return").FindingCount, Is.GreaterThanOrEqualTo(2));
                    Assert.That(cache.Summary("Automatic Return").Severity, Is.EqualTo(FORGE_AUTHORING_SEVERITY.ERROR));
                }
                LogAssert.NoUnexpectedReceived();
            }
            finally { Object.DestroyImmediate(draft); }
        }
        /// <summary>Verifies undo clears only corrected scope and multi object context is preserved.</summary>
        /// <returns>The native Editor check across the required update frames.</returns>
        [UnityTest]
        public IEnumerator UndoClearsOnlyCorrectedScopeAndMultiObjectContextIsPreserved()
        {
            var first = ObjectPoolAuthoring.Draft(); first.name = "First";
            var second = ObjectPoolAuthoring.Draft(); second.name = "Second";
            try
            {
                using (var cache = new ForgeAuthoringValidation(() => new[] { ObjectPoolingAuthoringRules.Definition(first), ObjectPoolingAuthoringRules.Definition(second) }))
                {
                    Assert.That(cache.Summary("Capacity").Clean, Is.True);
                    Undo.RecordObject(first, "Change test capacity"); first.Maximum = 0; Undo.FlushUndoRecordObjects(); cache.Invalidate();
                    Assert.That(cache.Summary("Capacity").FindingCount, Is.EqualTo(1));
                    Assert.That(cache.Results[0].Owner, Does.StartWith("First ["));
                    Assert.That(cache.Results[1].Owner, Does.StartWith("Second ["));
                    Undo.PerformUndo(); yield return null;
                    Assert.That(cache.Summary("Capacity").Clean, Is.True);
                    Assert.That(cache.Summary("Prefab").FindingCount, Is.EqualTo(2));
                    LogAssert.NoUnexpectedReceived();
                }
            }
            finally { Undo.ClearUndo(first); Object.DestroyImmediate(first); Object.DestroyImmediate(second); }
        }
        /// <summary>Verifies catalogue startup rule retains per entry context and no mutation.</summary>
        [Test]
        public void CatalogueStartupRuleRetainsPerEntryContextAndNoMutation()
        {
            var catalogue = ScriptableObject.CreateInstance<ObjectPoolCatalogue>(); var draft = ObjectPoolAuthoring.Draft();
            try
            {
                catalogue.Definitions = new[] { draft, draft }; catalogue.PersistentStartup = new[] { draft };
                string before = JsonUtility.ToJson(catalogue);
                var result = ObjectPoolingAuthoringRules.Catalogue(catalogue);
                Assert.That(result.Findings.Any(f => f.Section == "Startup" && f.Message.StartsWith("Startup pool definitions")), Is.True);
                Assert.That(result.Findings.All(f => f.Field.Contains("Definition [")), Is.True);
                Assert.That(JsonUtility.ToJson(catalogue), Is.EqualTo(before));
                LogAssert.NoUnexpectedReceived();
            }
            finally { Object.DestroyImmediate(catalogue); Object.DestroyImmediate(draft); }
        }
        /// <summary>Verifies preview admission reports missing selection without allocating scene.</summary>
        [Test]
        public void PreviewAdmissionReportsMissingSelectionWithoutAllocatingScene()
        {
            int before = UnityEditor.SceneManagement.EditorSceneManager.previewSceneCount;
            Assert.That(ObjectPoolingPreview.ValidateDefinition(null), Does.Contain("Select a definition"));
            Assert.That(UnityEditor.SceneManagement.EditorSceneManager.previewSceneCount, Is.EqualTo(before));
            LogAssert.NoUnexpectedReceived();
        }
        /// <summary>Verifies native window shows selection reason and collapsed draft finding without console spam.</summary>
        /// <returns>The native Editor check across the required update frames.</returns>
        [UnityTest]
        public IEnumerator NativeWindowShowsSelectionReasonAndCollapsedDraftFindingWithoutConsoleSpam()
        {
            var window = ScriptableObject.CreateInstance<ObjectPoolingWindow>();
            try
            {
                window.Show(); window.CreateGUI(); yield return null;
                var root = window.rootVisualElement;
                var duplicate = root.Query<Button>().ToList().Single(button => button.text == "Duplicate selected");
                duplicate.Focus(); using (var submit = NavigationSubmitEvent.GetPooled()) duplicate.SendEvent(submit);
                double clickDeadline = EditorApplication.timeSinceStartup + 5;
                while (!root.Q<Label>("pooling-status").text.Contains("Select a definition") && EditorApplication.timeSinceStartup < clickDeadline) yield return null;
                Assert.That(root.Q<Label>("pooling-status").text, Does.Contain("Warning").And.Contain("Select a definition"));
                var create = root.Query<Button>().ToList().Single(button => button.text == "Create New");
                create.Focus(); using (var submit = NavigationSubmitEvent.GetPooled()) create.SendEvent(submit);
                clickDeadline = EditorApplication.timeSinceStartup + 5;
                while (typeof(ObjectPoolingWindow).GetField("_draft", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(window) == null && EditorApplication.timeSinceStartup < clickDeadline) yield return null;
                var foldout = root.Q<Foldout>("Creation draft"); foldout.value = false;
                double deadline = EditorApplication.timeSinceStartup + 5;
                while (!foldout.text.Contains("Error") && EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert.That(foldout.text, Does.Contain("Error"));
                var draft = (ObjectPoolObject)typeof(ObjectPoolingWindow).GetField("_draft", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(window);
                string before = JsonUtility.ToJson(draft); foldout.value = true; yield return null;
                Assert.That(JsonUtility.ToJson(draft), Is.EqualTo(before));
                Assert.That(root.Query<Foldout>().ToList().Count, Is.GreaterThanOrEqualTo(8));
                Assert.That(root.Query<Button>().ToList().Single(button => button.text == "Cancel creation draft").parent, Is.Not.SameAs(foldout.contentContainer));
                var settings = (ObjectPoolingSettings)typeof(ObjectPoolingWindow).GetField("_settings", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(window);
                int maximum = settings.DefaultMaximum;
                var settingsButton = root.Query<Button>().ToList().Single(button => button.tooltip == "Open Settings and help");
                var tabLabel = settingsButton.Q<Label>();
                string initialTabLabel = tabLabel.text;
                var invalidate = typeof(ObjectPoolingWindow).GetMethod("InvalidateFindings", BindingFlags.NonPublic | BindingFlags.Instance);
                settings.DefaultMaximum = 0;
                invalidate.Invoke(window, null);
                deadline = EditorApplication.timeSinceStartup + 5;
                while (!tabLabel.text.Contains("Error") && EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert.That(tabLabel.text, Does.Contain("Error"), "The inactive Settings tab must expose its current finding.");
                settings.DefaultMaximum = maximum;
                invalidate.Invoke(window, null);
                deadline = EditorApplication.timeSinceStartup + 5;
                while (tabLabel.text != initialTabLabel && EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert.That(tabLabel.text, Is.EqualTo(initialTabLabel), "Corrected inputs must clear the inactive tab's stale error.");
                settingsButton.Focus(); using (var submit = NavigationSubmitEvent.GetPooled()) settingsButton.SendEvent(submit);
                deadline = EditorApplication.timeSinceStartup + 5;
                var settingsPanel = root.Q<VisualElement>("pooling-tab-Settings and help");
                while (settingsPanel.resolvedStyle.display != DisplayStyle.Flex && EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert.That(settingsPanel.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(JsonUtility.ToJson(draft), Is.EqualTo(before));
                LogAssert.NoUnexpectedReceived();
            }
            finally { window.Close(); }
        }
        /// <summary>Verifies preview scope uses the same rules before its controls open.</summary>
        [Test]
        public void PreviewScopeUsesTheSameRulesBeforeItsControlsOpen()
        {
            var draft = ObjectPoolAuthoring.Draft();
            try
            {
                draft.Maximum = 0;
                var result = ObjectPoolingAuthoringRules.Preview(draft);
                Assert.That(result.Findings.Any(f => f.Section == "Capacity"), Is.True);
                Assert.That(result.Findings.Any(f => f.Section == "Prefab"), Is.True);
                var missing = ObjectPoolingAuthoringRules.Preview(null);
                Assert.That(missing.State, Is.EqualTo(FORGE_AUTHORING_STATE.NOT_CHECKED));
                Assert.That(missing.Findings[0].Severity, Is.EqualTo(FORGE_AUTHORING_SEVERITY.WARNING));
                LogAssert.NoUnexpectedReceived();
            }
            finally { Object.DestroyImmediate(draft); }
        }
        /// <summary>Verifies suggested new filename uses naming without changing authored identity.</summary>
        [Test]
        public void SuggestedNewFilenameUsesNamingWithoutChangingAuthoredIdentity()
        {
            var method = typeof(ObjectPoolingWindow).GetMethod("SuggestedDefinitionName", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method.Invoke(null, new object[] { "rocket trail" }), Is.EqualTo("DATA_ObjectPooling_RocketTrail"));
            Assert.That(method.Invoke(null, new object[] { "***" }), Is.EqualTo("DATA_ObjectPooling_Pool"));
            Assert.That(method.Invoke(null, new object[] { "42 sparks" }), Is.EqualTo("DATA_ObjectPooling_Pool42Sparks"), "Numeric display text cannot make the generated Description begin with a digit.");
        }
    }

    /// <summary>Exercises Object Pooling Automatic Authoring behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class ObjectPoolingAutomaticAuthoringTests
    {
        private string _key, _catalogueFolder, _fixtureFolder;
        private ObjectPoolObject _draft;
        private readonly List<string> _createdAssets = new List<string>();
        private readonly List<string> _missingFolders = new List<string>();

        /// <summary>Creates an isolated prefab and records only missing authoring parents for scoped test cleanup.</summary>
        [SetUp]
        public void SetUp()
        {
            string token = Guid.NewGuid().ToString("N");
            _key = "GeurtsGameForge/PoolingAuto" + token + "/DATA_ObjectPooling_Catalogue";
            _catalogueFolder = "Assets/_Project/Settings/Resources/GeurtsGameForge/PoolingAuto" + token;
            _fixtureFolder = "Assets/PoolingAuto" + token;
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(_fixtureFolder));
            foreach (string folder in new[] { ObjectPoolAuthoring.DefinitionFolder, "Assets/_Project/Settings/Resources/GeurtsGameForge" })
            {
                string current = "Assets";
                foreach (string segment in folder.Substring(7).Split('/'))
                {
                    current += "/" + segment;
                    if (!AssetDatabase.IsValidFolder(current) && !_missingFolders.Contains(current)) _missingFolders.Add(current);
                }
            }
            var root = new GameObject("PRFB_ObjectPooling_AutoTest");
            try
            {
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, _fixtureFolder + "/PRFB_ObjectPooling_AutoTest.prefab");
                _draft = ObjectPoolAuthoring.Draft(); _draft.Prefab = prefab; _draft.DisplayName = "Automatic " + token;
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>Deletes only test-owned assets and empty test-created parents, preserving existing content.</summary>
        [TearDown]
        public void TearDown()
        {
            if (_draft) Object.DestroyImmediate(_draft);
            foreach (string path in _createdAssets) AssetDatabase.DeleteAsset(path);
            _createdAssets.Clear();
            AssetDatabase.DeleteAsset(_catalogueFolder); AssetDatabase.DeleteAsset(_fixtureFolder);
            // Remove only test-created parents that remain empty; never delete pre-existing folders or other assets.
            foreach (string path in _missingFolders.OrderByDescending(path => path.Length))
                if (AssetDatabase.IsValidFolder(path) && Directory.GetFileSystemEntries(path).Length == 0) AssetDatabase.DeleteAsset(path);
            _missingFolders.Clear();
        }

        /// <summary>Verifies automatic saving creates parents reuses catalogue and preserves guids.</summary>
        [Test]
        public void AutomaticSavingCreatesParentsReusesCatalogueAndPreservesGuids()
        {
            var catalogue = ObjectPoolAuthoring.GetOrCreateCatalogue(_key);
            string path = AssetDatabase.GetAssetPath(catalogue), guid = AssetDatabase.AssetPathToGUID(path);
            string folderGuid = AssetDatabase.AssetPathToGUID(_catalogueFolder);
            byte[] meta = File.ReadAllBytes(path + ".meta");
            Assert.That(path, Is.EqualTo("Assets/_Project/Settings/Resources/" + _key + ".asset"));
            Assert.That(ObjectPoolAuthoring.GetOrCreateCatalogue(_key), Is.SameAs(catalogue));
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid));
            Assert.That(AssetDatabase.AssetPathToGUID(_catalogueFolder), Is.EqualTo(folderGuid));
            Assert.That(File.ReadAllBytes(path + ".meta"), Is.EqualTo(meta));
            Assert.That(Resources.Load<ObjectPoolCatalogue>(_key), Is.SameAs(catalogue));
        }

        /// <summary>Verifies automatic definitions use unique paths preserve prefab and undo registration.</summary>
        [Test]
        public void AutomaticDefinitionsUseUniquePathsPreservePrefabAndUndoRegistration()
        {
            var catalogue = ObjectPoolAuthoring.GetOrCreateCatalogue(_key);
            byte[] prefab = File.ReadAllBytes(AssetDatabase.GetAssetPath(_draft.Prefab));
            var first = ObjectPoolAuthoring.CreateInStandardFolder(_draft, catalogue);
            _createdAssets.Add(AssetDatabase.GetAssetPath(first));
            string guid = AssetDatabase.AssetPathToGUID(_createdAssets[0]);
            byte[] bytes = File.ReadAllBytes(_createdAssets[0]);
            var duplicate = ObjectPoolAuthoring.Draft(first);
            try
            {
                Undo.IncrementCurrentGroup();
                var second = ObjectPoolAuthoring.CreateInStandardFolder(duplicate, catalogue);
                _createdAssets.Add(AssetDatabase.GetAssetPath(second));
                Assert.That(_createdAssets[0], Does.StartWith(ObjectPoolAuthoring.DefinitionFolder + "/DATA_ObjectPooling_"));
                Assert.That(_createdAssets[1], Is.Not.EqualTo(_createdAssets[0]));
                Assert.That(second.Identifier, Is.Not.EqualTo(first.Identifier));
                Assert.That(catalogue.Definitions, Is.EqualTo(new[] { first, second }));
                Assert.That(AssetDatabase.AssetPathToGUID(_createdAssets[0]), Is.EqualTo(guid));
                Assert.That(File.ReadAllBytes(_createdAssets[0]), Is.EqualTo(bytes));
                Assert.That(File.ReadAllBytes(AssetDatabase.GetAssetPath(_draft.Prefab)), Is.EqualTo(prefab));
                Undo.FlushUndoRecordObjects(); Undo.PerformUndo();
                Assert.That(catalogue.Definitions, Is.EqualTo(new[] { first }));
            }
            finally { Object.DestroyImmediate(duplicate); }
        }

        /// <summary>Verifies existing catalogue outside standard folder is reused without relocation.</summary>
        [Test]
        public void ExistingCatalogueOutsideStandardFolderIsReusedWithoutRelocation()
        {
            AssetDatabase.CreateFolder(_fixtureFolder, "Resources");
            AssetDatabase.CreateFolder(_fixtureFolder + "/Resources", "GeurtsGameForge");
            AssetDatabase.CreateFolder(_fixtureFolder + "/Resources/GeurtsGameForge", Path.GetFileName(_catalogueFolder));
            string path = _fixtureFolder + "/Resources/" + _key + ".asset";
            var catalogue = ObjectPoolAuthoring.CreateCatalogue(path); string guid = AssetDatabase.AssetPathToGUID(path);
            Assert.That(ObjectPoolAuthoring.GetOrCreateCatalogue(_key), Is.SameAs(catalogue));
            Assert.That(AssetDatabase.GetAssetPath(catalogue), Is.EqualTo(path));
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid));
            Assert.That(AssetDatabase.IsValidFolder(_catalogueFolder), Is.False);
        }

        /// <summary>Verifies wrong type and ambiguous resources keys preserve existing assets.</summary>
        [Test]
        public void WrongTypeAndAmbiguousResourcesKeysPreserveExistingAssets()
        {
            var catalogue = ObjectPoolAuthoring.GetOrCreateCatalogue(_key);
            string path = AssetDatabase.GetAssetPath(catalogue);
            AssetDatabase.CreateFolder(_fixtureFolder, "Resources");
            AssetDatabase.CreateFolder(_fixtureFolder + "/Resources", "GeurtsGameForge");
            AssetDatabase.CreateFolder(_fixtureFolder + "/Resources/GeurtsGameForge", Path.GetFileName(_catalogueFolder));
            string other = _fixtureFolder + "/Resources/" + _key + ".asset";
            ObjectPoolAuthoring.CreateCatalogue(other);
            Assert.Throws<InvalidOperationException>(() => ObjectPoolAuthoring.GetOrCreateCatalogue(_key));
            AssetDatabase.DeleteAsset(other);
            AssetDatabase.DeleteAsset(path);
            var wrong = ScriptableObject.CreateInstance<ObjectPoolObject>(); AssetDatabase.CreateAsset(wrong, path);
            byte[] asset = File.ReadAllBytes(path), meta = File.ReadAllBytes(path + ".meta");
            Assert.Throws<InvalidOperationException>(() => ObjectPoolAuthoring.GetOrCreateCatalogue(_key));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(asset)); Assert.That(File.ReadAllBytes(path + ".meta"), Is.EqualTo(meta));
        }

        /// <summary>Verifies invalid resources keys fail before creating folders.</summary>
        /// <param name="key">Malformed catalogue key that must be rejected before writing content.</param>
        [TestCase("../Escaped")]
        [TestCase("/Absolute")]
        [TestCase("Folder\\Catalogue")]
        [TestCase("Folder//Catalogue")]
        [TestCase("Folder/Catalogue.asset")]
        [TestCase("Folder/../Catalogue")]
        [TestCase("Folder/Catalogue ")]
        [TestCase("C:/Catalogue")]
        public void InvalidResourcesKeysFailBeforeCreatingFolders(string key)
        {
            string[] before = AssetDatabase.GetAllAssetPaths();
            Assert.Throws<InvalidOperationException>(() => ObjectPoolAuthoring.GetOrCreateCatalogue(key));
            Assert.That(AssetDatabase.GetAllAssetPaths(), Is.EqualTo(before));
        }

        /// <summary>Verifies unimported metadata collision is preserved and invalid draft creates nothing.</summary>
        [Test]
        public void UnimportedMetadataCollisionIsPreservedAndInvalidDraftCreatesNothing()
        {
            var catalogue = ObjectPoolAuthoring.GetOrCreateCatalogue(_key);
            string[] before = AssetDatabase.GetAllAssetPaths();
            _draft.Maximum = 0;
            Assert.Throws<InvalidOperationException>(() => ObjectPoolAuthoring.CreateInStandardFolder(_draft, catalogue));
            Assert.That(AssetDatabase.GetAllAssetPaths(), Is.EqualTo(before));
            string path = AssetDatabase.GetAssetPath(catalogue); AssetDatabase.DeleteAsset(path);
            byte[] occupied = new byte[] { 1, 2, 3, 4 };
            File.WriteAllBytes(path + ".meta", occupied);
            try
            {
                Assert.Throws<InvalidOperationException>(() => ObjectPoolAuthoring.GetOrCreateCatalogue(_key));
                Assert.That(File.ReadAllBytes(path + ".meta"), Is.EqualTo(occupied));
                Assert.That(File.Exists(path), Is.False);
            }
            finally { File.Delete(path + ".meta"); }
        }

        /// <summary>Verifies create button connects runtime and preserves enabled and unrelated settings.</summary>
        /// <returns>The native Editor check across the required update frames.</returns>
        [UnityTest]
        public IEnumerator CreateButtonConnectsRuntimeAndPreservesEnabledAndUnrelatedSettings()
        {
            string settingsPath = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ProjectSettings/GeurtsGameForge", ObjectPoolingBrick.PackageId + ".json");
            byte[] original = File.Exists(settingsPath) ? File.ReadAllBytes(settingsPath) : null;
            var store = new Geurts.GameForge.God.BrickSettingsStore(Path.GetDirectoryName(settingsPath));
            var window = ScriptableObject.CreateInstance<ObjectPoolingWindow>();
            try
            {
                store.Save(ObjectPoolingBrick.PackageId, new ObjectPoolingSettings { CatalogueResource = _key, CreationsPerFrame = 9, DefaultMaximum = 321 });
                store.SetEnabled(ObjectPoolingBrick.PackageId, false);
                byte[] savedBeforeOpen = File.ReadAllBytes(settingsPath);
                window.Show(); window.CreateGUI(); yield return null;
                Assert.That(File.ReadAllBytes(settingsPath), Is.EqualTo(savedBeforeOpen));
                typeof(ObjectPoolingWindow).GetMethod("BeginDraft", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(window, new object[] { null });
                var draft = (ObjectPoolObject)typeof(ObjectPoolingWindow).GetField("_draft", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window);
                draft.Prefab = _draft.Prefab; draft.DisplayName = _draft.DisplayName;
                var unsaved = (ObjectPoolingSettings)typeof(ObjectPoolingWindow).GetField("_settings", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window);
                unsaved.CreationsPerFrame = 77;
                window.rootVisualElement.Q<Foldout>("Creation draft").value = true;
                var button = window.rootVisualElement.Query<Button>().ToList().Single(item => item.text == "Create Object Pool Object");
                button.Focus(); using (var submit = NavigationSubmitEvent.GetPooled()) button.SendEvent(submit);
                double deadline = EditorApplication.timeSinceStartup + 5;
                ObjectPoolObject selected;
                do
                {
                    yield return null;
                    selected = (ObjectPoolObject)typeof(ObjectPoolingWindow).GetField("_selected", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window);
                } while (!selected && EditorApplication.timeSinceStartup < deadline);
                Assert.That(selected, Is.Not.Null, window.rootVisualElement.Q<Label>("pooling-status").text);
                _createdAssets.Add(AssetDatabase.GetAssetPath(selected));
                Assert.That(Resources.Load<ObjectPoolCatalogue>(_key).Definitions, Does.Contain(selected));
                var saved = store.Load<ObjectPoolingSettings>(ObjectPoolingBrick.PackageId);
                Assert.That(saved.CatalogueResource, Is.EqualTo(_key));
                Assert.That(saved.CreationsPerFrame, Is.EqualTo(9));
                Assert.That(saved.DefaultMaximum, Is.EqualTo(321));
                Assert.That(store.Read(ObjectPoolingBrick.PackageId).enabled, Is.False);
                Assert.That(unsaved.CreationsPerFrame, Is.EqualTo(77));
                string[] assets = AssetDatabase.GetAllAssetPaths(); byte[] settings = File.ReadAllBytes(settingsPath);
                typeof(ObjectPoolingWindow).GetMethod("BeginDraft", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(window, new object[] { null });
                var cancel = window.rootVisualElement.Query<Button>().ToList().Single(item => item.text == "Cancel creation draft");
                cancel.Focus(); using (var submit = NavigationSubmitEvent.GetPooled()) cancel.SendEvent(submit);
                yield return null;
                Assert.That(AssetDatabase.GetAllAssetPaths(), Is.EqualTo(assets));
                Assert.That(File.ReadAllBytes(settingsPath), Is.EqualTo(settings));
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                window.Close();
                if (original != null) File.WriteAllBytes(settingsPath, original);
                else store.Delete(ObjectPoolingBrick.PackageId);
            }
        }

        /// <summary>Verifies help has larger wrapped text at normal and narrow sizes without authoring on open.</summary>
        /// <returns>The native Editor check across the required update frames.</returns>
        [UnityTest]
        public IEnumerator HelpHasLargerWrappedTextAtNormalAndNarrowSizesWithoutAuthoringOnOpen()
        {
            string[] before = AssetDatabase.GetAllAssetPaths();
            var window = ScriptableObject.CreateInstance<ObjectPoolingWindow>();
            try
            {
                window.Show(); window.CreateGUI();
                typeof(ObjectPoolingWindow).GetMethod("SelectTab", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(window, new object[] { "Settings and help" });
                window.rootVisualElement.Q<Foldout>("Help and Examples").value = true;
                foreach (float width in new[] { 1000f, 360f })
                {
                    window.position = new Rect(0, 0, width, 760); yield return null; yield return null;
                    var help = window.rootVisualElement.Q<VisualElement>("pooling-help-content");
                    var blocks = help.Children().Where(item => item.ClassListContains("forge-card")).ToArray();
                    Assert.That(blocks.Length, Is.EqualTo(4));
                    foreach (var block in blocks)
                    {
                        var labels = block.Query<Label>().ToList();
                        Assert.That(labels[0].resolvedStyle.fontSize, Is.GreaterThanOrEqualTo(18));
                        foreach (var body in labels.Skip(1))
                        {
                            Assert.That(body.resolvedStyle.fontSize, Is.GreaterThanOrEqualTo(14));
                            Assert.That(body.resolvedStyle.whiteSpace, Is.EqualTo(WhiteSpace.Normal));
                            Assert.That(body.worldBound.xMax, Is.LessThanOrEqualTo(help.worldBound.xMax + 1));
                            Assert.That(body.resolvedStyle.marginBottom, Is.GreaterThanOrEqualTo(8));
                        }
                    }
                }
                Assert.That(AssetDatabase.GetAllAssetPaths(), Is.EqualTo(before));
                Assert.That(window.rootVisualElement.Query<Button>().ToList().Any(button => button.text.Contains("Create catalogue…")), Is.False);
                LogAssert.NoUnexpectedReceived();
            }
            finally { window.Close(); }
        }
    }
}

// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.ObjectPooling.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.ObjectPooling.Tests
{
    public sealed class ObjectPoolingAuthoringTests
    {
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
        [Test]
        public void PreviewAdmissionReportsMissingSelectionWithoutAllocatingScene()
        {
            int before = UnityEditor.SceneManagement.EditorSceneManager.previewSceneCount;
            Assert.That(ObjectPoolingPreview.ValidateDefinition(null), Does.Contain("Select a definition"));
            Assert.That(UnityEditor.SceneManagement.EditorSceneManager.previewSceneCount, Is.EqualTo(before));
            LogAssert.NoUnexpectedReceived();
        }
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
                settings.DefaultMaximum = 0;
                typeof(ObjectPoolingWindow).GetMethod("InvalidateFindings", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(window, null);
                var settingsButton = root.Query<Button>().ToList().Single(button => button.tooltip == "Open Settings and help");
                var tabLabel = settingsButton.Q<Label>(); deadline = EditorApplication.timeSinceStartup + 5;
                while (!tabLabel.text.Contains("Error") && EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert.That(tabLabel.text, Does.Contain("Error"), "The inactive Settings tab must expose its current finding.");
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
        [Test]
        public void SuggestedNewFilenameUsesNamingWithoutChangingAuthoredIdentity()
        {
            var method = typeof(ObjectPoolingWindow).GetMethod("SuggestedDefinitionName", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method.Invoke(null, new object[] { "rocket trail" }), Is.EqualTo("DATA_ObjectPooling_RocketTrail"));
            Assert.That(method.Invoke(null, new object[] { "***" }), Is.EqualTo("DATA_ObjectPooling_Pool"));
            Assert.That(method.Invoke(null, new object[] { "42 sparks" }), Is.EqualTo("DATA_ObjectPooling_Pool42Sparks"), "Numeric display text cannot make the generated Description begin with a digit.");
        }
    }
}

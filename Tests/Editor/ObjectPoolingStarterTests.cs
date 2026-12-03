// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.ObjectPooling.Editor;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;
using UnityEngine.UIElements;

namespace Geurts.GameForge.ObjectPooling.Tests
{
    /// <summary>Checks starter discovery, lifecycle safety, and read-only menu behavior.</summary>
    public sealed class ObjectPoolingStarterTests
    {
        /// <summary>Checks the installed package identity, version, mandatory dependency, and stripping declarations.</summary>
        [Test]
        public void PackageContractMatchesManifestAndPreservation()
        {
            var brick = new ObjectPoolingBrick();
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(ObjectPoolingBrick).Assembly);
            Assert.That(package, Is.Not.Null, "Run from an installed UPM package, not copied source files.");
            Assert.That(package.name, Is.EqualTo(brick.Id));
            Assert.That(package.version, Is.EqualTo(brick.Version));
            Assert.That(brick.Dependencies, Is.EqualTo(new[] { BrickHost.GodId }));
            Assert.That(package.dependencies.Count(dependency => dependency.name.StartsWith("com.geurts.", StringComparison.Ordinal)), Is.EqualTo(1));
            Assert.That(package.dependencies.Single(dependency => dependency.name == BrickHost.GodId).version, Is.EqualTo("0.38.3"));
            Assert.That(typeof(ObjectPoolingBrick).GetCustomAttribute<BrickAttribute>(), Is.Not.Null);
            Assert.That(typeof(ObjectPoolingBrick).GetCustomAttribute<PreserveAttribute>(), Is.Not.Null);
            Assert.That(File.ReadAllText(Path.Combine(package.resolvedPath, "Runtime", "link.xml")), Does.Contain(typeof(ObjectPoolingBrick).FullName));
            MethodInfo opener = typeof(ObjectPoolingWindow).GetMethod(nameof(ObjectPoolingWindow.Open));
            Assert.That(opener.GetCustomAttribute<BrickEditorMenuAttribute>().PackageId, Is.EqualTo(brick.Id));
            Assert.That(opener.GetCustomAttribute<MenuItem>().menuItem, Is.EqualTo("Tools/Geurts Game Forge/Object Pooling"));
        }

        /// <summary>Checks dependency waiting, repeated starts and stops without writing settings or creating gameplay objects.</summary>
        [Test]
        public void LifecycleWaitsForGodAndLeavesProjectContentUnchanged()
        {
            string storePath = Path.Combine(Path.GetTempPath(), "GeurtsStarterTests", Guid.NewGuid().ToString("N"));
            string[] beforeScenes = SceneState();
            ulong[] beforeObjects = SceneObjects();
            var brick = new ObjectPoolingBrick();
            brick.Stop();
            brick.Stop();
            using (var registry = new BrickRegistry(new BrickSettingsStore(storePath)))
            {
                Assert.That(registry.Register(brick), Is.True);
                Assert.That(registry.Find(brick.Id).Status, Is.EqualTo(BRICK_STATUS.WAITING_FOR_DEPENDENCY));
                registry.Register(new TestGod());
                Assert.That(registry.Find(brick.Id).Status, Is.EqualTo(BRICK_STATUS.RUNNING));
                registry.Unregister(BrickHost.GodId);
                Assert.That(registry.Find(brick.Id).Status, Is.EqualTo(BRICK_STATUS.WAITING_FOR_DEPENDENCY));
                registry.Register(new TestGod());
                Assert.That(registry.Find(brick.Id).Status, Is.EqualTo(BRICK_STATUS.RUNNING));
            }
            Assert.That(Directory.Exists(storePath), Is.False, "Informational registration must not create settings.");
            Assert.That(SceneState(), Is.EqualTo(beforeScenes));
            Assert.That(SceneObjects(), Is.EqualTo(beforeObjects));
        }

        /// <summary>Checks menu reachability, truthful scope, theme reuse, and preservation of existing scene and settings state.</summary>
        [Test]
        public void PrimaryMenuIsTruthfulAndReadOnly()
        {
            ObjectPoolingWindow existing = Resources.FindObjectsOfTypeAll<ObjectPoolingWindow>().FirstOrDefault();
            string[] beforeScenes = SceneState();
            ulong[] beforeObjects = SceneObjects();
            string settingsPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ProjectSettings", "GeurtsGameForge", ObjectPoolingBrick.PackageId + ".json"));
            byte[] beforeSettings = File.Exists(settingsPath) ? File.ReadAllBytes(settingsPath) : null;
            ObjectPoolingWindow window = null;
            try
            {
                ObjectPoolingWindow.Open();
                window = Resources.FindObjectsOfTypeAll<ObjectPoolingWindow>().Single();
                window.CreateGUI();
                VisualElement root = window.rootVisualElement;
                Assert.That(root.ClassListContains(ForgeEditorTheme.RootClass), Is.True);
                Assert.That(root.styleSheets.count, Is.GreaterThan(0));
                Assert.That(root.Q<ScrollView>("pooling-content"), Is.Not.Null);
                Assert.That(root.Q<Label>("pooling-status").text, Does.Contain("Authoring ready"));



                Assert.That(SceneState(), Is.EqualTo(beforeScenes));
                Assert.That(SceneObjects(), Is.EqualTo(beforeObjects));
                Assert.That(File.Exists(settingsPath) ? File.ReadAllBytes(settingsPath) : null, Is.EqualTo(beforeSettings));
            }
            finally
            {
                if (existing == null && window != null) window.Close();
            }
        }

        /// <summary>Checks that opening the runtime tab in Edit Mode shows its status without scheduling polling.</summary>
        [Test]
        public void RuntimeTabShowsEditModeStatusWithoutPolling()
        {
            const string navigationKey = "Geurts.ObjectPooling.ActiveTab";
            string previousTab = SessionState.GetString(navigationKey, "");
            var window = ScriptableObject.CreateInstance<ObjectPoolingWindow>();
            try
            {
                SessionState.SetString(navigationKey, "Scenes and runtime");
                window.CreateGUI();

                var status = window.rootVisualElement.Q<Label>("pooling-live-counts");
                Assert.That(status, Is.Not.Null);
                Assert.That(status.text, Does.Contain("enter Play Mode"));
                var timer = typeof(ObjectPoolingWindow).GetField("_refresh", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(timer.GetValue(window), Is.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(window);
                if (string.IsNullOrEmpty(previousTab)) SessionState.EraseString(navigationKey);
                else SessionState.SetString(navigationKey, previousTab);
            }
        }

        /// <summary>Captures scene identities and dirty state around read-only owner operations.</summary>
        /// <returns>One comparison record for each current scene.</returns>
        private static string[] SceneState()
        {
            return Enumerable.Range(0, SceneManager.sceneCount).Select(index =>
            {
                Scene scene = SceneManager.GetSceneAt(index);
                return scene.handle + "|" + scene.path + "|" + scene.isLoaded + "|" + scene.isDirty + "|" + (scene == SceneManager.GetActiveScene());
            }).ToArray();
        }

        /// <summary>Captures existing scene object identities while excluding non-scene assets.</summary>
        /// <returns>Sorted entity IDs for scene-mutation assertions.</returns>
        private static ulong[] SceneObjects()
        {
            return Resources.FindObjectsOfTypeAll<GameObject>()
                .Where(item => item.scene.IsValid())
                .Select(item => EntityId.ToULong(item.GetEntityId())).OrderBy(id => id).ToArray();
        }

        /// <summary>Supplies the isolated prerequisite used to exercise the brick without starting God integrations.</summary>
        private sealed class TestGod : IBrick
        {
            public string Id => BrickHost.GodId;
            public string DisplayName => "Test God";
            public string Version => "0.20.0";
            public string[] Dependencies => Array.Empty<string>();
            /// <summary>Starts the isolated dependency stub without project integration.</summary>
            public void Start(BrickContext context) { }
            /// <summary>Stops the isolated dependency stub without side effects.</summary>
            public void Stop() { }
        }
    }
}

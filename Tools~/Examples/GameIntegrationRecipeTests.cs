// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Geurts.GameForge.ObjectPooling;
using Geurts.GameForge.ObjectPooling.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Geurts.GameForge.Examples.Tests
{
    /// <summary>Exercises actual prefab ownership, capacity, deferred return and stale generation protection.</summary>
    public sealed class PoolingIntegrationRecipeTests
    {
        /// <summary>Verifies reuse cannot revive a previous caller's lease.</summary>
        [Test] public void SpawnReturnAndReuseRetainExactLeaseOwnership()
        {
            string folder = "Assets/RecipePool_" + Guid.NewGuid().ToString("N"); AssetDatabase.CreateFolder("Assets", folder.Substring(7));
            var source = new GameObject("PFB_Recipe_Effect"); source.SetActive(false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(source, folder + "/PFB_Recipe_Effect.prefab"); UnityEngine.Object.DestroyImmediate(source);
            var definition = ObjectPoolAuthoring.Draft(); definition.Prefab = prefab; definition.Initial = 0; definition.Minimum = 0; definition.Maximum = 1;
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                using var service = new ObjectPoolingService(new ObjectPoolingSettings(), scene);
                var request = new ForgePoolSpawnRequest(scene, Vector3.zero, Quaternion.identity);
                var first = GamePooledSpawn.Spawn(service, definition, request); var old = first.Lease;
                Assert.That(first.TryGetInstance(out var firstObject), Is.True);
                Assert.Throws<InvalidOperationException>(() => GamePooledSpawn.Spawn(service, definition, request));
                first.Dispose(); first.Dispose(); Assert.That(first.TryGetInstance(out _), Is.False);
                service.Tick(1, 1, 1);
                using var next = GamePooledSpawn.Spawn(service, definition, request);
                Assert.That(next.TryGetInstance(out var nextObject), Is.True); Assert.That(nextObject, Is.SameAs(firstObject));
                Assert.That(next.Lease, Is.Not.EqualTo(old)); Assert.That(service.TryReturn(old).Success, Is.False);
                Assert.That(next.TryGetInstance(out _), Is.True);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); UnityEngine.Object.DestroyImmediate(definition); AssetDatabase.DeleteAsset(folder); }
        }
    }
}

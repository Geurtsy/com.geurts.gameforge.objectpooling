// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Reflection;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling.Tests
{
    /// <summary>Returned and disposed audio participants cannot be restarted through an old raw component reference.</summary>
    public sealed class ObjectPoolAudioOwnershipTests
    {
        /// <summary>Closes the interval between return cleanup and the next pool generation.</summary>
        /// <param name="dispose">Caller-supplied bool input selecting the dispose for this operation.</param>
        [TestCase(false)] [TestCase(true)]
        public void FinishedLeaseCannotRestartAudio(bool dispose)
        {
            var owner = new GameObject("Audio ownership fixture");
            var clip = AudioClip.Create("Silent ownership fixture", 441, 1, 44100, false);
            try
            {
                var source = owner.AddComponent<AudioSource>(); source.clip = clip;
                var adapter = owner.AddComponent<ObjectPoolAudioSourceCompatibility>();
                typeof(ObjectPoolAudioSourceCompatibility).GetField("_source", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(adapter, source);
                var lease = new ForgePoolLease(Guid.NewGuid(), 1, 0, 1);
                adapter.PoolPrepare(lease);
                if (dispose) adapter.PoolDispose(); else adapter.PoolReturning(lease, FORGE_POOL_RETURN_REASON.EXPLICIT);
                Assert.That(adapter.Play(lease), Is.False);
                Assert.That(adapter.Pause(lease), Is.False);
                Assert.That(adapter.Resume(lease), Is.False);
                Assert.That(adapter.GetCompletion(lease), Is.EqualTo(POOL_COMPLETION_STATE.FAILED));
                Assert.That(adapter.Play(default), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); UnityEngine.Object.DestroyImmediate(clip); }
        }

        /// <summary>Old cleanup notifications cannot invalidate the newly prepared generation.</summary>
        [Test] public void StaleReturnDoesNotInvalidateCurrentPreparation()
        {
            var owner = new GameObject("Audio generation fixture");
            try
            {
                var source = owner.AddComponent<AudioSource>(); var adapter = owner.AddComponent<ObjectPoolAudioSourceCompatibility>();
                typeof(ObjectPoolAudioSourceCompatibility).GetField("_source", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(adapter, source);
                var epoch = Guid.NewGuid(); var old = new ForgePoolLease(epoch, 1, 0, 1); var current = new ForgePoolLease(epoch, 1, 0, 2);
                adapter.PoolPrepare(old); adapter.PoolPrepare(current); adapter.PoolReturning(old, FORGE_POOL_RETURN_REASON.EXPLICIT);
                Assert.That(adapter.GetCompletion(current), Is.EqualTo(POOL_COMPLETION_STATE.WAITING_TO_START));
                Assert.That(adapter.GetCompletion(old), Is.EqualTo(POOL_COMPLETION_STATE.FAILED));
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); }
        }
    }
}

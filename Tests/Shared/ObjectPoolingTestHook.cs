// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling.Tests
{
    /// <summary>Test-only lifecycle participant for deterministic reentry, ordering and failure injection.</summary>
    public sealed class ObjectPoolingTestHook : ObjectPoolBehaviour, IPoolCompletionSource
    {
        public static Action<ObjectPoolingTestHook> Initializing, Preparing, Spawning, Returning, Disposing, Enabling, Awakening;
        public POOL_COMPLETION_STATE State;
        public bool Initialized;
        public ForgePoolLease Captured => Lease;
        private void Awake() { Awakening?.Invoke(this); }
        private void OnEnable() { Enabling?.Invoke(this); }
        /// <summary>Records explicit initialization before first Awake.</summary>
        public override void PoolInitialize() { Initialized = true; Initializing?.Invoke(this); }
        /// <summary>Captures the lease before invoking the test callback.</summary>
        public override void PoolPrepare(ForgePoolLease lease) { base.PoolPrepare(lease); Preparing?.Invoke(this); }
        /// <summary>Invokes the test activation callback.</summary>
        public override void PoolSpawned(ForgePoolLease lease) { Spawning?.Invoke(this); }
        /// <summary>Invokes reverse-cleanup fault injection.</summary>
        public override void PoolReturning(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason) { Returning?.Invoke(this); }
        /// <summary>Invokes final-disposal fault injection.</summary>
        public override void PoolDispose() { Disposing?.Invoke(this); }
        /// <summary>Returns the explicit test participant state.</summary>
        public POOL_COMPLETION_STATE GetCompletion(ForgePoolLease lease) => lease.Equals(Lease) ? State : POOL_COMPLETION_STATE.FAILED;
        /// <summary>Clears all test callbacks between fixtures.</summary>
        public static void Clear() { Initializing = Preparing = Spawning = Returning = Disposing = Enabling = Awakening = null; }
    }
}

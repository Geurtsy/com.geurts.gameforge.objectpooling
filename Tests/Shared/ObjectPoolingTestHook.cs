// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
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
        /// <summary>Invokes the configured first-activation callback so tests can observe initialization order.</summary>
        private void Awake() { Awakening?.Invoke(this); }
        /// <summary>Invokes the configured activation callback for each enable cycle.</summary>
        private void OnEnable() { Enabling?.Invoke(this); }
        /// <summary>Records explicit initialization before first Awake.</summary>
        public override void PoolInitialize() { Initialized = true; Initializing?.Invoke(this); }
        /// <summary>Captures the lease before invoking the test callback.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        public override void PoolPrepare(ForgePoolLease lease) { base.PoolPrepare(lease); Preparing?.Invoke(this); }
        /// <summary>Invokes the test activation callback.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        public override void PoolSpawned(ForgePoolLease lease) { Spawning?.Invoke(this); }
        /// <summary>Invokes reverse-cleanup fault injection.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <param name="reason">Actionable explanation returned to the caller when the requested capability cannot proceed.</param>
        public override void PoolReturning(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason) { Returning?.Invoke(this); }
        /// <summary>Invokes final-disposal fault injection.</summary>
        public override void PoolDispose() { Disposing?.Invoke(this); }
        /// <summary>Returns the explicit test participant state.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>The POOL_COMPLETION_STATE result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public POOL_COMPLETION_STATE GetCompletion(ForgePoolLease lease) => lease.Equals(Lease) ? State : POOL_COMPLETION_STATE.FAILED;
        /// <summary>Clears all test callbacks between fixtures.</summary>
        public static void Clear() { Initializing = Preparing = Spawning = Returning = Disposing = Enabling = Awakening = null; }
    }
}

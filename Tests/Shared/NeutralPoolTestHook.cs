// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling.Tests
{
    /// <summary>Exercises God-only participant contracts without implementing Pooling's legacy interfaces.</summary>
    public sealed class NeutralPoolTestHook : MonoBehaviour, IForgePoolLifecycle, IForgePoolCompletionSource
    {
        public FORGE_POOL_COMPLETION_STATE State = FORGE_POOL_COMPLETION_STATE.RUNNING;
        [System.NonSerialized] public ForgePoolLease Lease;
        public int Prepared, Spawned, Returned;
        /// <summary>Initialises without game or audio resources.</summary>
        public void PoolInitialize() { }
        /// <summary>Captures the current generation.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        public void PoolPrepare(ForgePoolLease lease) { Lease = lease; Prepared++; }
        /// <summary>Counts exact activation notifications.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        public void PoolSpawned(ForgePoolLease lease) { if (Lease.Equals(lease)) Spawned++; }
        /// <summary>Counts exact cleanup notifications.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <param name="reason">Actionable explanation returned to the caller when the requested capability cannot proceed.</param>
        public void PoolReturning(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason) { if (Lease.Equals(lease)) Returned++; }
        /// <summary>Retires all captured permissions.</summary>
        public void PoolDispose() { Lease = default; }
        /// <summary>Returns failure for a stale generation, otherwise the fixture's observed state.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>The FORGE_POOL_COMPLETION_STATE result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public FORGE_POOL_COMPLETION_STATE GetCompletion(ForgePoolLease lease) => Lease.Equals(lease) ? State : FORGE_POOL_COMPLETION_STATE.FAILED;
    }
}

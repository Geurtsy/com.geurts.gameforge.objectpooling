// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling.Tests
{
    /// <summary>Exercises God-only participant contracts without implementing Pooling's legacy interfaces.</summary>
    public sealed class NeutralPoolTestHook : MonoBehaviour, IForgePoolLifecycle, IForgePoolCompletionSource
    {
        public FORGE_POOL_COMPLETION_STATE State = FORGE_POOL_COMPLETION_STATE.RUNNING;
        public ForgePoolLease Lease;
        public int Prepared, Spawned, Returned;
        /// <summary>Initialises without game or audio resources.</summary>
        public void PoolInitialize() { }
        /// <summary>Captures the current generation.</summary>
        public void PoolPrepare(ForgePoolLease lease) { Lease = lease; Prepared++; }
        /// <summary>Counts exact activation notifications.</summary>
        public void PoolSpawned(ForgePoolLease lease) { if (Lease.Equals(lease)) Spawned++; }
        /// <summary>Counts exact cleanup notifications.</summary>
        public void PoolReturning(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason) { if (Lease.Equals(lease)) Returned++; }
        /// <summary>Retires all captured permissions.</summary>
        public void PoolDispose() { Lease = default; }
        /// <summary>Returns failure for a stale generation, otherwise the fixture's observed state.</summary>
        public FORGE_POOL_COMPLETION_STATE GetCompletion(ForgePoolLease lease) => Lease.Equals(lease) ? State : FORGE_POOL_COMPLETION_STATE.FAILED;
    }
}

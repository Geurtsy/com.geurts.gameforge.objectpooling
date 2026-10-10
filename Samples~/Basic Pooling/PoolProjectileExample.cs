// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling.Samples
{
    /// <summary>Assign game-owned shot data from the spawn initializer before activation.</summary>
    public sealed class PoolProjectileExample : ObjectPoolBehaviour
    {
        private Vector3 _direction;
        private GameObject _owner;
        /// <summary>Assigns game data without inferring network ownership.</summary>
        /// <param name="direction">Caller-supplied Vector3 input selecting the direction for this operation.</param>
        /// <param name="owner">Caller-supplied GameObject input selecting the owner for this operation.</param>
        public void InitializeShot(Vector3 direction, GameObject owner) { _direction = direction; _owner = owner; }
        /// <summary>Clears prior-use state before the caller's initializer.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        public override void PoolPrepare(ForgePoolLease lease) { base.PoolPrepare(lease); _direction = Vector3.zero; _owner = null; }
        /// <summary>Releases game-owned references.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <param name="reason">Actionable explanation returned to the caller when the requested capability cannot proceed.</param>
        public override void PoolReturning(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason) { _owner = null; _direction = Vector3.zero; }
        /// <summary>Returns the original captured generation instead of this component's potentially newer lease.</summary>
        /// <param name="captured">Caller-supplied ForgePoolLease input selecting the captured for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgePoolResult DelayedReturn(ForgePoolLease captured) => ObjectPoolingRuntime.TryReturn(captured);
    }
}

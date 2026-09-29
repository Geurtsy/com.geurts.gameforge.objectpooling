// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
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
        public void InitializeShot(Vector3 direction, GameObject owner) { _direction = direction; _owner = owner; }
        /// <summary>Clears prior-use state before the caller's initializer.</summary>
        public override void PoolPrepare(ForgePoolLease lease) { base.PoolPrepare(lease); _direction = Vector3.zero; _owner = null; }
        /// <summary>Releases game-owned references.</summary>
        public override void PoolReturning(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason) { _owner = null; _direction = Vector3.zero; }
        /// <summary>Returns the original captured generation instead of this component's potentially newer lease.</summary>
        public static ForgePoolResult DelayedReturn(ForgePoolLease captured) => ObjectPoolingRuntime.TryReturn(captured);
    }
}

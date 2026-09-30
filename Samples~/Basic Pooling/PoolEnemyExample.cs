// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Geurts.GameForge.ObjectPooling.Samples
{
    /// <summary>Game-owned health and target reset; pooling never infers arbitrary gameplay fields.</summary>
    public sealed class PoolEnemyExample : ObjectPoolBehaviour, IPoolOwnerChanged
    {
        [SerializeField, MinValue(1), Tooltip("Example game-owned health restored before every activation.")]
        private int _maximumHealth = 100;
        public int Health { get; private set; }
        public Transform Target { get; set; }
        /// <summary>Restores initial health and clears the previous target.</summary>
        public override void PoolPrepare(ForgePoolLease lease) { base.PoolPrepare(lease); Health = _maximumHealth; Target = null; }
        /// <summary>Releases target references before reuse.</summary>
        public override void PoolReturning(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason) { Target = null; }
        /// <summary>Clears scene-bound targets after logical ownership changes.</summary>
        public void PoolOwnerChanged(ForgePoolLease lease, Scene newOwner) { Target = null; }
    }
}

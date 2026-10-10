// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling.Samples
{
    /// <summary>Spawns a definition configured to wait for selected particles and audio participants together.</summary>
    public sealed class PoolEffectExample : MonoBehaviour
    {
        [SerializeField, Required, Tooltip("Enable Return On Completion, select particle roots and an owned audio participant, and leave First Completion off.")]
        private ObjectPoolObject _effect;
        /// <summary>Spawns the configured effect and returns the actual capacity/initialization result.</summary>
        /// <param name="position">Caller-supplied Vector3 input selecting the position for this operation.</param>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult Play(Vector3 position, out ForgePoolLease lease)
        { var request = new ForgePoolSpawnRequest(gameObject.scene, position, Quaternion.identity); return ObjectPoolingRuntime.TrySpawn(_effect, request, out lease); }
    }
}

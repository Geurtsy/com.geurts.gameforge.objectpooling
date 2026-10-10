// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Geurts.GameForge.ObjectPooling
{
    public enum POOL_COMPLETION_STATE { WAITING_TO_START, RUNNING, PAUSED, COMPLETED, FAILED }
    /// <summary>Cached pool-aware hooks. Initialise must not depend on Unity Awake having run.</summary>
    public interface IPoolLifecycle : IForgePoolLifecycle { }
    /// <summary>Audio or custom completion is explicit and generation-aware; paused/unstarted is never complete.</summary>
    public interface IPoolCompletionSource
    {
        /// <summary>Reads the selected lease's observed completion state on the main thread.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>The POOL_COMPLETION_STATE result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        POOL_COMPLETION_STATE GetCompletion(ForgePoolLease lease);
    }
    /// <summary>Game code clears scene-owned references after persistent ownership changes.</summary>
    public interface IPoolOwnerChanged
    {
        /// <summary>Notifies transfer or owner unload; an invalid scene means the previous owner has gone.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <param name="newOwner">Caller-supplied Scene input selecting the new owner for this operation.</param>
        void PoolOwnerChanged(ForgePoolLease lease, Scene newOwner);
    }
    /// <summary>Optional convenience base with no-op hooks; gameplay state remains game-owned.</summary>
    public abstract class ObjectPoolBehaviour : MonoBehaviour, IPoolLifecycle
    {
        protected ForgePoolLease Lease { get; private set; }
        /// <summary>Initialises explicitly before first Awake when necessary.</summary>
        public virtual void PoolInitialize() { }
        /// <summary>Captures the generation for this use.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        public virtual void PoolPrepare(ForgePoolLease lease) { Lease = lease; }
        /// <summary>Receives activation notification.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        public virtual void PoolSpawned(ForgePoolLease lease) { }
        /// <summary>Releases per-use resources.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <param name="reason">Actionable explanation returned to the caller when the requested capability cannot proceed.</param>
        public virtual void PoolReturning(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason) { }
        /// <summary>Releases permanent clone resources.</summary>
        public virtual void PoolDispose() { }
    }
}

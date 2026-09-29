// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Geurts.GameForge.ObjectPooling
{
    public enum POOL_COMPLETION_STATE { WAITING_TO_START, RUNNING, PAUSED, COMPLETED, FAILED }
    /// <summary>Cached pool-aware hooks. Initialise must not depend on Unity Awake having run.</summary>
    public interface IPoolLifecycle
    {
        /// <summary>Initialises once while the clone is inactive.</summary>
        void PoolInitialize();
        /// <summary>Resets game state before activation for this captured lease.</summary>
        void PoolPrepare(ForgePoolLease lease);
        /// <summary>Notifies a successfully activated lease.</summary>
        void PoolSpawned(ForgePoolLease lease);
        /// <summary>Cleans up even partially prepared state, in reverse hook order.</summary>
        void PoolReturning(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason);
        /// <summary>Releases instance resources once before final destruction.</summary>
        void PoolDispose();
    }
    /// <summary>Audio or custom completion is explicit and generation-aware; paused/unstarted is never complete.</summary>
    public interface IPoolCompletionSource
    {
        /// <summary>Reads the selected lease's observed completion state on the main thread.</summary>
        POOL_COMPLETION_STATE GetCompletion(ForgePoolLease lease);
    }
    /// <summary>Game code clears scene-owned references after persistent ownership changes.</summary>
    public interface IPoolOwnerChanged
    {
        /// <summary>Notifies transfer or owner unload; an invalid scene means the previous owner has gone.</summary>
        void PoolOwnerChanged(ForgePoolLease lease, Scene newOwner);
    }
    /// <summary>Optional convenience base with no-op hooks; gameplay state remains game-owned.</summary>
    public abstract class ObjectPoolBehaviour : MonoBehaviour, IPoolLifecycle
    {
        protected ForgePoolLease Lease { get; private set; }
        /// <summary>Initialises explicitly before first Awake when necessary.</summary>
        public virtual void PoolInitialize() { }
        /// <summary>Captures the generation for this use.</summary>
        public virtual void PoolPrepare(ForgePoolLease lease) { Lease = lease; }
        /// <summary>Receives activation notification.</summary>
        public virtual void PoolSpawned(ForgePoolLease lease) { }
        /// <summary>Releases per-use resources.</summary>
        public virtual void PoolReturning(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason) { }
        /// <summary>Releases permanent clone resources.</summary>
        public virtual void PoolDispose() { }
    }
}

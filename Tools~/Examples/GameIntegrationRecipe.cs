// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Geurts.GameForge.ObjectPooling;
using UnityEngine;
namespace Geurts.GameForge.Examples
{
    /// <summary>Owns one immutable spawn lease without destroying the pool's object or replacing the bootstrap service.</summary>
    public sealed class GamePooledSpawn : IDisposable
    {
        private ObjectPoolingService _service;
        /// <summary>The captured generation remains authoritative even when the underlying GameObject is reused.</summary>
        public ForgePoolLease Lease { get; }
        /// <summary>Retains the admitting service and the exact generation-bound lease for cleanup.</summary>
        /// <param name="service">The bootstrap-owned service that admitted the spawn.</param>
        /// <param name="lease">The immutable lease returned by the service.</param>
        private GamePooledSpawn(ObjectPoolingService service, ForgePoolLease lease) { this._service = service; Lease = lease; }
        /// <summary>Spawns an authored definition for the explicit gameplay scene and transfers cleanup to the caller.</summary>
        /// <param name="service">Existing bootstrap-owned pooling service.</param>
        /// <param name="definition">Validated pool definition whose prefab is inactive.</param>
        /// <param name="request">Scene ownership, position, rotation and optional pre-activation initializer.</param>
        /// <returns>The owned lease. Capacity/preparation failures are reported before ownership is transferred.</returns>
        public static GamePooledSpawn Spawn(ObjectPoolingService service, ObjectPoolObject definition, ForgePoolSpawnRequest request)
        {
            if (service == null) throw new InvalidOperationException("Enable and prepare Object Pooling before spawning.");
            var result = service.TrySpawn(definition, request, out var lease);
            if (!result.Success) throw new InvalidOperationException(result.Message);
            return new GamePooledSpawn(service, lease);
        }
        /// <summary>Returns a live instance only while this exact lease remains active.</summary>
        /// <param name="instance">Borrowed instance; never retain it across return or destroy it directly.</param>
        /// <returns>False after explicit return, completion, scene unload or service shutdown.</returns>
        public bool TryGetInstance(out GameObject instance)
        {
            instance = null; return _service != null && _service.TryGetInstance(Lease, out instance).Success;
        }
        /// <summary>Returns exactly the captured lease once; physical reuse follows the service's scheduler boundary.</summary>
        public void Dispose() { var owned = _service; _service = null; owned?.TryReturn(Lease); }
    }
}

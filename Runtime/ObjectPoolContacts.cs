// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using UnityEngine;
using UnityEngine.Pool;

namespace Geurts.GameForge.ObjectPooling
{
    /// <summary>Binds supported 2D and 3D prefab contacts to the current slot lease and its return policy.</summary>
    internal static class ObjectPoolContacts
    {
        /// <summary>Installs one selected relay per collider or attached-body GameObject while the clone is inactive.</summary>
        /// <param name="service">The pool service that handles approved contact returns.</param>
        /// <param name="slot">The clone and snapshotted contact policy.</param>
        internal static void Bind(ObjectPoolingService service, PoolSlot slot)
        {
            var definition = slot.Pool.Definition;
            if (definition.Collision2D || definition.Trigger2D)
            {
                using var locationLease = HashSetPool<GameObject>.Get(out var locations);
                using (ListPool<Collider2D>.Get(out var colliders))
                {
                    slot.Instance.GetComponentsInChildren(true, colliders);
                    foreach (var collider in colliders)
                    {
                        locations.Add(collider.gameObject);
                        var body = collider.attachedRigidbody;
                        if (body) locations.Add(body.gameObject);
                    }
                }

                foreach (var location in locations)
                {
                    var relay = location.AddComponent<ObjectPoolCollisionRelay2D>();
                    relay.Service = service;
                    relay.Slot = slot;
                }
            }

            if (definition.Collision3D || definition.Trigger3D)
            {
                using var locationLease = HashSetPool<GameObject>.Get(out var locations);
                using (ListPool<Collider>.Get(out var colliders))
                {
                    slot.Instance.GetComponentsInChildren(true, colliders);
                    foreach (var collider in colliders)
                    {
                        locations.Add(collider.gameObject);
                        var body = collider.attachedRigidbody;
                        if (body) locations.Add(body.gameObject);
                    }
                }

                foreach (var location in locations)
                {
                    var relay = location.AddComponent<ObjectPoolCollisionRelay3D>();
                    relay.Service = service;
                    relay.Slot = slot;
                }
            }
        }
        /// <summary>Requests return of an active lease when its layer, impact, hierarchy and tag filters allow the contact.</summary>
        /// <param name="service">The service owning the lease.</param>
        /// <param name="slot">The slot reported by the relay.</param>
        /// <param name="other">The object that touched the clone.</param>
        /// <param name="speed">The impact speed, or zero for a trigger.</param>
        /// <param name="reason">The specific collision or trigger return reason.</param>
        internal static void Contact(ObjectPoolingService service, PoolSlot slot, GameObject other, float speed, FORGE_POOL_RETURN_REASON reason)
        {
            if (slot == null || slot.State != POOL_STATE.ACTIVE || !other || !slot.Instance) return;
            var definition = slot.Pool.Definition;
            if ((definition.AllowedLayers.value & (1 << other.layer)) == 0 || speed < definition.MinimumImpact) return;
            if (other.transform.IsChildOf(slot.Instance.transform)) return;
            if (slot.Request.IgnoreOwner && other.transform.IsChildOf(slot.Request.IgnoreOwner.transform)) return;
            if (!string.IsNullOrEmpty(definition.RequiredTag) && other.tag != definition.RequiredTag) return;
            // No Physics.IgnoreCollision pairs are created, so nothing can leak into the next generation.
            service.TryReturn(slot.Lease, reason);
        }
    }

    /// <summary>Clone-only relay for selected 2D rules. Contacts only request deferred return.</summary>
    public sealed class ObjectPoolCollisionRelay2D : MonoBehaviour
    {
        internal ObjectPoolingService Service;
        internal PoolSlot Slot;
        /// <summary>Forwards a 2D collision when the lease policy selects it.</summary>
        /// <param name="value">The Unity collision and relative velocity.</param>
        private void OnCollisionEnter2D(Collision2D value) { if (Slot.Pool.Definition.Collision2D) ObjectPoolContacts.Contact(Service, Slot, value.gameObject, value.relativeVelocity.magnitude, FORGE_POOL_RETURN_REASON.COLLISION_2D); }
        /// <summary>Forwards 2D trigger entry when the lease policy selects it.</summary>
        /// <param name="value">The collider that entered the trigger.</param>
        private void OnTriggerEnter2D(Collider2D value) { if (Slot.Pool.Definition.Trigger2D) ObjectPoolContacts.Contact(Service, Slot, value.gameObject, 0, FORGE_POOL_RETURN_REASON.TRIGGER_2D); }
    }

    /// <summary>Clone-only relay for selected 3D rules. Contacts only request deferred return.</summary>
    public sealed class ObjectPoolCollisionRelay3D : MonoBehaviour
    {
        internal ObjectPoolingService Service;
        internal PoolSlot Slot;
        /// <summary>Forwards a 3D collision when the lease policy selects it.</summary>
        /// <param name="value">The Unity collision and relative velocity.</param>
        private void OnCollisionEnter(Collision value) { if (Slot.Pool.Definition.Collision3D) ObjectPoolContacts.Contact(Service, Slot, value.gameObject, value.relativeVelocity.magnitude, FORGE_POOL_RETURN_REASON.COLLISION_3D); }
        /// <summary>Forwards 3D trigger entry when the lease policy selects it.</summary>
        /// <param name="value">The collider that entered the trigger.</param>
        private void OnTriggerEnter(Collider value) { if (Slot.Pool.Definition.Trigger3D) ObjectPoolContacts.Contact(Service, Slot, value.gameObject, 0, FORGE_POOL_RETURN_REASON.TRIGGER_3D); }
    }
}

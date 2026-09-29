// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections.Generic;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling
{
    internal static class ObjectPoolContacts
    {
        internal static void Bind(ObjectPoolingService service, PoolSlot slot)
        {
            var definition = slot.Pool.Definition;
            if (definition.Collision2D || definition.Trigger2D)
            {
                var locations = new HashSet<GameObject>();
                foreach (var collider in slot.Instance.GetComponentsInChildren<Collider2D>(true)) { locations.Add(collider.gameObject); if (collider.attachedRigidbody) locations.Add(collider.attachedRigidbody.gameObject); }
                foreach (var location in locations) { var relay = location.AddComponent<ObjectPoolCollisionRelay2D>(); relay.Service = service; relay.Slot = slot; }
            }
            if (definition.Collision3D || definition.Trigger3D)
            {
                var locations = new HashSet<GameObject>();
                foreach (var collider in slot.Instance.GetComponentsInChildren<Collider>(true)) { locations.Add(collider.gameObject); if (collider.attachedRigidbody) locations.Add(collider.attachedRigidbody.gameObject); }
                foreach (var location in locations) { var relay = location.AddComponent<ObjectPoolCollisionRelay3D>(); relay.Service = service; relay.Slot = slot; }
            }
        }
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
        private void OnCollisionEnter2D(Collision2D value) { if (Slot.Pool.Definition.Collision2D) ObjectPoolContacts.Contact(Service, Slot, value.gameObject, value.relativeVelocity.magnitude, FORGE_POOL_RETURN_REASON.COLLISION_2D); }
        private void OnTriggerEnter2D(Collider2D value) { if (Slot.Pool.Definition.Trigger2D) ObjectPoolContacts.Contact(Service, Slot, value.gameObject, 0, FORGE_POOL_RETURN_REASON.TRIGGER_2D); }
    }

    /// <summary>Clone-only relay for selected 3D rules. Contacts only request deferred return.</summary>
    public sealed class ObjectPoolCollisionRelay3D : MonoBehaviour
    {
        internal ObjectPoolingService Service;
        internal PoolSlot Slot;
        private void OnCollisionEnter(Collision value) { if (Slot.Pool.Definition.Collision3D) ObjectPoolContacts.Contact(Service, Slot, value.gameObject, value.relativeVelocity.magnitude, FORGE_POOL_RETURN_REASON.COLLISION_3D); }
        private void OnTriggerEnter(Collider value) { if (Slot.Pool.Definition.Trigger3D) ObjectPoolContacts.Contact(Service, Slot, value.gameObject, 0, FORGE_POOL_RETURN_REASON.TRIGGER_3D); }
    }
}

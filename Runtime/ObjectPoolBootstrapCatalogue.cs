// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Geurts.GameForge.ObjectPooling
{
    /// <summary>Connects one startup catalogue to the retained bootstrap through a serialized asset reference.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Geurts Game Forge/Object Pooling/Bootstrap Catalogue")]
    public sealed class ObjectPoolBootstrapCatalogue : MonoBehaviour
    {
        [SerializeField, Required, Tooltip("Startup catalogue for this retained bootstrap. Assign a project Object Pool Catalogue asset.")]
        private ObjectPoolCatalogue _catalogue;

        /// <summary>The authored catalogue consumed when God starts the pooling brick.</summary>
        public ObjectPoolCatalogue Catalogue => _catalogue;

        /// <summary>Sets the authored startup catalogue before the next service lifetime.</summary>
        /// <param name="catalogue">The project-owned catalogue to bind.</param>
        public void Configure(ObjectPoolCatalogue catalogue) =>
            _catalogue = catalogue ? catalogue : throw new ArgumentNullException(nameof(catalogue));

        /// <summary>Finds the sole authored binding in the supplied loaded bootstrap scene.</summary>
        /// <param name="scene">The exact retained bootstrap to inspect.</param>
        /// <returns>The authored binding or null when the project has no typed binding.</returns>
        public static ObjectPoolBootstrapCatalogue Find(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            var roots = new List<GameObject>(scene.rootCount + 1);
            var bindings = new List<ObjectPoolBootstrapCatalogue>();
            ObjectPoolBootstrapCatalogue found = null;
            scene.GetRootGameObjects(roots);
            foreach (var root in roots)
            {
                root.GetComponentsInChildren(true, bindings);
                foreach (var binding in bindings)
                {
                    if (found) throw new InvalidOperationException("Keep exactly one Object Pooling Bootstrap Catalogue in SCN_BigBang.");
                    found = binding;
                }
            }
            return found;
        }

        /// <summary>Requires a complete authored binding without substituting an older lookup.</summary>
        /// <returns>The supplied catalogue asset.</returns>
        public ObjectPoolCatalogue RequireCatalogue() => _catalogue ? _catalogue :
            throw new InvalidOperationException("Assign an Object Pool Catalogue to the Bootstrap Catalogue in SCN_BigBang.");
    }
}

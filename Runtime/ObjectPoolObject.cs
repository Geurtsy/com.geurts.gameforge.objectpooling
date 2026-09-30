// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling
{
    public enum POOL_LIFETIME { SCENE_LOCAL, PERSISTENT }
    public enum POOL_PREPARATION { OWNER_ACTIVATION, FIRST_USE, EXPLICIT }
    public enum POOL_PRESET { GENERAL, PROJECTILE_2D, PROJECTILE_3D, ONE_SHOT_EFFECT }

    /// <summary>Project-owned prefab policy. The service snapshots it once for each pool lifetime.</summary>
    public sealed class ObjectPoolObject : ScriptableObject
    {
        [BoxGroup("Identity"), LabelWidth(210), ReadOnly, Tooltip("Stable identity assigned only by explicit creation, duplicate or repair actions.")]
        public string Identifier;
        [BoxGroup("Identity"), LabelWidth(210), Tooltip("Readable name used in inspection and authoring.")]
        public string DisplayName = "New Pool";
        [BoxGroup("Identity"), LabelWidth(210), TextArea, Tooltip("Describe the intended reuse and custom reset responsibilities.")]
        public string Description;
        [BoxGroup("Prefab"), LabelWidth(80), Required, AssetsOnly, Tooltip("Prefab asset hierarchy to clone. Live scene objects are rejected.")]
        public GameObject Prefab;
        [BoxGroup("Capacity"), LabelWidth(210), MinValue(0), Tooltip("Healthy total preparation target, including active objects.")]
        public int Initial = 10;
        [BoxGroup("Capacity"), LabelWidth(210), MinValue(0), Tooltip("Minimum healthy total retained by shrinking; not a minimum idle count.")]
        public int Minimum = 10;
        [BoxGroup("Capacity"), LabelWidth(210), MinValue(1), Tooltip("Hard cap including pending returns and deferred destruction.")]
        public int Maximum = 100;
        [BoxGroup("Preparation"), LabelWidth(110), Tooltip("Select the trigger for initial stock. Lazy spawn remains available in every mode.")]
        public POOL_PREPARATION Preparation = POOL_PREPARATION.OWNER_ACTIVATION;
        [BoxGroup("Preparation"), LabelWidth(210), Tooltip("Spread initial creation over the shared frame budget.")]
        public bool SpreadPreparation = true;
        [BoxGroup("Preparation"), LabelWidth(210), Tooltip("Scene readiness must await this definition; unavailable pooling fails readiness.")]
        public bool BlockReadiness;
        [BoxGroup("Scene Lifetime"), LabelWidth(110), Tooltip("Scene-local scopes have separate capacities; persistent stock is shared.")]
        public POOL_LIFETIME Lifetime;
        [BoxGroup("Scene Lifetime"), LabelWidth(210), Tooltip("Persistent pools only: active clones live in the persistent scene from first activation.")]
        public bool KeepActiveAcrossScenes;
        [BoxGroup("Shrinking"), LabelWidth(210), Tooltip("Retire only inactive surplus old enough to satisfy Idle Seconds.")]
        public bool Shrink = true;
        [BoxGroup("Shrinking"), LabelWidth(210), MinValue(0), Tooltip("Each instance's minimum idle age in unscaled seconds before shrinking.")]
        public float IdleSeconds = 30;
        [BoxGroup("Automatic Return"), LabelWidth(210), BoxGroup("Automatic Return/Lifetime"), Tooltip("Enable automatic return after successful activation.")]
        public bool ReturnAfterLifetime;
        [BoxGroup("Automatic Return/Lifetime"), LabelWidth(210), MinValue(0), Tooltip("Zero returns at the first safe scheduler boundary.")]
        public float LifetimeSeconds = 5;
        [BoxGroup("Automatic Return/Lifetime"), LabelWidth(210), Tooltip("Use real elapsed time even when gameplay time is paused.")]
        public bool UnscaledLifetime;
        [BoxGroup("Automatic Return/Completion"), LabelWidth(210), Tooltip("Monitor selected particles and completion participants. An empty selection is invalid.")]
        public bool ReturnOnCompletion;
        [BoxGroup("Automatic Return/Completion"), LabelWidth(210), Tooltip("Return on the first completed participant instead of waiting for all selected participants.")]
        public bool FirstCompletion;
        [BoxGroup("Automatic Return/Completion"), LabelWidth(210), Tooltip("Prefab particle roots; overlapping selected subtrees are rejected.")]
        public ParticleSystem[] Particles = Array.Empty<ParticleSystem>();
        [BoxGroup("Automatic Return/Completion"), LabelWidth(210), Tooltip("Prefab behaviours implementing IPoolCompletionSource or God IForgePoolCompletionSource; their order is retained.")]
        public MonoBehaviour[] CompletionSources = Array.Empty<MonoBehaviour>();
        [BoxGroup("Automatic Return/Completion"), LabelWidth(210), MinValue(0), Tooltip("Warn once per lease after this unscaled waiting-to-start interval; never infer completion.")]
        public float CompletionGraceSeconds = 10;
        [BoxGroup("Automatic Return/Contacts"), LabelWidth(210), Tooltip("Return for a matching 2D collision enter event.")]
        public bool Collision2D;
        [BoxGroup("Automatic Return/Contacts"), LabelWidth(210), Tooltip("Return for a matching 3D collision enter event.")]
        public bool Collision3D;
        [BoxGroup("Automatic Return/Contacts"), LabelWidth(210), Tooltip("Return for a matching 2D trigger enter event.")]
        public bool Trigger2D;
        [BoxGroup("Automatic Return/Contacts"), LabelWidth(210), Tooltip("Return for a matching 3D trigger enter event.")]
        public bool Trigger3D;
        [BoxGroup("Automatic Return/Contacts"), LabelWidth(210), Tooltip("Explicit contact layers; Nothing accepts no contacts.")]
        public LayerMask AllowedLayers;
        [BoxGroup("Automatic Return/Contacts"), LabelWidth(210), Tooltip("Optional exact tag. Empty accepts any tag on an allowed layer.")]
        public string RequiredTag = "";
        [BoxGroup("Automatic Return/Contacts"), LabelWidth(210), MinValue(0), Tooltip("Minimum relative speed for collisions. Must be zero when triggers are selected.")]
        public float MinimumImpact;
        [BoxGroup("Reset Profile"), LabelWidth(210), Tooltip("Clear dynamic 2D/3D motion without changing body type, damping, constraints or gravity.")]
        public bool ResetMotion = true;
        [BoxGroup("Reset Profile"), LabelWidth(210), Tooltip("Clear trail geometry before reuse.")]
        public bool ClearTrails = true;
        [BoxGroup("Reset Profile"), LabelWidth(210), Tooltip("Stop and clear selected particle roots on return and before reuse.")]
        public bool ClearParticles = true;
        [BoxGroup("Reset Profile"), LabelWidth(210), Tooltip("Explicitly selected prefab child transforms whose authored local pose is restored.")]
        public Transform[] ResetTransforms = Array.Empty<Transform>();
        [BoxGroup("Reset Profile"), LabelWidth(210), Tooltip("Explicitly selected prefab children whose authored active state is restored.")]
        public GameObject[] ResetActiveStates = Array.Empty<GameObject>();
        [BoxGroup("Advanced"), LabelWidth(210), HideDuplicateReferenceBox, Tooltip("Optional hook order prefix; remaining hooks follow stable hierarchy/component order.")]
        public MonoBehaviour[] OrderedHooks = Array.Empty<MonoBehaviour>();
        [BoxGroup("Advanced"), LabelWidth(210), Tooltip("Require an external lifetime controller on every reservation; automatic rules request its permission.")]
        public bool ExternalLifetime;

        /// <summary>Returns the first actionable validation error without changing authored data.</summary>
        public string Validate()
        {
            if (string.IsNullOrWhiteSpace(Identifier)) return "Assign a stable identifier using Create or Repair Identifier.";
            if (!Prefab || Prefab.scene.IsValid()) return "Select a prefab asset, not a live scene object.";
            if (Maximum < 1 || Minimum < 0 || Initial < Minimum || Maximum < Initial) return "Capacity must satisfy 0 <= minimum <= initial <= maximum, with maximum >= 1.";
            if (!Finite(IdleSeconds) || !Finite(LifetimeSeconds) || !Finite(CompletionGraceSeconds) || !Finite(MinimumImpact)) return "Timing and impact values must be finite and nonnegative.";
            if (!Enum.IsDefined(typeof(POOL_LIFETIME), Lifetime) || !Enum.IsDefined(typeof(POOL_PREPARATION), Preparation)) return "Select a supported lifetime and preparation mode.";
            if (KeepActiveAcrossScenes && Lifetime != POOL_LIFETIME.PERSISTENT) return "Keep Active Across Scenes requires a persistent pool.";
            if (MinimumImpact > 0 && (Trigger2D || Trigger3D)) return "Triggers do not supply impact speed; set Minimum Impact to zero or disable triggers.";
            if (Particles == null || CompletionSources == null || ResetTransforms == null || ResetActiveStates == null || OrderedHooks == null) return "Binding lists must not be null.";
            if (ReturnOnCompletion && Particles.Length + CompletionSources.Length == 0) return "Completion return requires at least one selected participant.";
            var selected = new HashSet<UnityEngine.Object>();
            foreach (var particle in Particles)
            {
                if (!Belongs(particle) || !selected.Add(particle)) return "Particle bindings must be unique components on the prefab.";
                foreach (var other in Particles) if (other && other != particle && particle.transform.IsChildOf(other.transform)) return "Particle selections overlap; select only the outer particle root.";
            }
            selected.Clear();
            foreach (var source in CompletionSources) if (!Belongs(source) || !(source is IPoolCompletionSource || source is IForgePoolCompletionSource) || !selected.Add(source)) return "Completion sources must be unique prefab behaviours implementing IPoolCompletionSource or IForgePoolCompletionSource.";
            foreach (var hook in OrderedHooks) if (!Belongs(hook) || !(hook is IForgePoolLifecycle)) return "Ordered hooks must implement IForgePoolLifecycle on the selected prefab.";
            foreach (var child in ResetTransforms) if (!Belongs(child) || child == Prefab.transform) return "Select child transforms, excluding the prefab root.";
            foreach (var child in ResetActiveStates) if (!child || !Belongs(child.transform) || child == Prefab) return "Select child active states, excluding the prefab root.";
            if ((Collision2D || Trigger2D) && Prefab.GetComponentsInChildren<Collider2D>(true).Length == 0) return "2D contact rules require an authored Collider2D.";
            if ((Collision3D || Trigger3D) && Prefab.GetComponentsInChildren<Collider>(true).Length == 0) return "3D contact rules require an authored Collider.";
            return "";
        }

        private bool Belongs(Component component) => component && (component.transform == Prefab.transform || component.transform.IsChildOf(Prefab.transform));
        internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0;
    }
}

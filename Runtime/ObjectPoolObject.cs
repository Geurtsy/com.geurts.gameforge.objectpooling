// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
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

    /// <summary>Immutable rule failure context. Validate retains its existing message-only contract.</summary>
    public sealed class ObjectPoolDefinitionIssue
    {
        public string Section { get; }
        public string Field { get; }
        public string Message { get; }
        /// <summary>Captures the authoring location and message for a definition rule failure.</summary>
        /// <param name="section">The inspector section containing the field.</param>
        /// <param name="field">The affected field label.</param>
        /// <param name="message">The problem and guidance to correct it.</param>
        public ObjectPoolDefinitionIssue(string section, string field, string message) { Section = section; Field = field; Message = message; }
    }
    /// <summary>Project-owned prefab policy. The service snapshots it once for each pool lifetime.</summary>
    public sealed class ObjectPoolObject : ScriptableObject
    {
        [ForgeSection("Identity"), BoxGroup("Identity/Values", false), LabelWidth(210), ReadOnly, Tooltip("Stable identity assigned only by explicit creation, duplicate or repair actions.")]
        public string Identifier;
        [ForgeSection("Identity"), BoxGroup("Identity/Values", false), LabelWidth(210), Tooltip("Readable name used in inspection and authoring.")]
        public string DisplayName = "New Pool";
        [ForgeSection("Identity"), BoxGroup("Identity/Values", false), LabelWidth(210), TextArea, Tooltip("Describe the intended reuse and custom reset responsibilities.")]
        public string Description;
        [ForgeSection("Prefab"), BoxGroup("Prefab/Values", false), LabelWidth(80), Required, AssetsOnly, Tooltip("Prefab asset hierarchy to clone. Live scene objects are rejected.")]
        public GameObject Prefab;
        [ForgeSection("Capacity"), BoxGroup("Capacity/Values", false), LabelWidth(210), MinValue(0), Tooltip("Healthy total preparation target, including active objects.")]
        public int Initial = 10;
        [ForgeSection("Capacity"), BoxGroup("Capacity/Values", false), LabelWidth(210), MinValue(0), Tooltip("Minimum healthy total retained by shrinking; not a minimum idle count.")]
        public int Minimum = 10;
        [ForgeSection("Capacity"), BoxGroup("Capacity/Values", false), LabelWidth(210), MinValue(1), Tooltip("Hard cap including pending returns and deferred destruction.")]
        public int Maximum = 100;
        [ForgeSection("Preparation"), BoxGroup("Preparation/Values", false), LabelWidth(110), Tooltip("Select the trigger for initial stock. Lazy spawn remains available in every mode.")]
        public POOL_PREPARATION Preparation = POOL_PREPARATION.OWNER_ACTIVATION;
        [ForgeSection("Preparation"), BoxGroup("Preparation/Values", false), LabelWidth(210), Tooltip("Spread initial creation over the shared frame budget.")]
        public bool SpreadPreparation = true;
        [ForgeSection("Preparation"), BoxGroup("Preparation/Values", false), LabelWidth(210), Tooltip("Scene readiness must await this definition; unavailable pooling fails readiness.")]
        public bool BlockReadiness;
        [ForgeSection("Scene Lifetime"), BoxGroup("Scene Lifetime/Values", false), LabelWidth(110), Tooltip("Scene-local scopes have separate capacities; persistent stock is shared.")]
        public POOL_LIFETIME Lifetime;
        [ForgeSection("Scene Lifetime"), BoxGroup("Scene Lifetime/Values", false), LabelWidth(210), Tooltip("Persistent pools only: active clones belong to the retained ordinary bootstrap scene from first activation.")]
        public bool KeepActiveAcrossScenes;
        [ForgeSection("Shrinking"), BoxGroup("Shrinking/Values", false), LabelWidth(210), Tooltip("Retire only inactive surplus old enough to satisfy Idle Seconds.")]
        public bool Shrink = true;
        [ForgeSection("Shrinking"), BoxGroup("Shrinking/Values", false), LabelWidth(210), MinValue(0), Tooltip("Each instance's minimum idle age in unscaled seconds before shrinking.")]
        public float IdleSeconds = 30;
        [ForgeSection("Automatic Return"), BoxGroup("Automatic Return/Values", false), LabelWidth(210), ForgeSection("Automatic Return/Lifetime"), BoxGroup("Automatic Return/Lifetime/Values", false), Tooltip("Enable automatic return after successful activation.")]
        public bool ReturnAfterLifetime;
        [ForgeSection("Automatic Return/Lifetime"), BoxGroup("Automatic Return/Lifetime/Values", false), LabelWidth(210), MinValue(0), Tooltip("Zero returns at the first safe scheduler boundary.")]
        public float LifetimeSeconds = 5;
        [ForgeSection("Automatic Return/Lifetime"), BoxGroup("Automatic Return/Lifetime/Values", false), LabelWidth(210), Tooltip("Use real elapsed time even when gameplay time is paused.")]
        public bool UnscaledLifetime;
        [ForgeSection("Automatic Return/Completion"), BoxGroup("Automatic Return/Completion/Values", false), LabelWidth(210), Tooltip("Monitor selected particles and completion participants. An empty selection is invalid.")]
        public bool ReturnOnCompletion;
        [ForgeSection("Automatic Return/Completion"), BoxGroup("Automatic Return/Completion/Values", false), LabelWidth(210), Tooltip("Return on the first completed participant instead of waiting for all selected participants.")]
        public bool FirstCompletion;
        [ForgeSection("Automatic Return/Completion"), BoxGroup("Automatic Return/Completion/Values", false), LabelWidth(210), Tooltip("Prefab particle roots; overlapping selected subtrees are rejected.")]
        public ParticleSystem[] Particles = Array.Empty<ParticleSystem>();
        [ForgeSection("Automatic Return/Completion"), BoxGroup("Automatic Return/Completion/Values", false), LabelWidth(210), Tooltip("Prefab behaviours implementing IPoolCompletionSource or God IForgePoolCompletionSource; their order is retained.")]
        public MonoBehaviour[] CompletionSources = Array.Empty<MonoBehaviour>();
        [ForgeSection("Automatic Return/Completion"), BoxGroup("Automatic Return/Completion/Values", false), LabelWidth(210), MinValue(0), Tooltip("Warn once per lease after this unscaled waiting-to-start interval; never infer completion.")]
        public float CompletionGraceSeconds = 10;
        [ForgeSection("Automatic Return/Contacts"), BoxGroup("Automatic Return/Contacts/Values", false), LabelWidth(210), Tooltip("Return for a matching 2D collision enter event.")]
        public bool Collision2D;
        [ForgeSection("Automatic Return/Contacts"), BoxGroup("Automatic Return/Contacts/Values", false), LabelWidth(210), Tooltip("Return for a matching 3D collision enter event.")]
        public bool Collision3D;
        [ForgeSection("Automatic Return/Contacts"), BoxGroup("Automatic Return/Contacts/Values", false), LabelWidth(210), Tooltip("Return for a matching 2D trigger enter event.")]
        public bool Trigger2D;
        [ForgeSection("Automatic Return/Contacts"), BoxGroup("Automatic Return/Contacts/Values", false), LabelWidth(210), Tooltip("Return for a matching 3D trigger enter event.")]
        public bool Trigger3D;
        [ForgeSection("Automatic Return/Contacts"), BoxGroup("Automatic Return/Contacts/Values", false), LabelWidth(210), Tooltip("Explicit contact layers; Nothing accepts no contacts.")]
        public LayerMask AllowedLayers;
        [ForgeSection("Automatic Return/Contacts"), BoxGroup("Automatic Return/Contacts/Values", false), LabelWidth(210), Tooltip("Optional exact tag. Empty accepts any tag on an allowed layer.")]
        public string RequiredTag = "";
        [ForgeSection("Automatic Return/Contacts"), BoxGroup("Automatic Return/Contacts/Values", false), LabelWidth(210), MinValue(0), Tooltip("Minimum relative speed for collisions. Must be zero when triggers are selected.")]
        public float MinimumImpact;
        [ForgeSection("Reset Profile"), BoxGroup("Reset Profile/Values", false), LabelWidth(210), Tooltip("Clear dynamic 2D/3D motion without changing body type, damping, constraints or gravity.")]
        public bool ResetMotion = true;
        [ForgeSection("Reset Profile"), BoxGroup("Reset Profile/Values", false), LabelWidth(210), Tooltip("Clear trail geometry before reuse.")]
        public bool ClearTrails = true;
        [ForgeSection("Reset Profile"), BoxGroup("Reset Profile/Values", false), LabelWidth(210), Tooltip("Stop and clear selected particle roots on return and before reuse.")]
        public bool ClearParticles = true;
        [ForgeSection("Reset Profile"), BoxGroup("Reset Profile/Values", false), LabelWidth(210), Tooltip("Explicitly selected prefab child transforms whose authored local pose is restored.")]
        public Transform[] ResetTransforms = Array.Empty<Transform>();
        [ForgeSection("Reset Profile"), BoxGroup("Reset Profile/Values", false), LabelWidth(210), Tooltip("Explicitly selected prefab children whose authored active state is restored.")]
        public GameObject[] ResetActiveStates = Array.Empty<GameObject>();
        [ForgeSection("Advanced"), BoxGroup("Advanced/Values", false), LabelWidth(210), HideDuplicateReferenceBox, Tooltip("Optional hook order prefix; remaining hooks follow stable hierarchy/component order.")]
        public MonoBehaviour[] OrderedHooks = Array.Empty<MonoBehaviour>();
        [ForgeSection("Advanced"), BoxGroup("Advanced/Values", false), LabelWidth(210), Tooltip("Require an external lifetime controller on every reservation; automatic rules request its permission.")]
        public bool ExternalLifetime;

        /// <summary>Returns the first actionable shared rule error, preserving the existing runtime contract and fail-fast cost.</summary>
        /// <returns>An actionable invalid-input reason, or an empty string/null for supported values as defined by this owner.</returns>
        public string Validate() => ValidateRules(null);

        /// <summary>Runs all applicable shared rules for cached authoring, without changing data or logging.</summary>
        /// <returns>The IReadOnlyList&lt;ObjectPoolDefinitionIssue&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IReadOnlyList<ObjectPoolDefinitionIssue> ValidateIssues()
        {
            var issues = new List<ObjectPoolDefinitionIssue>(); ValidateRules(issues); return issues.AsReadOnly();
        }
        /// <summary>Records one authoring issue when collecting details or requests an early exit in first-failure mode.</summary>
        /// <param name="issues">The requested issue sink, or null for first-failure validation.</param>
        /// <param name="section">The inspector section containing the issue.</param>
        /// <param name="field">The affected field label.</param>
        /// <param name="message">The explanation of the rule failure.</param>
        /// <returns>True when the caller should return the first failure.</returns>
        private static bool Issue(List<ObjectPoolDefinitionIssue> issues, string section, string field, string message)
        {
            if (issues == null) return true;
            issues.Add(new ObjectPoolDefinitionIssue(section, field, message)); return false;
        }
        /// <summary>Validates the authored prefab, capacities, ownership, completion and reset bindings.</summary>
        /// <param name="issues">The issue collector, or null to stop after the first failure.</param>
        /// <returns>The first failure in early-exit mode, otherwise an empty string.</returns>
        private string ValidateRules(List<ObjectPoolDefinitionIssue> issues)
        {
            const string identity = "Assign a stable identifier using Create or Repair Identifier.";
            if (string.IsNullOrWhiteSpace(Identifier) && Issue(issues, "Identity", "Identifier", identity)) return identity;
            const string prefab = "Select a prefab asset, not a live scene object.";
            if ((!Prefab || Prefab.scene.IsValid()) && Issue(issues, "Prefab", "Prefab", prefab)) return prefab;
            const string capacity = "Capacity must satisfy 0 <= minimum <= initial <= maximum, with maximum >= 1.";
            if ((Maximum < 1 || Minimum < 0 || Initial < Minimum || Maximum < Initial) && Issue(issues, "Capacity", "Initial / Minimum / Maximum", capacity)) return capacity;
            const string timing = "Timing and impact values must be finite and nonnegative.";
            if (!Finite(IdleSeconds) && Issue(issues, "Shrinking", "Idle Seconds", timing)) return timing;
            if (!Finite(LifetimeSeconds) && Issue(issues, "Automatic Return/Lifetime", "Lifetime Seconds", timing)) return timing;
            if (!Finite(CompletionGraceSeconds) && Issue(issues, "Automatic Return/Completion", "Completion Grace Seconds", timing)) return timing;
            if (!Finite(MinimumImpact) && Issue(issues, "Automatic Return/Contacts", "Minimum Impact", timing)) return timing;
            const string mode = "Select a supported lifetime and preparation mode.";
            if (!Enum.IsDefined(typeof(POOL_LIFETIME), Lifetime) && Issue(issues, "Scene Lifetime", "Lifetime", mode)) return mode;
            if (!Enum.IsDefined(typeof(POOL_PREPARATION), Preparation) && Issue(issues, "Preparation", "Preparation", mode)) return mode;
            const string persistent = "Keep Active Across Scenes requires a persistent pool.";
            if (KeepActiveAcrossScenes && Lifetime != POOL_LIFETIME.PERSISTENT && Issue(issues, "Scene Lifetime", "Keep Active Across Scenes", persistent)) return persistent;
            const string impact = "Triggers do not supply impact speed; set Minimum Impact to zero or disable triggers.";
            if (MinimumImpact > 0 && (Trigger2D || Trigger3D) && Issue(issues, "Automatic Return/Contacts", "Minimum Impact", impact)) return impact;
            const string bindings = "Binding lists must not be null.";
            if ((Particles == null || CompletionSources == null) && Issue(issues, "Automatic Return/Completion", "Particles / Completion Sources", bindings)) return bindings;
            if ((ResetTransforms == null || ResetActiveStates == null) && Issue(issues, "Reset Profile", "Reset Transforms / Reset Active States", bindings)) return bindings;
            if (OrderedHooks == null && Issue(issues, "Advanced", "Ordered Hooks", bindings)) return bindings;
            const string completion = "Completion return requires at least one selected participant.";
            if (ReturnOnCompletion && Particles != null && CompletionSources != null && Particles.Length + CompletionSources.Length == 0 && Issue(issues, "Automatic Return/Completion", "Particles / Completion Sources", completion)) return completion;
            var selected = new HashSet<UnityEngine.Object>();
            if (Prefab && Particles != null) foreach (var particle in Particles)
            {
                const string particleBinding = "Particle bindings must be unique components on the prefab.";
                if ((!Belongs(particle) || !selected.Add(particle)) && Issue(issues, "Automatic Return/Completion", "Particles", particleBinding)) return particleBinding;
                const string overlap = "Particle selections overlap; select only the outer particle root.";
                if (particle) foreach (var other in Particles) if (other && other != particle && particle.transform.IsChildOf(other.transform) && Issue(issues, "Automatic Return/Completion", "Particles", overlap)) return overlap;
            }
            selected.Clear();
            const string sourceBinding = "Completion sources must be unique prefab behaviours implementing IPoolCompletionSource or IForgePoolCompletionSource.";
            if (Prefab && CompletionSources != null) foreach (var source in CompletionSources) if ((!Belongs(source) || !(source is IPoolCompletionSource || source is IForgePoolCompletionSource) || !selected.Add(source)) && Issue(issues, "Automatic Return/Completion", "Completion Sources", sourceBinding)) return sourceBinding;
            const string hooks = "Ordered hooks must implement IForgePoolLifecycle on the selected prefab.";
            if (Prefab && OrderedHooks != null) foreach (var hook in OrderedHooks) if ((!Belongs(hook) || !(hook is IForgePoolLifecycle)) && Issue(issues, "Advanced", "Ordered Hooks", hooks)) return hooks;
            const string transforms = "Select child transforms, excluding the prefab root.";
            if (Prefab && ResetTransforms != null) foreach (var child in ResetTransforms) if ((!Belongs(child) || child == Prefab.transform) && Issue(issues, "Reset Profile", "Reset Transforms", transforms)) return transforms;
            const string states = "Select child active states, excluding the prefab root.";
            if (Prefab && ResetActiveStates != null) foreach (var child in ResetActiveStates) if ((!child || !Belongs(child.transform) || child == Prefab) && Issue(issues, "Reset Profile", "Reset Active States", states)) return states;
            const string contact2D = "2D contact rules require an authored Collider2D.";
            if (Prefab && (Collision2D || Trigger2D) && Prefab.GetComponentsInChildren<Collider2D>(true).Length == 0 && Issue(issues, "Automatic Return/Contacts", "Collision 2D / Trigger 2D", contact2D)) return contact2D;
            const string contact3D = "3D contact rules require an authored Collider.";
            if (Prefab && (Collision3D || Trigger3D) && Prefab.GetComponentsInChildren<Collider>(true).Length == 0 && Issue(issues, "Automatic Return/Contacts", "Collision 3D / Trigger 3D", contact3D)) return contact3D;
            return "";
        }
        /// <summary>Checks whether an authored component belongs to the selected prefab hierarchy.</summary>
        /// <param name="component">The component reference from the definition.</param>
        /// <returns>Whether the component is on the prefab root or within its descendants.</returns>
        private bool Belongs(Component component) => component && (component.transform == Prefab.transform || component.transform.IsChildOf(Prefab.transform));
        /// <summary>Validates a nonnegative numeric setting such as a duration or minimum impact.</summary>
        /// <param name="value">The numeric value to validate.</param>
        /// <returns>Whether the number is finite and nonnegative.</returns>
        internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0;
    }
}

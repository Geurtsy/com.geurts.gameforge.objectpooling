// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using UnityEngine;
using UnityEngine.Pool;

namespace Geurts.GameForge.ObjectPooling
{
    internal enum POOL_STATE { CREATING, INACTIVE, PREPARING, ACTIVE, DEFERRED, RETURN_PENDING, RETURNING, DESTROY_PENDING, DESTROYED }

    /// <summary>Owns one stable slot index and the state of its current clone and lease generation.</summary>
    internal sealed class PoolSlot
    {
        internal int Index, Boundary, ActivationFrame;
        internal ulong Generation;
        private POOL_STATE _state = POOL_STATE.DESTROYED;

        /// <summary>Tracks active, inactive and healthy stock before a transition can invoke lifecycle callbacks.</summary>
        internal POOL_STATE State
        {
            get => _state;
            set
            {
                if (_state == POOL_STATE.ACTIVE) Pool.ActiveSlots--;
                else if (_state == POOL_STATE.INACTIVE) Pool.InactiveSlots--;
                if (value == POOL_STATE.ACTIVE) Pool.ActiveSlots++;
                else if (value == POOL_STATE.INACTIVE) Pool.InactiveSlots++;
                bool wasHealthy = _state < POOL_STATE.DESTROY_PENDING;
                bool isHealthy = value < POOL_STATE.DESTROY_PENDING;
                if (isHealthy != wasHealthy) Pool.HealthySlots += isHealthy ? 1 : -1;
                _state = value;
            }
        }

        internal PoolRecord Pool;
        internal GameObject Instance;
        internal ObjectPoolBindings Bindings;
        internal ForgePoolLease Lease;
        internal ForgePoolSpawnRequest Request;
        internal FORGE_POOL_RETURN_REASON Reason;
        internal double IdleSince, Deadline, ActivatedAt;
        internal bool Cleaning, Cleaned, Disposed, WarningSent, DestructionReported, WasReuse;
    }

    /// <summary>Clone-only tracking; external deactivation does not mean return.</summary>
    [DisallowMultipleComponent]
    public sealed class ObjectPoolTracker : MonoBehaviour
    {
        internal ObjectPoolingService Service;
        internal PoolSlot Slot;
        /// <summary>Notifies the pool once and drops the tracker references when Unity destroys this clone.</summary>
        private void OnDestroy() { if (Service != null) Service.NotifyDestroyed(Slot); Service = null; Slot = null; }
    }

    /// <summary>Caches prefab-to-clone bindings and per-lease reset and completion state for one clone.</summary>
    internal sealed class ObjectPoolBindings
    {
        internal readonly IForgePoolLifecycle[] Hooks;
        internal readonly IPoolOwnerChanged[] OwnerHooks;
        internal readonly MonoBehaviour[] Completion;
        internal readonly ParticleSystem[] Particles;
        private readonly ParticleSystem[] _allSelectedParticles;
        private readonly bool[] _particleStarted;
        private readonly Rigidbody[] _bodies;
        private readonly Rigidbody2D[] _bodies2D;
        private readonly TrailRenderer[] _trails;
        private readonly Transform[] _transforms;
        private readonly Vector3[] _positions, _scales;
        private readonly Quaternion[] _rotations;
        private readonly GameObject[] _activeObjects;
        private readonly bool[] _activeStates;

        /// <summary>Maps authored component references to their clone and captures the template reset state.</summary>
        /// <param name="definition">The pool's snapshotted prefab policy.</param>
        /// <param name="clone">The inactive instance with the prefab's component structure.</param>
        internal ObjectPoolBindings(ObjectPoolObject definition, GameObject clone)
        {
            // Match prefab references by hierarchy and component order before invoking any hooks.
            var mapping = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
            Transform[] originals = definition.Prefab.GetComponentsInChildren<Transform>(true);
            Transform[] copies = clone.GetComponentsInChildren<Transform>(true);
            if (originals.Length != copies.Length) throw new InvalidOperationException("Prefab hierarchy changed during creation.");
            if (originals.Length == 1)
            {
                // A single pair of arrays is cheaper than borrowing and returning two lists.
                mapping.Add(originals[0].gameObject, copies[0].gameObject);
                MapComponents(originals[0].GetComponents<Component>(), copies[0].GetComponents<Component>(), mapping);
            }
            else
            {
                using var sourceLease = ListPool<Component>.Get(out var source);
                using var targetLease = ListPool<Component>.Get(out var target);
                for (int i = 0; i < originals.Length; i++)
                {
                    mapping.Add(originals[i].gameObject, copies[i].gameObject);
                    originals[i].GetComponents(source);
                    copies[i].GetComponents(target);
                    MapComponents(source, target, mapping);
                }
            }
            var hooks = new List<IForgePoolLifecycle>();
            foreach (var authored in definition.OrderedHooks)
            { var hook = (IForgePoolLifecycle)mapping[authored]; if (!hooks.Contains(hook)) hooks.Add(hook); }
            var ownerHooks = new List<IPoolOwnerChanged>();
            foreach (var component in clone.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component is IForgePoolLifecycle hook && !hooks.Contains(hook)) hooks.Add(hook);
                if (component is IPoolOwnerChanged owner) ownerHooks.Add(owner);
            }
            Hooks = hooks.ToArray(); OwnerHooks = ownerHooks.ToArray();
            Completion = new MonoBehaviour[definition.CompletionSources.Length];
            for (int i = 0; i < Completion.Length; i++) Completion[i] = (MonoBehaviour)mapping[definition.CompletionSources[i]];
            Particles = new ParticleSystem[definition.Particles.Length];
            _particleStarted = new bool[Particles.Length];
            var selectedParticles = new List<ParticleSystem>();
            for (int i = 0; i < Particles.Length; i++)
            {
                Particles[i] = (ParticleSystem)mapping[definition.Particles[i]];
                foreach (var particle in Particles[i].GetComponentsInChildren<ParticleSystem>(true))
                {
                    selectedParticles.Add(particle);
                    var main = particle.main;
                    if (main.stopAction == ParticleSystemStopAction.Destroy || main.stopAction == ParticleSystemStopAction.Disable) main.stopAction = ParticleSystemStopAction.None;
                }
            }
            _allSelectedParticles = selectedParticles.ToArray();
            _bodies = clone.GetComponentsInChildren<Rigidbody>(true);
            _bodies2D = clone.GetComponentsInChildren<Rigidbody2D>(true);
            _trails = clone.GetComponentsInChildren<TrailRenderer>(true);
            _transforms = new Transform[definition.ResetTransforms.Length];
            _positions = new Vector3[_transforms.Length]; _scales = new Vector3[_transforms.Length]; _rotations = new Quaternion[_transforms.Length];
            for (int i = 0; i < _transforms.Length; i++) { _transforms[i] = (Transform)mapping[definition.ResetTransforms[i]]; _positions[i] = _transforms[i].localPosition; _rotations[i] = _transforms[i].localRotation; _scales[i] = _transforms[i].localScale; }
            _activeObjects = new GameObject[definition.ResetActiveStates.Length]; _activeStates = new bool[_activeObjects.Length];
            for (int i = 0; i < _activeObjects.Length; i++) { _activeObjects[i] = (GameObject)mapping[definition.ResetActiveStates[i]]; _activeStates[i] = _activeObjects[i].activeSelf; }
        }

        /// <summary>Pairs components in their native order after verifying compatible bindings.</summary>
        /// <param name="source">Authored prefab components on one object.</param>
        /// <param name="target">Corresponding components on the clone.</param>
        /// <param name="mapping">Binding map populated with each verified component pair.</param>
        private static void MapComponents(IReadOnlyList<Component> source, IReadOnlyList<Component> target,
            Dictionary<UnityEngine.Object, UnityEngine.Object> mapping)
        {
            if (source.Count != target.Count) throw new InvalidOperationException("Prefab component structure changed.");
            for (int index = 0; index < source.Count; index++)
            {
                var authored = source[index];
                var clone = target[index];
                if (!authored || !clone || authored.GetType() != clone.GetType()) throw new InvalidOperationException("Missing or mismatched prefab script.");
                mapping.Add(authored, clone);
            }
        }

        /// <summary>Clears selected effects and physics and restores authored transforms and child states before reuse.</summary>
        /// <param name="definition">The pool's snapshotted reset policy.</param>
        /// <param name="acquisition">Whether this reset prepares an inactive clone for a new lease.</param>
        internal void Reset(ObjectPoolObject definition, bool acquisition)
        {
            if (definition.ResetMotion)
            {
                foreach (var body in _bodies) { Require(body); if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; } }
                foreach (var body in _bodies2D) { Require(body); if (body.bodyType != RigidbodyType2D.Static) { body.linearVelocity = Vector2.zero; body.angularVelocity = 0; } }
            }
            if (definition.ClearTrails) foreach (var trail in _trails) { Require(trail); trail.Clear(); }
            if (definition.ClearParticles) foreach (var particle in Particles) { Require(particle); particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
            if (!acquisition) return;
            Array.Clear(_particleStarted, 0, _particleStarted.Length);
            for (int i = 0; i < _transforms.Length; i++) { Require(_transforms[i]); _transforms[i].localPosition = _positions[i]; _transforms[i].localRotation = _rotations[i]; _transforms[i].localScale = _scales[i]; }
            for (int i = 0; i < _activeObjects.Length; i++) { Require(_activeObjects[i]); _activeObjects[i].SetActive(_activeStates[i]); }
        }

        /// <summary>Starts the authored play-on-awake systems and records which selected roots have started.</summary>
        internal void StartParticles()
        {
            foreach (var particle in _allSelectedParticles) { Require(particle); if (particle.main.playOnAwake) particle.Play(false); }
            for (int i = 0; i < Particles.Length; i++) _particleStarted[i] = Particles[i].main.playOnAwake || Particles[i].isPlaying || Particles[i].isPaused;
        }

        /// <summary>Combines particle and lifecycle completion without treating unstarted or paused participants as complete.</summary>
        /// <param name="lease">The active generation passed to custom participants.</param>
        /// <param name="first">Whether any completed participant is sufficient instead of requiring all.</param>
        /// <returns>The combined state, with failure taking precedence.</returns>
        internal POOL_COMPLETION_STATE CompletionState(ForgePoolLease lease, bool first)
        {
            int completed = 0; bool waiting = false;
            for (int i = 0; i < Particles.Length; i++)
            {
                var particle = Particles[i];
                Require(particle);
                if (!_particleStarted[i] && (particle.isPlaying || particle.isPaused || particle.particleCount > 0))
                    _particleStarted[i] = true;
                if (!_particleStarted[i]) waiting = true;
                else if (!particle.isPaused && !particle.IsAlive(true)) completed++;
            }
            foreach (var source in Completion)
            {
                Require(source);
                var state = source is IForgePoolCompletionSource neutral
                    ? ConvertCompletion(neutral.GetCompletion(lease))
                    : ((IPoolCompletionSource)source).GetCompletion(lease);
                if (state == POOL_COMPLETION_STATE.FAILED) return state;
                if (state == POOL_COMPLETION_STATE.WAITING_TO_START) waiting = true;
                if (state == POOL_COMPLETION_STATE.COMPLETED) completed++;
            }
            if ((first && completed > 0) || completed == Particles.Length + Completion.Length) return POOL_COMPLETION_STATE.COMPLETED;
            return waiting ? POOL_COMPLETION_STATE.WAITING_TO_START : POOL_COMPLETION_STATE.RUNNING;
        }

        /// <summary>Rejects reuse when an expected Unity component has been destroyed.</summary>
        /// <param name="value">The required bound Unity object.</param>
        private static void Require(UnityEngine.Object value) { if (!value) throw new InvalidOperationException("A bound pool component was destroyed; this instance cannot safely be reused."); }
        /// <summary>Translates a shared completion result to the pool's internal state.</summary>
        /// <param name="state">The shared result supplied by a completion participant.</param>
        /// <returns>The internal completion state, treating unknown values as failure.</returns>
        private static POOL_COMPLETION_STATE ConvertCompletion(FORGE_POOL_COMPLETION_STATE state)
        {
            switch (state)
            {
                case FORGE_POOL_COMPLETION_STATE.WAITING_TO_START: return POOL_COMPLETION_STATE.WAITING_TO_START;
                case FORGE_POOL_COMPLETION_STATE.RUNNING: return POOL_COMPLETION_STATE.RUNNING;
                case FORGE_POOL_COMPLETION_STATE.PAUSED: return POOL_COMPLETION_STATE.PAUSED;
                case FORGE_POOL_COMPLETION_STATE.COMPLETED: return POOL_COMPLETION_STATE.COMPLETED;
                default: return POOL_COMPLETION_STATE.FAILED;
            }
        }
    }
}

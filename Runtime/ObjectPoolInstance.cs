// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling
{
    internal enum POOL_STATE { CREATING, INACTIVE, PREPARING, ACTIVE, DEFERRED, RETURN_PENDING, RETURNING, DESTROY_PENDING, DESTROYED }

    internal sealed class PoolSlot
    {
        internal int Index, Boundary, ActivationFrame;
        internal ulong Generation;
        internal POOL_STATE State;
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
        private void OnDestroy() { if (Service != null) Service.NotifyDestroyed(Slot); Service = null; Slot = null; }
    }

    // Binding resolution uses structural indices and component order, never names or runtime reflection.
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

        internal ObjectPoolBindings(ObjectPoolObject definition, GameObject clone)
        {
            var mapping = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
            Transform[] originals = definition.Prefab.GetComponentsInChildren<Transform>(true);
            Transform[] copies = clone.GetComponentsInChildren<Transform>(true);
            if (originals.Length != copies.Length) throw new InvalidOperationException("Prefab hierarchy changed during creation.");
            for (int i = 0; i < originals.Length; i++)
            {
                mapping.Add(originals[i].gameObject, copies[i].gameObject);
                Component[] source = originals[i].GetComponents<Component>();
                Component[] target = copies[i].GetComponents<Component>();
                if (source.Length != target.Length) throw new InvalidOperationException("Prefab component structure changed.");
                for (int j = 0; j < source.Length; j++)
                {
                    if (!source[j] || !target[j] || source[j].GetType() != target[j].GetType()) throw new InvalidOperationException("Missing or mismatched prefab script.");
                    mapping.Add(source[j], target[j]);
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

        internal void StartParticles()
        {
            foreach (var particle in _allSelectedParticles) { Require(particle); if (particle.main.playOnAwake) particle.Play(false); }
            for (int i = 0; i < Particles.Length; i++) _particleStarted[i] = Particles[i].main.playOnAwake || Particles[i].isPlaying || Particles[i].isPaused;
        }

        internal POOL_COMPLETION_STATE CompletionState(ForgePoolLease lease, bool first)
        {
            int completed = 0; bool waiting = false;
            for (int i = 0; i < Particles.Length; i++)
            {
                var particle = Particles[i];
                Require(particle);
                if (particle.isPlaying || particle.isPaused || particle.particleCount > 0) _particleStarted[i] = true;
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

        private static void Require(UnityEngine.Object value) { if (!value) throw new InvalidOperationException("A bound pool component was destroyed; this instance cannot safely be reused."); }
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

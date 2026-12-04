// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.ObjectPooling
{
    /// <summary>Owns one definition snapshot, clone ledger and counters for a single admission scope.</summary>
    internal sealed class PoolRecord
    {
        internal long Id;
        internal Scene Scene;
        internal ObjectPoolObject Definition;
        internal Transform Root;
        internal readonly List<PoolSlot> Slots = new List<PoolSlot>();
        internal readonly Stack<int> Free = new Stack<int>();
        internal readonly SortedSet<int> VacantSlots = new SortedSet<int>();
        internal TaskCompletionSource<ForgePoolResult> Preparation;
        internal bool Closed, InitialTriggered;
        internal int Owned, HealthySlots, ActiveSlots, InactiveSlots, Peak, Creations, Reuses, Shrunk, Unexpected, CapacityFailures;
        internal int OwnedSlotLimit;
        internal string LastFailure = "";
        internal FORGE_POOL_RETURN_REASON LastReason;
    }

    /// <summary>Main-thread prefab provider. One ledger owns reservations, reuse, deferred return and destruction.</summary>
    public sealed class ObjectPoolingService : IForgeObjectPooling, IDisposable
    {
        private readonly Guid _epoch = Guid.NewGuid();
        private readonly int _thread = Thread.CurrentThread.ManagedThreadId;
        private readonly Dictionary<string, ObjectPoolObject> _definitions = new Dictionary<string, ObjectPoolObject>(StringComparer.Ordinal);
        private readonly Dictionary<long, PoolRecord> _byId = new Dictionary<long, PoolRecord>();
        private readonly Dictionary<(string, SceneHandle), PoolRecord> _byScope = new Dictionary<(string, SceneHandle), PoolRecord>();
        private readonly List<PoolRecord> _pools = new List<PoolRecord>();
        private readonly HashSet<SceneHandle> _closedScenes = new HashSet<SceneHandle>();
        private readonly ObjectPoolingSettings _settings;
        private readonly GameObject _root;
        private readonly Transform _staging;
        private readonly bool _preview;
        private readonly Scene _previewScene;
        private long _nextPool;
        private int _poolNameWidth = 2;
        private int _cursor, _frame;
        private int _pendingPreparations, _closedPoolCount;
        private double _scaled, _unscaled, _nextShrink;
        private bool _stopped, _shrinking;
        public bool IsRunning => !_stopped;

        /// <summary>Creates an owned root in Play Mode, or an explicitly supplied isolated preview scene.</summary>
        /// <param name="settings">Validated scalar settings, copied for this lifetime.</param>
        /// <param name="previewScene">Only Editor preview owners supply a valid isolated scene.</param>
        public ObjectPoolingService(ObjectPoolingSettings settings, Scene previewScene = default)
        {
            if (settings == null || settings.Validate().Length != 0) throw new ArgumentException(settings?.Validate() ?? "Settings are required.");
            _settings = JsonUtility.FromJson<ObjectPoolingSettings>(JsonUtility.ToJson(settings));
            _preview = previewScene.IsValid(); _previewScene = previewScene;
            if (!_preview) { _frame = Time.frameCount; _scaled = Time.timeAsDouble; _unscaled = Time.unscaledTimeAsDouble; }
            if (!Application.isPlaying && !_preview) throw new InvalidOperationException("A runtime pool requires Play Mode or an explicit isolated preview scene.");
            if (_preview && !previewScene.isLoaded) throw new ArgumentException("An explicit preview scene must be loaded.", nameof(previewScene));
            ForgeLog.RegisterTopics("Object Pooling");
            _root = _preview ? new GameObject("CTRL_ObjectPooling_Preview") : ForgeBootstrap.CreateRuntimeHost("CTRL_ObjectPooling_Runtime");
            GameObject staging = null;
            try
            {
                if (_preview) SceneManager.MoveGameObjectToScene(_root, previewScene);
                staging = new GameObject("GRP_ObjectPooling_InactiveStaging"); staging.SetActive(false); staging.transform.SetParent(_root.transform, false); _staging = staging.transform;
                SceneManager.sceneUnloaded += SceneUnloaded;
            }
            catch
            {
                if (staging && !staging.transform.parent) DestroyOwned(staging);
                DestroyOwned(_root);
                throw;
            }
        }

        /// <summary>Registers an explicitly referenced asset, rejecting duplicate identities without rewriting either asset.</summary>
        /// <param name="definition">Caller-supplied ObjectPoolObject input selecting the definition for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult Register(ObjectPoolObject definition)
        {
            var guard = Guard(); if (!guard.Success) return guard;
            if (!definition) return Result(FORGE_POOL_RESULT.INVALID_DEFINITION, "Definition is missing.");
            if (string.IsNullOrWhiteSpace(definition.Identifier)) return Result(FORGE_POOL_RESULT.INVALID_DEFINITION, "Assign a stable identifier using Create or Repair Identifier.");
            if (_definitions.TryGetValue(definition.Identifier, out var existing)) return ReferenceEquals(existing, definition) ? default : Result(FORGE_POOL_RESULT.INVALID_DEFINITION, "Duplicate definition identifier; use explicit Repair Identifier.");
            string error = definition.Validate(); if (error.Length != 0) return Result(FORGE_POOL_RESULT.INVALID_DEFINITION, error);
            _definitions.Add(definition.Identifier, definition); return default;
        }

        /// <summary>Registers a directly referenced definition and spawns through the shared capability contract.</summary>
        /// <param name="definition">Caller-supplied ObjectPoolObject input selecting the definition for this operation.</param>
        /// <param name="request">Explicit selected inputs and arguments for this operation; no implicit project-wide scope is added.</param>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult TrySpawn(ObjectPoolObject definition, in ForgePoolSpawnRequest request, out ForgePoolLease lease)
        {
            lease = default; var result = Register(definition); return result.Success ? TrySpawn(definition.Identifier, request, out lease) : result;
        }

        /// <summary>Acquires, prepares and activates a single generation. Failure never falls back to unrestricted Instantiate.</summary>
        /// <param name="definitionId">Caller-supplied string input selecting the definition id for this operation.</param>
        /// <param name="request">Explicit selected inputs and arguments for this operation; no implicit project-wide scope is added.</param>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult TrySpawn(string definitionId, in ForgePoolSpawnRequest request, out ForgePoolLease lease)
        {
            var result = AcquireInactive(definitionId, request, out lease, out _);
            if (!result.Success) return result;
            result = CommitActivation(lease); if (!result.Success) lease = default; return result;
        }

        /// <summary>Reserves inactive stock before calling any user code; cancellation remains bound to the reservation.</summary>
        /// <param name="definitionId">Caller-supplied string input selecting the definition id for this operation.</param>
        /// <param name="request">Explicit selected inputs and arguments for this operation; no implicit project-wide scope is added.</param>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <param name="instance">Caller-supplied GameObject input selecting the instance for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult AcquireInactive(string definitionId, in ForgePoolSpawnRequest request, out ForgePoolLease lease, out GameObject instance)
        {
            lease = default; instance = null;
            var result = GetPool(definitionId, request.Owner, out var pool); if (!result.Success) return result;
            result = ValidateRequest(pool, request); if (!result.Success) return result;
            PoolSlot slot = null;
            while (pool.Free.Count > 0)
            {
                var candidate = pool.Slots[pool.Free.Pop()];
                if (candidate.State != POOL_STATE.INACTIVE) continue;
                if (!candidate.Instance) { NotifyDestroyed(candidate); continue; }
                if (candidate.Generation == ulong.MaxValue) { Retire(candidate); continue; }
                slot = candidate; slot.WasReuse = true; break;
            }
            if (slot == null) { result = Create(pool, out slot); if (!result.Success) return result; }
            slot.State = POOL_STATE.PREPARING; slot.Generation++;
            slot.Lease = new ForgePoolLease(_epoch, pool.Id, slot.Index, slot.Generation);
            slot.Request = request; slot.WarningSent = false; slot.Cleaned = false;
            try
            {
                Place(slot);
                slot.Bindings.Reset(pool.Definition, true);
                foreach (var hook in slot.Bindings.Hooks)
                {
                    hook.PoolPrepare(slot.Lease);
                    if (!Preparing(slot)) return SpawnInterrupted(slot);
                }
                request.Initialize?.Invoke(slot.Instance, slot.Lease);
                if (!Preparing(slot)) return SpawnInterrupted(slot);
                lease = slot.Lease; instance = slot.Instance;
                if (pool.Definition.Preparation == POOL_PREPARATION.FIRST_USE && !pool.InitialTriggered) Schedule(pool);
                return default;
            }
            catch (Exception error) { Fail(pool, error); Retire(slot); return Result(FORGE_POOL_RESULT.INITIALISATION_FAILED, error.Message); }
        }

        /// <summary>Commits a current reservation and only reports success if hooks leave its lease usable.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult CommitActivation(ForgePoolLease lease)
        {
            var result = Resolve(lease, out var slot); if (!result.Success) return result;
            if (slot.State != POOL_STATE.PREPARING) return Result(FORGE_POOL_RESULT.INVALID_LEASE);
            if (slot.Request.ReservationCancellation.IsCancellationRequested) { Retire(slot); return Result(FORGE_POOL_RESULT.CANCELLED); }
            result = ValidateRequest(slot.Pool, slot.Request); if (!result.Success) { Retire(slot); return result; }
            try
            {
                slot.State = POOL_STATE.ACTIVE; slot.ActivationFrame = _frame; slot.ActivatedAt = _unscaled;
                slot.Deadline = (slot.Pool.Definition.UnscaledLifetime ? _unscaled : _scaled) + slot.Pool.Definition.LifetimeSeconds;
                slot.Instance.SetActive(true);
                if (!Active(slot)) return SpawnInterrupted(slot);
                slot.Bindings.StartParticles();
                foreach (var hook in slot.Bindings.Hooks) { hook.PoolSpawned(lease); if (!Active(slot)) return SpawnInterrupted(slot); }
                // Record the peak only after callbacks leave this activation usable.
                if (slot.Pool.ActiveSlots > slot.Pool.Peak) slot.Pool.Peak = slot.Pool.ActiveSlots;
                if (slot.WasReuse) { slot.Pool.Reuses++; slot.WasReuse = false; }
                if (_settings.DetailedLogging && ForgeLog.CaptureAvailable) ForgeLog.Info("Activated pool lease: " + slot.Pool.Definition.DisplayName, FORGE_AUDIENCE.DEVELOPER, slot.Instance, "Object Pooling");
                return default;
            }
            catch (Exception error) { Fail(slot.Pool, error); Retire(slot); return Result(FORGE_POOL_RESULT.INITIALISATION_FAILED, error.Message); }
        }

        /// <summary>Retires a reservation and invalidates delayed commits.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult AbortReservation(ForgePoolLease lease)
        { var result = Resolve(lease, out var slot); if (!result.Success) return result; if (slot.State != POOL_STATE.PREPARING) return Result(FORGE_POOL_RESULT.INVALID_LEASE); slot.Reason = FORGE_POOL_RETURN_REASON.ADAPTER_ABORT; Retire(slot); return default; }

        /// <summary>Accepts the first return, invalidating gameplay access immediately and deferring physical reuse.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <param name="reason">Actionable explanation returned to the caller when the requested capability cannot proceed.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult TryReturn(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason = FORGE_POOL_RETURN_REASON.EXPLICIT)
        {
            var result = Resolve(lease, out var slot); if (!result.Success) return result;
            if (slot.State == POOL_STATE.RETURN_PENDING || slot.State == POOL_STATE.RETURNING || slot.State == POOL_STATE.DEFERRED) return Result(FORGE_POOL_RESULT.ALREADY_RETURNING);
            if (slot.State != POOL_STATE.ACTIVE && slot.State != POOL_STATE.PREPARING) return Result(FORGE_POOL_RESULT.STALE_LEASE);
            if (slot.Request.LifetimeController != null)
            {
                // Invalidate before callbacks so a controller cannot recursively enter itself.
                var previous = slot.State; slot.State = POOL_STATE.DEFERRED; slot.Reason = reason;
                try
                {
                    var decision = slot.Request.LifetimeController.RequestReturn(lease, reason);
                    if (_stopped || slot.State != POOL_STATE.DEFERRED) return Result(FORGE_POOL_RESULT.STALE_LEASE);
                    if (decision == FORGE_POOL_RETURN_DECISION.DENY) { slot.State = previous; return Result(FORGE_POOL_RESULT.RETURN_DENIED); }
                    if (decision == FORGE_POOL_RETURN_DECISION.DEFER) return Result(FORGE_POOL_RESULT.RETURN_DEFERRED);
                }
                catch (Exception error) { Fail(slot.Pool, error); Retire(slot); return Result(FORGE_POOL_RESULT.PREPARATION_FAILED, error.Message); }
            }
            QueueReturn(slot, reason); return default;
        }

        /// <summary>Completes an external owner's deferred return without consulting it again.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult CompleteDeferredReturn(ForgePoolLease lease)
        { var result = Resolve(lease, out var slot); if (!result.Success) return result; if (slot.State != POOL_STATE.DEFERRED) return Result(FORGE_POOL_RESULT.INVALID_LEASE); QueueReturn(slot, slot.Reason); return default; }

        /// <summary>Resolves active generation-bound access only.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <param name="instance">Caller-supplied GameObject input selecting the instance for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult TryGetInstance(ForgePoolLease lease, out GameObject instance)
        { instance = null; var result = Resolve(lease, out var slot); if (!result.Success) return result; if (slot.State != POOL_STATE.ACTIVE) return Result(FORGE_POOL_RESULT.STALE_LEASE); instance = slot.Instance; return default; }

        /// <summary>Shares one preparation producer per scope; cancelling one waiter leaves the producer intact.</summary>
        /// <param name="definitionId">Caller-supplied string input selecting the definition id for this operation.</param>
        /// <param name="owner">Caller-supplied Scene input selecting the owner for this operation.</param>
        /// <param name="cancellationToken">Caller-owned cancellation token; already completed changes retain their documented ownership.</param>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        public Task<ForgePoolResult> PrepareAsync(string definitionId, Scene owner, CancellationToken cancellationToken = default)
        {
            var result = GetPool(definitionId, owner, out var pool); if (!result.Success) return Task.FromResult(result);
            if (cancellationToken.IsCancellationRequested) return Task.FromResult(Result(FORGE_POOL_RESULT.CANCELLED));
            var task = Schedule(pool);
            return cancellationToken.CanBeCanceled ? Wait(task, cancellationToken) : task;
        }

        /// <summary>Invokes active scene-owned declarations, including their explicit missing-service failure.</summary>
        /// <param name="scene">Caller-supplied Scene input selecting the scene for this operation.</param>
        /// <param name="cancellationToken">Caller-owned cancellation token; already completed changes retain their documented ownership.</param>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        public async Task<ForgePoolResult> PrepareSceneAsync(Scene scene, CancellationToken cancellationToken = default)
        {
            var guard = Guard(); if (!guard.Success) return guard;
            if (!ValidScene(scene)) return Result(FORGE_POOL_RESULT.INVALID_OWNER_SCENE);
            foreach (var root in scene.GetRootGameObjects()) foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour is IForgePoolScenePreparation declaration && behaviour.isActiveAndEnabled && declaration.RequiresBlockingPreparation)
                { var result = await declaration.PreparePoolsAsync(cancellationToken); if (!result.Success) return result; }
            return default;
        }

        /// <summary>Waits for a shared preparation without letting this consumer cancel its producer.</summary>
        /// <param name="producer">The pool's shared preparation task.</param>
        /// <param name="token">The caller's cancellation token.</param>
        /// <returns>The producer result or a cancelled result for this waiter.</returns>
        private static async Task<ForgePoolResult> Wait(Task<ForgePoolResult> producer, CancellationToken token)
        {
            var cancel = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using (token.Register(() => cancel.TrySetResult(true)))
            { var winner = await Task.WhenAny(producer, cancel.Task); return winner == producer ? await producer : Result(FORGE_POOL_RESULT.CANCELLED); }
        }

        /// <summary>Reuses a scheduled preparation or creates one pending producer for the selected pool.</summary>
        /// <param name="pool">The scope that owns the producer.</param>
        /// <returns>The shared preparation result.</returns>
        private Task<ForgePoolResult> Schedule(PoolRecord pool)
        {
            pool.InitialTriggered = true;
            if (pool.Preparation != null) return pool.Preparation.Task;
            pool.Preparation = new TaskCompletionSource<ForgePoolResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pendingPreparations++;
            if (pool.HealthySlots >= pool.Definition.Initial) FinishPreparation(pool, default);
            else if (!pool.Definition.SpreadPreparation)
            {
                while (!_stopped && !pool.Closed && !pool.Preparation.Task.IsCompleted && pool.HealthySlots < pool.Definition.Initial)
                { var result = Create(pool, out var slot); if (!result.Success) { FinishPreparation(pool, result); break; } MakeFree(slot); }
                if (!_stopped && !pool.Closed) FinishPreparation(pool, default);
            }
            return pool.Preparation.Task;
        }

        /// <summary>Advances the owned scheduler once per engine frame. Preview/tests supply deterministic clocks.</summary>
        /// <param name="frame">Caller-supplied int input selecting the frame for this operation.</param>
        /// <param name="scaledTime">Caller-supplied double input selecting the scaled time for this operation.</param>
        /// <param name="unscaledTime">Caller-supplied double input selecting the unscaled time for this operation.</param>
        public void Tick(int frame, double scaledTime, double unscaledTime)
        {
            if (!Guard().Success || frame <= _frame) return;
            _frame = frame; _scaled = scaledTime; _unscaled = unscaledTime;
            int poolCount = _pools.Count;
            for (int p = 0; p < poolCount && !_stopped; p++)
            {
                var pool = _pools[p];
                if (!pool.Closed && !pool.Root) ClosePool(pool, "Pool root was destroyed.");
                // Destroy-pending slots still count as owned until their native destruction settles.
                if (pool.Owned == 0) continue;
                int slotCount = pool.Slots.Count;
                for (int i = 0; i < slotCount && !_stopped; i++)
                {
                    var slot = pool.Slots[i];
                    if (slot.State == POOL_STATE.DESTROYED)
                    {
                        // Callbacks may reclaim an index while this tick runs. Read the live limit within the original scan boundary.
                        if (i >= pool.OwnedSlotLimit) break;
                        continue;
                    }
                    if (!slot.Instance)
                    {
                        NotifyDestroyed(slot);
                        if (ReferenceEquals(slot.Instance, null) && frame >= slot.Boundary && slot.State == POOL_STATE.DESTROY_PENDING)
                        {
                            MarkDestroyed(slot);
                            RecordVacancy(slot);
                        }
                        continue;
                    }
                    if (slot.State == POOL_STATE.DESTROY_PENDING) continue;
                    if (pool.Closed) { Retire(slot); continue; }
                    if (slot.State == POOL_STATE.PREPARING && slot.Request.ReservationCancellation.IsCancellationRequested) { Retire(slot); continue; }
                    if (slot.State == POOL_STATE.RETURN_PENDING && frame >= slot.Boundary) { if (slot.Cleaned) MakeFree(slot); else ReturnNow(slot); continue; }
                    if (slot.State != POOL_STATE.ACTIVE || frame <= slot.ActivationFrame) continue;
                    if (!PhysicalPlacementValid(slot)) { pool.LastFailure = "Instance moved outside its supported scene/parent boundary."; Retire(slot); continue; }
                    var definition = pool.Definition;
                    if (definition.ReturnAfterLifetime && (definition.UnscaledLifetime ? _unscaled : _scaled) >= slot.Deadline) { TryReturn(slot.Lease, FORGE_POOL_RETURN_REASON.LIFETIME); continue; }
                    if (!definition.ReturnOnCompletion) continue;
                    try
                    {
                        var state = slot.Bindings.CompletionState(slot.Lease, definition.FirstCompletion);
                        if (state == POOL_COMPLETION_STATE.FAILED) { pool.LastFailure = "A required completion participant failed."; Warn(pool.LastFailure, slot.Instance); TryReturn(slot.Lease, FORGE_POOL_RETURN_REASON.COMPLETION_FAILED); }
                        else if (state == POOL_COMPLETION_STATE.COMPLETED) TryReturn(slot.Lease, FORGE_POOL_RETURN_REASON.COMPLETION);
                        else if (state == POOL_COMPLETION_STATE.WAITING_TO_START && !slot.WarningSent && _unscaled - slot.ActivatedAt >= definition.CompletionGraceSeconds)
                        { slot.WarningSent = true; Warn("Completion is waiting to start; explicit return or a configured lifetime remains available.", slot.Instance); }
                    }
                    catch (Exception error) { Fail(pool, error); Retire(slot); }
                }
            }
            if (_stopped) return;
            if (_pendingPreparations > 0) AdvancePreparation();
            if (_stopped) return;
            if (_unscaled >= _nextShrink) { _nextShrink = _unscaled + _settings.ShrinkInterval; _shrinking = true; }
            if (_shrinking) Shrink();
            if (_closedPoolCount == 0) return;
            for (int i = _pools.Count - 1; i >= 0; i--)
            {
                var pool = _pools[i]; if (!pool.Closed || pool.Owned != 0) continue;
                _byId.Remove(pool.Id); _pools.RemoveAt(i); _closedPoolCount--;
                if (pool.Root) DestroyOwned(pool.Root.gameObject);
                if (pool.Definition) DestroyOwned(pool.Definition);
            }
        }

        /// <summary>Prepares pending scopes within the shared round-robin creation and time budgets.</summary>
        private void AdvancePreparation()
        {
            long start = Stopwatch.GetTimestamp(); int created = 0, examined = 0;
            while (_pendingPreparations > 0 && _pools.Count > 0 && created < _settings.CreationsPerFrame && examined < _pools.Count + _settings.CreationsPerFrame)
            {
                if ((Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency >= _settings.PreparationMilliseconds) break;
                var pool = _pools[_cursor++ % _pools.Count]; if (_cursor == int.MaxValue) _cursor = 0; examined++;
                if (pool.Closed || pool.Preparation == null || pool.Preparation.Task.IsCompleted) continue;
                if (pool.HealthySlots >= pool.Definition.Initial) { FinishPreparation(pool, default); continue; }
                var result = Create(pool, out var slot);
                if (!result.Success) { if (result.Code != FORGE_POOL_RESULT.CAPACITY_REACHED) FinishPreparation(pool, result); continue; }
                created++; MakeFree(slot);
                if (pool.HealthySlots >= pool.Definition.Initial) FinishPreparation(pool, default);
                if (_stopped) return;
            }
        }

        /// <summary>Retires the oldest eligible idle clones within the frame budget and each pool's healthy-stock floor.</summary>
        private void Shrink()
        {
            for (int remaining = _settings.DestructionsPerFrame; remaining > 0; remaining--)
            {
                PoolSlot oldest = null;
                foreach (var pool in _pools)
                {
                    int idleRemaining = pool.InactiveSlots;
                    if (idleRemaining == 0 || pool.Closed || !pool.Definition.Shrink ||
                        (pool.Preparation != null && !pool.Preparation.Task.IsCompleted) ||
                        pool.HealthySlots <= pool.Definition.Minimum)
                        continue;

                    // Retire can run callbacks, so each selection pass reads a fresh count.
                    for (int index = 0; index < pool.Slots.Count && idleRemaining > 0; index++)
                    {
                        var slot = pool.Slots[index];
                        if (slot.State != POOL_STATE.INACTIVE) continue;
                        idleRemaining--;
                        if (_unscaled - slot.IdleSince >= pool.Definition.IdleSeconds &&
                            (oldest == null || slot.IdleSince < oldest.IdleSince))
                            oldest = slot;
                    }
                }
                if (oldest == null) { _shrinking = false; break; }
                oldest.Pool.Shrunk++; Retire(oldest);
            }
        }

        /// <summary>Closes admission before native unload and preserves reusable persistent stock while invalidating outgoing leases.</summary>
        /// <param name="scene">Caller-supplied Scene input selecting the scene for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult PrepareForSceneUnload(Scene scene)
        {
            var guard = Guard(); if (!guard.Success) return guard;
            if (!ValidScene(scene)) return Result(FORGE_POOL_RESULT.INVALID_OWNER_SCENE);
            if (!_closedScenes.Add(scene.handle)) return default;
            int poolCount = _pools.Count;
            for (int p = 0; p < poolCount; p++)
            {
                var pool = _pools[p];
                bool local = pool.Definition.Lifetime == POOL_LIFETIME.SCENE_LOCAL && pool.Scene == scene;
                if (local) { ClosePool(pool); _byScope.Remove((pool.Definition.Identifier, scene.handle)); }
                int slotCount = pool.Slots.Count;
                for (int i = 0; i < slotCount; i++)
                {
                    var slot = pool.Slots[i];
                    if (local) { slot.Reason = FORGE_POOL_RETURN_REASON.SCENE_UNLOAD; Retire(slot); continue; }
                    if (slot.Request.Owner != scene || slot.State == POOL_STATE.INACTIVE || slot.State >= POOL_STATE.DESTROY_PENDING) continue;
                    if (pool.Definition.KeepActiveAcrossScenes && slot.State == POOL_STATE.ACTIVE)
                    { slot.Request.Owner = default; NotifyOwner(slot, default); }
                    else { slot.Reason = FORGE_POOL_RETURN_REASON.SCENE_UNLOAD; try { slot.Request.LifetimeController?.Cancel(slot.Lease); } catch (Exception error) { Fail(pool, error); } slot.Request.LifetimeController = null; QueueReturn(slot, slot.Reason); ReturnNow(slot, true); }
                }
            }
            return default;
        }

        /// <summary>Starts fresh scene-local scope identities after a settled failed or cancelled unload.</summary>
        /// <param name="scene">Caller-supplied Scene input selecting the scene for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult ReopenSceneScope(Scene scene)
        { var guard = Guard(); if (!guard.Success) return guard; if (!ValidScene(scene)) return Result(FORGE_POOL_RESULT.INVALID_OWNER_SCENE); _closedScenes.Remove(scene.handle); return default; }

        /// <summary>Changes a persistent lease's logical owner and physical scene when its policy requires it.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <param name="owner">Caller-supplied Scene input selecting the owner for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult TryTransferOwner(ForgePoolLease lease, Scene owner)
        {
            var result = Resolve(lease, out var slot); if (!result.Success) return result;
            if (slot.State != POOL_STATE.ACTIVE || slot.Pool.Definition.Lifetime != POOL_LIFETIME.PERSISTENT) return Result(FORGE_POOL_RESULT.UNSUPPORTED_CONFIGURATION);
            var request = slot.Request; request.Owner = owner; result = ValidateRequest(slot.Pool, request); if (!result.Success) return result;
            slot.Request = request;
            if (!slot.Pool.Definition.KeepActiveAcrossScenes && !slot.Instance.transform.parent) SceneManager.MoveGameObjectToScene(slot.Instance, owner);
            NotifyOwner(slot, owner); return Active(slot) ? default : Result(FORGE_POOL_RESULT.INSTANCE_DESTROYED);
        }

        /// <summary>Copies current counters without mutating pools or allocating a result collection.</summary>
        /// <param name="destination">Caller-supplied List&lt;ForgePoolSnapshot&gt; input selecting the destination for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult CopySnapshots(List<ForgePoolSnapshot> destination)
        {
            var guard = Guard(); if (!guard.Success) return guard; if (destination == null) return Result(FORGE_POOL_RESULT.UNSUPPORTED_CONFIGURATION);
            destination.Clear();
            foreach (var pool in _pools)
            {
                var value = new ForgePoolSnapshot { DefinitionId = pool.Definition.Identifier, Name = pool.Definition.DisplayName, Pool = pool.Id, SceneHandle = pool.Scene.handle, Total = pool.Owned, Initial = pool.Definition.Initial, Minimum = pool.Definition.Minimum, Maximum = pool.Definition.Maximum, PeakActive = pool.Peak, Creations = pool.Creations, Reuses = pool.Reuses, ShrinkDestructions = pool.Shrunk, UnexpectedDestructions = pool.Unexpected, CapacityFailures = pool.CapacityFailures, LastFailure = pool.LastFailure, LastReturnReason = pool.LastReason, Preparing = pool.Preparation != null && !pool.Preparation.Task.IsCompleted };
                value.Active = pool.ActiveSlots;
                value.Inactive = pool.InactiveSlots;
                value.Pending = pool.Owned - value.Active - value.Inactive;
                // Unity hierarchy state can change independently of the lease ledger.
                for (int index = 0, remaining = value.Active; remaining > 0 && index < pool.Slots.Count; index++)
                {
                    var slot = pool.Slots[index];
                    if (slot.State != POOL_STATE.ACTIVE) continue;
                    remaining--;
                    if (slot.Instance && !slot.Instance.activeInHierarchy) value.ExternallyDisabled++;
                }
                destination.Add(value);
            }
            return default;
        }

        /// <summary>Returns the existing scope snapshot or admits a validated definition into a new scope.</summary>
        /// <param name="id">The registered definition identifier.</param>
        /// <param name="scene">The requested logical owner scene.</param>
        /// <param name="pool">The resolved scope on success.</param>
        /// <returns>The admission result and reason for refusal.</returns>
        private ForgePoolResult GetPool(string id, Scene scene, out PoolRecord pool)
        {
            pool = null; var guard = Guard(); if (!guard.Success) return guard;
            if (!ValidScene(scene)) return Result(FORGE_POOL_RESULT.INVALID_OWNER_SCENE);
            if (_closedScenes.Contains(scene.handle)) return Result(FORGE_POOL_RESULT.SCENE_UNLOADING);
            if (string.IsNullOrWhiteSpace(id) || !_definitions.TryGetValue(id, out var definition)) return Result(FORGE_POOL_RESULT.DEFINITION_NOT_REGISTERED);
            // Existing pool snapshots win over live asset edits until their lifetime ends.
            if (_byScope.TryGetValue((id, scene.handle), out pool) || _byScope.TryGetValue((id, SceneHandle.None), out pool)) return pool.Closed ? Result(FORGE_POOL_RESULT.SCENE_UNLOADING) : default;
            SceneHandle scope = definition.Lifetime == POOL_LIFETIME.PERSISTENT ? SceneHandle.None : scene.handle;
            if (_byScope.TryGetValue((id, scope), out pool)) return pool.Closed ? Result(FORGE_POOL_RESULT.SCENE_UNLOADING) : default;
            string error = definition.Validate(); if (error.Length != 0) return Result(FORGE_POOL_RESULT.INVALID_DEFINITION, error);
            if (_nextPool == long.MaxValue) return Result(FORGE_POOL_RESULT.UNSUPPORTED_CONFIGURATION, "Pool identity space exhausted; restart service.");
            var snapshot = Object.Instantiate(definition); snapshot.hideFlags = HideFlags.HideAndDontSave;
            long nextIdentity = _nextPool + 1;
            int width = Math.Max(2, nextIdentity.ToString(System.Globalization.CultureInfo.InvariantCulture).Length);
            if (width > _poolNameWidth)
            {
                _poolNameWidth = width;
                foreach (var owned in _pools)
                    if (owned.Root) owned.Root.name = InactivePoolName(owned.Id);
            }
            var root = new GameObject(InactivePoolName(nextIdentity)); root.SetActive(false);
            if (scope == SceneHandle.None) root.transform.SetParent(_root.transform, false); else SceneManager.MoveGameObjectToScene(root, scene);
            pool = new PoolRecord { Id = ++_nextPool, Scene = scope == SceneHandle.None ? default : scene, Definition = snapshot, Root = root.transform };
            _pools.Add(pool); _byId.Add(pool.Id, pool); _byScope.Add((id, scope), pool); return default;
        }

        /// <summary>Formats the stable identity of an inactive pool container using the current shared width.</summary>
        /// <param name="identity">The service-assigned container number.</param>
        /// <returns>The registry-role container name.</returns>
        private string InactivePoolName(long identity) => "GRP_ObjectPooling_InactivePool" + identity.ToString("D" + _poolNameWidth, System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Reserves capacity before instantiating and binding an inactive clone.</summary>
        /// <param name="pool">The owning scope and snapshotted definition.</param>
        /// <param name="slot">The created slot on success.</param>
        /// <returns>The creation result and reason for refusal or failure.</returns>
        private ForgePoolResult Create(PoolRecord pool, out PoolSlot slot)
        {
            slot = null;
            if (_stopped || pool.Closed) return Result(FORGE_POOL_RESULT.SERVICE_UNAVAILABLE);
            if (pool.Owned >= pool.Definition.Maximum) { pool.CapacityFailures++; pool.LastFailure = "Maximum total capacity reached; pending returns are not reusable yet."; return Result(FORGE_POOL_RESULT.CAPACITY_REACHED, pool.LastFailure); }
            // Reserve before Instantiate or user callbacks. Destroy-pending slots remain counted until native destruction.
            if (pool.VacantSlots.Count != 0)
            {
                int index = pool.VacantSlots.Min;
                pool.VacantSlots.Remove(index);
                slot = pool.Slots[index];
            }
            if (slot == null) { slot = new PoolSlot { Pool = pool, Index = pool.Slots.Count }; pool.Slots.Add(slot); }
            slot.State = POOL_STATE.CREATING; slot.Disposed = false; slot.Cleaning = false; slot.DestructionReported = false; slot.WasReuse = false; slot.Bindings = null; pool.Owned++;
            pool.OwnedSlotLimit = Math.Max(pool.OwnedSlotLimit, slot.Index + 1);
            try
            {
                slot.Instance = Object.Instantiate(pool.Definition.Prefab, _staging, false);
                slot.Instance.SetActive(false);
                slot.Bindings = new ObjectPoolBindings(pool.Definition, slot.Instance);
                var tracker = slot.Instance.AddComponent<ObjectPoolTracker>(); tracker.Service = this; tracker.Slot = slot;
                ObjectPoolContacts.Bind(this, slot);
                foreach (var hook in slot.Bindings.Hooks) { hook.PoolInitialize(); if (_stopped || pool.Closed || !slot.Instance || slot.State != POOL_STATE.CREATING) throw new InvalidOperationException("Pool creation was interrupted by a lifecycle callback."); }
                slot.Instance.transform.SetParent(pool.Root, false); slot.State = POOL_STATE.INACTIVE; slot.IdleSince = _unscaled; pool.Creations++; return default;
            }
            catch (Exception error) { Fail(pool, error); Retire(slot); if (!slot.Instance) NotifyDestroyed(slot); return Result(FORGE_POOL_RESULT.CREATION_FAILED, error.Message); }
        }

        /// <summary>Checks ownership, cancellation, pose and parent constraints before a reservation proceeds.</summary>
        /// <param name="pool">The owning scope and snapshotted definition.</param>
        /// <param name="request">The proposed scene, pose and lifetime inputs.</param>
        /// <returns>Success or the first rejected constraint.</returns>
        private ForgePoolResult ValidateRequest(PoolRecord pool, in ForgePoolSpawnRequest request)
        {
            if (!ValidScene(request.Owner)) return Result(FORGE_POOL_RESULT.INVALID_OWNER_SCENE);
            if (_closedScenes.Contains(request.Owner.handle) || pool.Closed) return Result(FORGE_POOL_RESULT.SCENE_UNLOADING);
            if (!_preview && (request.Owner.GetPhysicsScene() != Physics.defaultPhysicsScene || request.Owner.GetPhysicsScene2D() != Physics2D.defaultPhysicsScene)) return Result(FORGE_POOL_RESULT.UNSUPPORTED_CONFIGURATION, "Independent local physics scenes are not supported.");
            if (pool.Definition.ExternalLifetime && request.LifetimeController == null) return Result(FORGE_POOL_RESULT.UNSUPPORTED_CONFIGURATION, "This definition requires a lifetime controller.");
            if (request.ReservationCancellation.IsCancellationRequested) return Result(FORGE_POOL_RESULT.CANCELLED);
            if (!Finite(request.Position) || !Finite(request.Scale) || !Finite(request.Rotation)) return Result(FORGE_POOL_RESULT.UNSUPPORTED_CONFIGURATION, "Spawn pose must be finite with a nonzero rotation.");
            if (request.Parent)
            {
                Scene expected = pool.Definition.KeepActiveAcrossScenes ? _root.scene : request.Owner;
                if (request.Parent.gameObject.scene != expected || request.Parent.IsChildOf(_staging) || request.Parent == _staging || request.Parent.IsChildOf(pool.Root) || request.Parent == pool.Root) return Result(FORGE_POOL_RESULT.INVALID_PARENT);
            }
            return default;
        }

        /// <summary>Moves the inactive clone into its target scene and applies its requested parent and pose.</summary>
        /// <param name="slot">The reservation holding the spawn request.</param>
        private void Place(PoolSlot slot)
        {
            var transform = slot.Instance.transform; transform.SetParent(null, false);
            SceneManager.MoveGameObjectToScene(slot.Instance, slot.Pool.Definition.KeepActiveAcrossScenes ? _root.scene : slot.Request.Owner);
            transform.SetParent(slot.Request.Parent, false);
            transform.SetPositionAndRotation(slot.Request.Position, slot.Request.Rotation);
            transform.localScale = slot.Request.OverrideScale ? slot.Request.Scale : slot.Pool.Definition.Prefab.transform.localScale;
        }

        /// <summary>Checks that an active clone still belongs to the requested scene and parent.</summary>
        /// <param name="slot">The active clone and recorded placement.</param>
        /// <returns>Whether the physical placement still matches the request.</returns>
        private bool PhysicalPlacementValid(PoolSlot slot) => slot.Instance.gameObject.scene == (slot.Pool.Definition.KeepActiveAcrossScenes ? _root.scene : slot.Request.Owner) && slot.Instance.transform.parent == slot.Request.Parent;
        /// <summary>Exits active ownership immediately and schedules cleanup at the next frame boundary.</summary>
        /// <param name="slot">The lease owner being returned.</param>
        /// <param name="reason">The recorded cause of the return.</param>
        private void QueueReturn(PoolSlot slot, FORGE_POOL_RETURN_REASON reason) { slot.State = POOL_STATE.RETURN_PENDING; slot.Reason = reason; slot.Pool.LastReason = reason; slot.Boundary = _frame + 1; }

        /// <summary>Runs return cleanup once and either frees, defers or retires the clone.</summary>
        /// <param name="slot">The slot awaiting cleanup.</param>
        /// <param name="beforeUnload">Whether physical reuse must wait until after an unloading scene boundary.</param>
        private void ReturnNow(PoolSlot slot, bool beforeUnload = false)
        {
            if (slot.Cleaning || slot.State >= POOL_STATE.DESTROY_PENDING) return;
            slot.Cleaning = true; slot.State = POOL_STATE.RETURNING; bool failed = Cleanup(slot);
            slot.Cleaning = false;
            if (failed || _stopped || slot.Pool.Closed || !slot.Instance) { Retire(slot); return; }
            slot.Instance.SetActive(false);
            if (!slot.Instance || _stopped || slot.State >= POOL_STATE.DESTROY_PENDING) { Retire(slot); return; }
            slot.Instance.transform.SetParent(slot.Pool.Root, false);
            slot.Request = default;
            if (beforeUnload) { slot.State = POOL_STATE.RETURN_PENDING; slot.Boundary = _frame + 1; slot.Cleaned = true; }
            else MakeFree(slot);
        }

        /// <summary>Invokes return participants in reverse order, then resets the clone when available.</summary>
        /// <param name="slot">The lease and bindings being released.</param>
        /// <returns>Whether cleanup encountered a failure.</returns>
        private bool Cleanup(PoolSlot slot)
        {
            if (slot.Cleaned) return false;
            slot.Cleaned = true;
            bool failed = false;
            if (slot.Bindings == null) return false;
            for (int i = slot.Bindings.Hooks.Length - 1; i >= 0; i--) try { slot.Bindings.Hooks[i].PoolReturning(slot.Lease, slot.Reason); } catch (Exception error) { failed = true; Fail(slot.Pool, error); }
            if (!_stopped && slot.Instance) try { slot.Bindings.Reset(slot.Pool.Definition, false); } catch (Exception error) { failed = true; Fail(slot.Pool, error); }
            return failed;
        }

        /// <summary>Returns a usable clone to inactive stock or retires it when its scope has closed.</summary>
        /// <param name="slot">The cleaned or newly prepared slot.</param>
        private void MakeFree(PoolSlot slot)
        {
            if (_stopped || slot.Pool.Closed || !slot.Instance || slot.State >= POOL_STATE.DESTROY_PENDING) { Retire(slot); return; }
            slot.State = POOL_STATE.INACTIVE; slot.Cleaning = false; slot.IdleSince = _unscaled; slot.Request = default; slot.Pool.Free.Push(slot.Index);
        }

        /// <summary>Leaves active ownership before cleanup and marks the clone for destruction.</summary>
        /// <param name="slot">The slot to retire, if still live.</param>
        private void Retire(PoolSlot slot)
        {
            if (slot == null || slot.State >= POOL_STATE.DESTROY_PENDING) return;
            bool cleanup = slot.State != POOL_STATE.INACTIVE && !slot.Cleaning && !slot.Cleaned;
            slot.State = POOL_STATE.DESTROY_PENDING;
            if (cleanup) { slot.Cleaning = true; Cleanup(slot); slot.Cleaning = false; }
            try { slot.Request.LifetimeController?.Cancel(slot.Lease); } catch (Exception error) { Fail(slot.Pool, error); }
            slot.Request = default;
            DisposeHooks(slot);
            if (slot.Instance) { slot.Instance.SetActive(false); DestroyOwned(slot.Instance); if (!slot.Instance) NotifyDestroyed(slot); }
            else NotifyDestroyed(slot);
        }

        /// <summary>Releases each clone's permanently owned lifecycle hooks in reverse order once.</summary>
        /// <param name="slot">The clone whose permanent bindings are being released.</param>
        private void DisposeHooks(PoolSlot slot)
        {
            if (slot.Disposed) return; slot.Disposed = true;
            if (slot.Bindings != null) for (int i = slot.Bindings.Hooks.Length - 1; i >= 0; i--) try { slot.Bindings.Hooks[i].PoolDispose(); } catch (Exception error) { Fail(slot.Pool, error); }
        }

        /// <summary>Accounts for clone destruction and exceptional cancellation once, even during callbacks.</summary>
        /// <param name="slot">The ledger slot whose Unity instance was destroyed.</param>
        internal void NotifyDestroyed(PoolSlot slot)
        {
            if (slot == null || slot.State == POOL_STATE.DESTROYED || slot.DestructionReported) return;
            bool unexpected = slot.State != POOL_STATE.DESTROY_PENDING;
            slot.DestructionReported = true;
            slot.State = POOL_STATE.DESTROY_PENDING; slot.Boundary = _frame + 1;
            bool settleImmediately = _preview || !Application.isPlaying;
            if (settleImmediately) MarkDestroyed(slot);
            if (unexpected)
            {
                slot.Pool.Unexpected++; slot.Pool.LastFailure = "An owned clone was destroyed outside pooling.";
                // Invalidate before notifying the external lifetime owner, preventing recursive cancellation.
                try { slot.Request.LifetimeController?.Cancel(slot.Lease); } catch (Exception error) { Fail(slot.Pool, error); }
            }
            DisposeHooks(slot); slot.Instance = null; slot.Request = default;
            if (settleImmediately) RecordVacancy(slot);
        }

        /// <summary>Releases owned capacity once the clone reaches its destruction boundary.</summary>
        /// <param name="slot">The clone that has finished destruction.</param>
        private static void MarkDestroyed(PoolSlot slot)
        {
            slot.State = POOL_STATE.DESTROYED;
            var pool = slot.Pool;
            pool.Owned--;
            if (pool.Owned == 0) pool.OwnedSlotLimit = 0;
            else if (slot.Index + 1 == pool.OwnedSlotLimit)
            {
                int limit = slot.Index;
                while (pool.Slots[limit - 1].State == POOL_STATE.DESTROYED) limit--;
                pool.OwnedSlotLimit = limit;
            }
        }

        /// <summary>Makes a settled identity available again without exposing it during callbacks.</summary>
        /// <param name="slot">The destroyed slot whose clone references have been released.</param>
        private static void RecordVacancy(PoolSlot slot)
        {
            if (slot.Generation != ulong.MaxValue) slot.Pool.VacantSlots.Add(slot.Index);
        }

        /// <summary>Notifies owner-aware participants while the slot remains active and retires on callback failure.</summary>
        /// <param name="slot">The live lease whose scene ownership changed.</param>
        /// <param name="owner">The new owner or an invalid scene when ownership ended.</param>
        private void NotifyOwner(PoolSlot slot, Scene owner)
        { foreach (var hook in slot.Bindings.OwnerHooks) { if (!Active(slot)) break; try { hook.PoolOwnerChanged(slot.Lease, owner); } catch (Exception error) { Fail(slot.Pool, error); Retire(slot); } } }

        /// <summary>Closes or retires slots for the unloaded scene while preserving eligible persistent ownership.</summary>
        /// <param name="scene">The scene whose Unity unload completed.</param>
        private void SceneUnloaded(Scene scene)
        {
            if (_stopped) return;
            bool coordinated = _closedScenes.Remove(scene.handle);
            bool affected = false;
            int poolCount = _pools.Count;
            for (int p = 0; p < poolCount; p++)
            {
                var pool = _pools[p];
                bool local = pool.Definition.Lifetime == POOL_LIFETIME.SCENE_LOCAL && pool.Scene == scene;
                if (local) { affected = true; _byScope.Remove((pool.Definition.Identifier, scene.handle)); ClosePool(pool); }
                int slotCount = pool.Slots.Count;
                for (int i = 0; i < slotCount; i++)
                {
                    var slot = pool.Slots[i];
                    if (local) { Retire(slot); continue; }
                    if (slot.Request.Owner != scene) continue;
                    affected = true;
                    if (slot.Pool.Definition.KeepActiveAcrossScenes && slot.State == POOL_STATE.ACTIVE) { slot.Request.Owner = default; NotifyOwner(slot, default); }
                    else Retire(slot);
                }
            }
            if (!coordinated && affected) Warn("Scene unloaded without pooling pre-unload cooperation; destroyed clones cannot be preserved for reuse.", null);
        }

        /// <summary>Rejects new work immediately, cancels preparation and cleans up every owned instance despite individual hook failures.</summary>
        public void Dispose()
        {
            if (Thread.CurrentThread.ManagedThreadId != _thread) throw new InvalidOperationException("Dispose pooling on its owning main thread.");
            if (_stopped) return; _stopped = true; SceneManager.sceneUnloaded -= SceneUnloaded;
            foreach (var pool in _pools)
            {
                ClosePool(pool);
                foreach (var slot in pool.Slots) { slot.Reason = FORGE_POOL_RETURN_REASON.SERVICE_STOP; Retire(slot); }
                if (pool.Root) DestroyOwned(pool.Root.gameObject);
                DestroyOwned(pool.Definition);
            }
            if (_root) { _root.SetActive(false); DestroyOwned(_root); }
        }

        /// <summary>Checks epoch, generation, scope and live instance before resolving a lease.</summary>
        /// <param name="lease">The caller's generation-bound ownership.</param>
        /// <param name="slot">The resolved ledger slot on success.</param>
        /// <returns>Success or the lease validation failure.</returns>
        private ForgePoolResult Resolve(ForgePoolLease lease, out PoolSlot slot)
        {
            slot = null; var guard = Guard(); if (!guard.Success) return guard;
            if (lease.Epoch != _epoch || !_byId.TryGetValue(lease.Pool, out var pool) || lease.Slot < 0 || lease.Slot >= pool.Slots.Count) return Result(FORGE_POOL_RESULT.INVALID_LEASE);
            slot = pool.Slots[lease.Slot]; if (!slot.Lease.Equals(lease) || slot.State == POOL_STATE.DESTROYED || slot.State == POOL_STATE.INACTIVE) return Result(FORGE_POOL_RESULT.STALE_LEASE);
            if (!slot.Instance || slot.State == POOL_STATE.DESTROY_PENDING) return Result(FORGE_POOL_RESULT.INSTANCE_DESTROYED);
            return default;
        }

        /// <summary>Rejects wrong-thread calls and calls after service shutdown.</summary>
        /// <returns>The service's admission result.</returns>
        private ForgePoolResult Guard() => Thread.CurrentThread.ManagedThreadId != _thread ? Result(FORGE_POOL_RESULT.WRONG_THREAD) : _stopped ? Result(FORGE_POOL_RESULT.SERVICE_UNAVAILABLE) : default;
        /// <summary>Checks that a scene is loaded and matches the fixed preview owner when present.</summary>
        /// <param name="scene">The proposed owner scene.</param>
        /// <returns>Whether the scene can be used as an owner.</returns>
        private bool ValidScene(Scene scene) => scene.IsValid() && scene.isLoaded && (!_preview || scene == _previewScene);
        /// <summary>Checks that preparation still owns a live clone after callbacks.</summary>
        /// <param name="slot">The slot being prepared.</param>
        /// <returns>Whether the reservation remains usable.</returns>
        private bool Preparing(PoolSlot slot) => !_stopped && !slot.Pool.Closed && slot.Instance && slot.State == POOL_STATE.PREPARING;
        /// <summary>Checks that activation still owns a live clone after callbacks.</summary>
        /// <param name="slot">The activated slot.</param>
        /// <returns>Whether the active lease remains usable.</returns>
        private bool Active(PoolSlot slot) => !_stopped && !slot.Pool.Closed && slot.Instance && slot.State == POOL_STATE.ACTIVE;
        /// <summary>Retires a still-owned slot when a callback prevents the spawn from completing.</summary>
        /// <param name="slot">The interrupted slot.</param>
        /// <returns>The destruction or return reason for the failed spawn.</returns>
        private ForgePoolResult SpawnInterrupted(PoolSlot slot) { bool missing = !slot.Instance; if (slot.State == POOL_STATE.PREPARING || slot.State == POOL_STATE.ACTIVE) Retire(slot); return Result(missing ? FORGE_POOL_RESULT.INSTANCE_DESTROYED : FORGE_POOL_RESULT.RETURNED_DURING_SPAWN); }
        /// <summary>Records a closed scope once so the scheduler can release it after its final owned clone settles.</summary>
        /// <param name="pool">The pool closed to new leases.</param>
        /// <param name="reason">Optional explanation for the cancelled preparation.</param>
        private void ClosePool(PoolRecord pool, string reason = "")
        {
            if (!pool.Closed)
            {
                pool.Closed = true;
                _closedPoolCount++;
            }
            FinishPreparation(pool, Result(FORGE_POOL_RESULT.CANCELLED, reason));
        }

        /// <summary>Completes the shared producer once with the final result and its creation count.</summary>
        /// <param name="pool">The scope owning the producer.</param>
        /// <param name="result">The terminal result to publish.</param>
        private void FinishPreparation(PoolRecord pool, ForgePoolResult result)
        {
            if (pool.Preparation?.TrySetResult(new ForgePoolResult(result.Code, result.Message, pool.Creations)) == true)
                _pendingPreparations--;
        }
        /// <summary>Destroys owned Unity objects immediately in previews and at Unity's runtime boundary in play.</summary>
        /// <param name="value">The owned object to destroy.</param>
        private void DestroyOwned(Object value) { if (_preview || !Application.isPlaying) Object.DestroyImmediate(value); else Object.Destroy(value); }
        /// <summary>Checks each component of a spawn vector.</summary>
        /// <param name="value">The position or scale to check.</param>
        /// <returns>Whether every component is finite.</returns>
        private static bool Finite(Vector3 value) => IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        /// <summary>Checks that a requested rotation is finite and has usable magnitude.</summary>
        /// <param name="value">The rotation to check.</param>
        /// <returns>Whether the rotation can be used.</returns>
        private static bool Finite(Quaternion value) => IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z) && IsFinite(value.w) && value.x * value.x + value.y * value.y + value.z * value.z + value.w * value.w > 0.000001f;
        /// <summary>Checks a position, scale or rotation component for a finite numeric value.</summary>
        /// <param name="value">The component to check.</param>
        /// <returns>Whether the value is finite.</returns>
        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        /// <summary>Creates a result for the pool's shared capability contract.</summary>
        /// <param name="code">The structured outcome.</param>
        /// <param name="message">An optional explanation of the outcome.</param>
        /// <returns>The pool result with the provided code and explanation.</returns>
        internal static ForgePoolResult Result(FORGE_POOL_RESULT code, string message = "") => new ForgePoolResult(code, message);
        /// <summary>Records a scope failure and sends the exception to the Forge diagnostics provider.</summary>
        /// <param name="pool">The scope recording the failure.</param>
        /// <param name="error">The exception to record.</param>
        private static void Fail(PoolRecord pool, Exception error) { pool.LastFailure = error.Message; ForgeLog.Exception(error, null, "Object Pooling"); }
        /// <summary>Sends a warning about a clone to the Object Pooling diagnostics topic.</summary>
        /// <param name="message">The actionable warning text.</param>
        /// <param name="context">The related Unity object, if present.</param>
        private static void Warn(string message, Object context) => ForgeLog.Warning(message, FORGE_AUDIENCE.DEVELOPER, context, "Object Pooling");
    }
}

// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Geurts.GameForge.ObjectPooling.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.ObjectPooling.Tests
{
    /// <summary>Deterministic ownership tests in an explicitly isolated preview scene; real engine behavior has separate Play tests.</summary>
    public sealed class ObjectPoolingCoreTests
    {
        private Scene _scene;
        private ObjectPoolingService _service;
        private ObjectPoolObject _definition;
        private string _folder;
        private readonly List<ForgePoolSnapshot> _counts = new List<ForgePoolSnapshot>();
        private int _frame;

        /// <summary>Creates only test-owned assets and preview objects.</summary>
        [SetUp] public void SetUp()
        {
            ObjectPoolingTestHook.Clear();
            _folder = "Assets/PoolingTest_" + Guid.NewGuid().ToString("N"); AssetDatabase.CreateFolder("Assets", _folder.Substring(7));
            var source = new GameObject("Source"); source.SetActive(false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(source, _folder + "/Source.prefab"); Object.DestroyImmediate(source);
            _definition = ObjectPoolAuthoring.Draft(); _definition.Prefab = prefab; _definition.Initial = 0; _definition.Minimum = 0; _definition.Maximum = 1;
            _scene = EditorSceneManager.NewPreviewScene();
            _service = new ObjectPoolingService(new ObjectPoolingSettings { CreationsPerFrame = 4, PreparationMilliseconds = 1000, DestructionsPerFrame = 2 }, _scene);
            _frame = 0;
        }
        /// <summary>Disposes the exact isolated scope and its test assets.</summary>
        [TearDown] public void TearDown() { ObjectPoolingTestHook.Clear(); _service.Dispose(); if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene); Object.DestroyImmediate(_definition); AssetDatabase.DeleteAsset(_folder); }
        /// <summary>Creates the default request in this test's isolated scene.</summary>
        /// <returns>A spawn request with the fixture's pose and owner.</returns>
        private ForgePoolSpawnRequest Request() => new ForgePoolSpawnRequest(_scene, new Vector3(3, 4, 5), Quaternion.identity);
        /// <summary>Spawns through the service and requires successful lease acquisition.</summary>
        /// <returns>The exact lease returned by the service.</returns>
        private ForgePoolLease Spawn() { Assert.That(_service.TrySpawn(_definition, Request(), out var lease).Success, Is.True); return lease; }
        /// <summary>Reads the current counters for the fixture's only pool.</summary>
        /// <returns>The service's snapshot for the test pool.</returns>
        private ForgePoolSnapshot Counts() { _service.CopySnapshots(_counts); return _counts[0]; }
        /// <summary>Advances the service by one deterministic scheduler frame.</summary>
        /// <param name="scaled">The fixture's scaled timestamp.</param>
        /// <param name="unscaled">The fixture's unscaled timestamp.</param>
        private void Tick(double scaled = 1, double unscaled = 1) => _service.Tick(++_frame, scaled, unscaled);
        /// <summary>Adds controlled lifecycle participants to the test-owned prefab.</summary>
        /// <param name="count">The number of participants to add.</param>
        private void AddHooks(int count = 1)
        {
            string path = AssetDatabase.GetAssetPath(_definition.Prefab); var contents = PrefabUtility.LoadPrefabContents(path);
            try { for (int i = 0; i < count; i++) contents.AddComponent<ObjectPoolingTestHook>(); PrefabUtility.SaveAsPrefabAsset(contents, path); }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
            _definition.Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>T19: explicit initialization runs once and preparation repeats on reuse. Native Awake ordering is tested in players.</summary>
        /// <param name="identity">Caller-supplied string input selecting the identity for this operation.</param>
        [TestCase(null)] [TestCase("")] [TestCase(" ")]
        public void MissingIdentityReturnsStructuredFailure(string identity) { _definition.Identifier = identity; Assert.That(_service.Register(_definition).Code, Is.EqualTo(FORGE_POOL_RESULT.INVALID_DEFINITION)); }
        /// <summary>Asserts first Activation And Reuse Honor Explicit Hook Order using isolated fixture state.</summary>
        [Test] public void FirstActivationAndReuseHonorExplicitHookOrder()
        {
            AddHooks(); int initialized = 0, prepared = 0, spawned = 0;
            ObjectPoolingTestHook.Initializing = hook => initialized++;
            ObjectPoolingTestHook.Preparing = hook => { Assert.That(hook.gameObject.activeSelf, Is.False); prepared++; };
            ObjectPoolingTestHook.Spawning = hook => { Assert.That(hook.Initialized, Is.True); spawned++; };
            _definition.Initial = 1; _service.Register(_definition); _service.PrepareAsync(_definition.Identifier, _scene); Tick();
            Assert.That(initialized, Is.EqualTo(1)); Assert.That(prepared, Is.Zero);
            var first = Spawn(); Assert.That(spawned, Is.EqualTo(1)); _service.TryReturn(first); Tick(); Spawn(); Assert.That(initialized, Is.EqualTo(1)); Assert.That(prepared, Is.EqualTo(2));
        }
        /// <summary>T13: post-spawn return cannot publish a usable lease; native OnEnable is tested in players.</summary>
        [Test] public void PostSpawnReturnIsNotSpawnSuccess()
        {
            AddHooks();
            ObjectPoolingTestHook.Spawning = hook => _service.TryReturn(hook.Captured);
            Assert.That(_service.TrySpawn(_definition, Request(), out _).Code, Is.EqualTo(FORGE_POOL_RESULT.RETURNED_DURING_SPAWN));
            Assert.That(Counts().PeakActive, Is.Zero);
            Tick();
            Assert.That(Counts().Inactive, Is.EqualTo(1));

            ObjectPoolingTestHook.Spawning = null;
            Spawn();
            Assert.That(Counts().PeakActive, Is.EqualTo(1));
        }
        /// <summary>T56: a throwing return hook does not skip other cleanup and the clone is retired.</summary>
        [Test] public void CleanupFailureRetiresCloneAndContinuesOtherHooks()
        {
            AddHooks(2); var lease = Spawn(); int calls = 0;
            ObjectPoolingTestHook.Returning = hook => { calls++; if (calls == 1) throw new InvalidOperationException("Injected cleanup failure"); };
            _service.TryReturn(lease); Tick(); Assert.That(calls, Is.EqualTo(2)); Assert.That(Counts().Total, Is.Zero); Assert.That(Counts().Inactive, Is.Zero); Assert.That(Counts().LastFailure, Does.Contain("Injected cleanup failure"));
        }
        /// <summary>T14: stop during return does not recurse into the same cleanup participant.</summary>
        [Test] public void StopInsideReturnHookDoesNotReenterCleanup()
        { AddHooks(); var lease = Spawn(); int calls = 0; ObjectPoolingTestHook.Returning = hook => { calls++; _service.Dispose(); }; _service.TryReturn(lease); Tick(); Assert.That(calls, Is.EqualTo(1)); Assert.That(_service.IsRunning, Is.False); }
        /// <summary>T41/T42/T43: completion selection waits for all by default, with an explicit first override.</summary>
        /// <param name="first">Caller-supplied bool input selecting the first for this operation.</param>
        /// <param name="active">Caller-supplied int input selecting the active for this operation.</param>
        [TestCase(false, 1)] [TestCase(true, 0)]
        public void CompletionAggregationHonorsAllOrFirst(bool first, int active)
        {
            AddHooks(2); _definition.ReturnOnCompletion = true; _definition.FirstCompletion = first; _definition.CompletionSources = _definition.Prefab.GetComponents<ObjectPoolingTestHook>();
            var lease = Spawn(); _service.TryGetInstance(lease, out var instance); var hooks = instance.GetComponents<ObjectPoolingTestHook>(); hooks[0].State = POOL_COMPLETION_STATE.COMPLETED; hooks[1].State = POOL_COMPLETION_STATE.PAUSED;
            Tick(); Assert.That(Counts().Active, Is.EqualTo(active));
        }
        /// <summary>T43: failure never counts as successful natural completion.</summary>
        [Test] public void FailedCompletionReturnsWithDistinctReason()
        {
            AddHooks(); _definition.ReturnOnCompletion = true; _definition.CompletionSources = _definition.Prefab.GetComponents<ObjectPoolingTestHook>();
            var lease = Spawn(); _service.TryGetInstance(lease, out var instance); instance.GetComponent<ObjectPoolingTestHook>().State = POOL_COMPLETION_STATE.FAILED;
            Tick(); Assert.That(Counts().LastReturnReason, Is.EqualTo(FORGE_POOL_RETURN_REASON.COMPLETION_FAILED)); Assert.That(Counts().LastFailure, Does.Contain("required completion participant failed"));
        }

        /// <summary>Uses native particle states to verify completion and a fresh start requirement on reuse.</summary>
        [Test]
        public void ParticleCompletionRequiresAStartForEachLease()
        {
            string path = AssetDatabase.GetAssetPath(_definition.Prefab);
            var source = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var authored = source.AddComponent<ParticleSystem>();
                var main = authored.main;
                main.playOnAwake = false;
                main.loop = true;
                PrefabUtility.SaveAsPrefabAsset(source, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(source); }

            _definition.Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            _definition.Particles = new[] { _definition.Prefab.GetComponent<ParticleSystem>() };
            _definition.ReturnOnCompletion = true;
            var first = Spawn();
            Assert.That(_service.TryGetInstance(first, out var instance).Success, Is.True);
            var particle = instance.GetComponent<ParticleSystem>();
            Assert.That(particle.isPlaying || particle.isPaused || particle.particleCount > 0, Is.False);
            Tick();
            Assert.That(Counts().Active, Is.EqualTo(1), "The unstarted particle keeps its lease.");

            particle.Play(false);
            Assert.That(particle.isPlaying, Is.True);
            Tick();
            Assert.That(Counts().Active, Is.EqualTo(1), "The running particle keeps its lease.");

            particle.Pause(false);
            Assert.That(particle.isPaused, Is.True);
            Tick();
            Assert.That(Counts().Active, Is.EqualTo(1), "The paused particle keeps its lease.");

            particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            Tick();
            Assert.That(Counts().LastReturnReason, Is.EqualTo(FORGE_POOL_RETURN_REASON.COMPLETION));
            Tick();

            var second = Spawn();
            Assert.That(_service.TryGetInstance(second, out var reused).Success, Is.True);
            Assert.That(reused, Is.SameAs(instance));
            Assert.That(second.Generation, Is.GreaterThan(first.Generation));
            Tick();
            Assert.That(Counts().Active, Is.EqualTo(1), "The reused clone waits for the new lease to start.");
        }

        /// <summary>T06/T09/T10: admission, pending counts and generation-bound reuse.</summary>
        [Test] public void CapAndNextFrameReuseRejectDuplicateAndStaleReturns()
        {
            var first = Spawn(); _service.TryGetInstance(first, out var original);
            Assert.That(_service.TrySpawn(_definition, Request(), out _).Code, Is.EqualTo(FORGE_POOL_RESULT.CAPACITY_REACHED));
            Assert.That(_service.TryReturn(first).Success, Is.True);
            Assert.That(_service.TryGetInstance(first, out _).Success, Is.False);
            Assert.That(_service.TryReturn(first).Code, Is.EqualTo(FORGE_POOL_RESULT.ALREADY_RETURNING));
            Assert.That(Counts().Pending, Is.EqualTo(1));
            Assert.That(_service.TrySpawn(_definition, Request(), out _).Success, Is.False);
            Tick(); Assert.That(original.transform.parent.name, Is.EqualTo("GRP_ObjectPooling_InactivePool01"), "New inactive containers use the registry role while prefab instance names remain owned by their source.");
            var second = Spawn(); _service.TryGetInstance(second, out var reused);
            Assert.That(reused, Is.SameAs(original)); Assert.That(second.Generation, Is.GreaterThan(first.Generation));
            Assert.That(_service.TryReturn(first).Code, Is.EqualTo(FORGE_POOL_RESULT.STALE_LEASE)); Assert.That(_service.TryGetInstance(second, out _).Success, Is.True);
        }
        /// <summary>Native returned instances retain their source identity while owned names widen consistently at the numeric boundary.</summary>
        [Test] public void InactivePoolNamesWidenWithoutChangingLeasesOrPrefabInstances()
        {
            var first = Spawn(); _service.TryGetInstance(first, out var original); _service.TryReturn(first); Tick();
            var parent = original.transform.parent; string originalName = original.name;
            typeof(ObjectPoolingService).GetField("_nextPool", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(_service, 99L);
            var second = Object.Instantiate(_definition); second.Identifier = Guid.NewGuid().ToString("N");
            try
            {
                Assert.That(_service.TrySpawn(second, Request(), out var lease).Success, Is.True);
                Assert.That(_service.TryGetInstance(lease, out var instance).Success, Is.True);
                Assert.That(_service.TryReturn(lease).Success, Is.True); Tick();
                Assert.That(parent.name, Is.EqualTo("GRP_ObjectPooling_InactivePool001"));
                Assert.That(instance.transform.parent.name, Is.EqualTo("GRP_ObjectPooling_InactivePool100"));
                Assert.That(original.name, Is.EqualTo(originalName));
                var reused = Spawn(); Assert.That(_service.TryGetInstance(reused, out var same).Success, Is.True); Assert.That(same, Is.SameAs(original));
            }
            finally { Object.DestroyImmediate(second); }
        }
        /// <summary>T07: callback reentry cannot exceed the reservation cap.</summary>
        [Test] public void NestedInitialiserSpawnRespectsReservedCapacity()
        {
            var request = Request(); FORGE_POOL_RESULT nested = FORGE_POOL_RESULT.OK;
            request.Initialize = (instance, lease) => nested = _service.TrySpawn(_definition, Request(), out _).Code;
            Assert.That(_service.TrySpawn(_definition, request, out _).Success, Is.True); Assert.That(nested, Is.EqualTo(FORGE_POOL_RESULT.CAPACITY_REACHED)); Assert.That(Counts().Total, Is.EqualTo(1));
        }
        /// <summary>T13: a return during preparation cannot escape as successful activation.</summary>
        [Test] public void ReturnInsideInitialiserDoesNotPublishUsableLease()
        {
            var request = Request(); request.Initialize = (instance, lease) => _service.TryReturn(lease);
            Assert.That(_service.TrySpawn(_definition, request, out _).Code, Is.EqualTo(FORGE_POOL_RESULT.RETURNED_DURING_SPAWN)); Tick(); Assert.That(Counts().Inactive, Is.EqualTo(1));
        }
        /// <summary>T13/T16: destruction during initialization retires ownership once.</summary>
        [Test] public void DestroyInsideInitialiserCannotReturnSuccess()
        {
            var request = Request(); request.Initialize = (instance, lease) => Object.DestroyImmediate(instance);
            Assert.That(_service.TrySpawn(_definition, request, out _).Code, Is.EqualTo(FORGE_POOL_RESULT.INSTANCE_DESTROYED)); Assert.That(Counts().Total, Is.Zero); Spawn();
        }
        /// <summary>T14: stop inside initialization rejects the attempted publication.</summary>
        [Test] public void StopDuringInitialiserInvalidatesService()
        {
            var request = Request(); request.Initialize = (instance, lease) => _service.Dispose();
            Assert.That(_service.TrySpawn(_definition, request, out _).Success, Is.False); Assert.That(_service.Register(_definition).Code, Is.EqualTo(FORGE_POOL_RESULT.SERVICE_UNAVAILABLE)); _service.Dispose();
        }
        /// <summary>T16: external active destruction frees exactly one reservation.</summary>
        [Test] public void ExternalDestructionIsAccountedExactlyOnce()
        { var lease = Spawn(); _service.TryGetInstance(lease, out var instance); Object.DestroyImmediate(instance); Tick(); Assert.That(Counts().Total, Is.Zero); Assert.That(Counts().UnexpectedDestructions, Is.EqualTo(1)); Spawn(); }
        /// <summary>Reuses settled indices in ascending order and advances each retired lease generation.</summary>
        [Test]
        public void DestroyedSlotsReuseLowestSettledIndex()
        {
            _definition.Maximum = 2;
            var first = Spawn();
            var second = Spawn();
            Assert.That(_service.TryGetInstance(second, out var higher).Success, Is.True);
            Object.DestroyImmediate(higher);
            Assert.That(_service.TryGetInstance(first, out var lower).Success, Is.True);
            Object.DestroyImmediate(lower);
            Tick();

            var replacement = Spawn();
            Assert.That(replacement.Slot, Is.EqualTo(first.Slot));
            Assert.That(replacement.Generation, Is.GreaterThan(first.Generation));
            Assert.That(_service.TryReturn(first).Code, Is.EqualTo(FORGE_POOL_RESULT.STALE_LEASE));
            var next = Spawn();
            Assert.That(next.Slot, Is.EqualTo(second.Slot));
            Assert.That(next.Generation, Is.GreaterThan(second.Generation));
            Assert.That(_service.TryReturn(second).Code, Is.EqualTo(FORGE_POOL_RESULT.STALE_LEASE));
            Assert.That(Counts().Total, Is.EqualTo(2));
        }

        /// <summary>Disposal reentry can spawn without reusing the slot whose callbacks are still running.</summary>
        [Test]
        public void DestructionCallbackCannotRecycleItsOwnSlot()
        {
            AddHooks();
            _definition.Maximum = 2;
            var original = Spawn();
            Assert.That(_service.TryGetInstance(original, out var instance).Success, Is.True);
            ForgePoolLease nested = default;
            ForgePoolResult spawnResult = default;
            int callbacks = 0;
            ObjectPoolingTestHook.Disposing = hook =>
            {
                callbacks++;
                spawnResult = _service.TrySpawn(_definition, Request(), out nested);
            };
            Object.DestroyImmediate(instance);
            Tick();
            ObjectPoolingTestHook.Disposing = null;

            Assert.That(callbacks, Is.EqualTo(1));
            Assert.That(spawnResult.Success, Is.True, spawnResult.Message);
            Assert.That(nested.Slot, Is.Not.EqualTo(original.Slot));
            Assert.That(_service.TryGetInstance(nested, out _).Success, Is.True);
            var replacement = Spawn();
            Assert.That(replacement.Slot, Is.EqualTo(original.Slot));
            Assert.That(replacement.Generation, Is.GreaterThan(original.Generation));
            Assert.That(Counts().Total, Is.EqualTo(2));
        }

        /// <summary>Native destruction cancels the exact external lifetime owner when normal return is bypassed.</summary>
        [Test] public void ExternalDestructionCancelsLifetimeOwnerOnce()
        {
            var controller = new CountingController(); var request = Request(); request.LifetimeController = controller;
            Assert.That(_service.TrySpawn(_definition, request, out var lease).Success, Is.True);
            _service.TryGetInstance(lease, out var instance); Object.DestroyImmediate(instance); Tick();
            Assert.That(Counts().Total, Is.Zero); _service.Dispose();
            Assert.That(controller.Cancellations, Is.EqualTo(1)); Assert.That(controller.Cancelled.Equals(lease), Is.True);
        }
        /// <summary>T17: external disable does not silently return the object.</summary>
        [Test] public void ExternalDisableRetainsOwnedLease()
        { var lease = Spawn(); _service.TryGetInstance(lease, out var instance); instance.SetActive(false); Tick(); Assert.That(Counts().Active, Is.EqualTo(1)); Assert.That(Counts().ExternallyDisabled, Is.EqualTo(1)); Assert.That(_service.TryGetInstance(lease, out _).Success, Is.True); }
        /// <summary>Reports mixed lease state and immediate external deactivation without waiting for the scheduler.</summary>
        [Test]
        public void SnapshotCountsIncludeReservationsAndImmediateExternalChanges()
        {
            _definition.Initial = 3;
            _definition.Maximum = 3;
            _definition.SpreadPreparation = false;
            Assert.That(_service.Register(_definition).Success, Is.True);
            Assert.That(_service.PrepareAsync(_definition.Identifier, _scene).GetAwaiter().GetResult().Success, Is.True);
            var active = Spawn();
            Assert.That(_service.TryGetInstance(active, out var instance).Success, Is.True);
            Assert.That(_service.AcquireInactive(_definition.Identifier, Request(), out var pending, out _).Success, Is.True);

            instance.SetActive(false);
            var mixed = Counts();
            Assert.That((mixed.Total, mixed.Active, mixed.Inactive, mixed.Pending, mixed.ExternallyDisabled), Is.EqualTo((3, 1, 1, 1, 1)));
            instance.SetActive(true);
            Assert.That(Counts().ExternallyDisabled, Is.Zero);

            Assert.That(_service.TryReturn(active).Success, Is.True);
            var returned = Counts();
            Assert.That((returned.Total, returned.Active, returned.Inactive, returned.Pending), Is.EqualTo((3, 0, 1, 2)));
            Assert.That(_service.AbortReservation(pending).Success, Is.True);
            Tick();
            var settled = Counts();
            Assert.That((settled.Total, settled.Active, settled.Inactive, settled.Pending), Is.EqualTo((2, 0, 2, 0)));
        }
        /// <summary>T18: worker entry returns before accessing Unity state.</summary>
        [Test] public void WrongThreadIsExplicit()
        { var lease = Spawn(); var result = Task.Run(() => _service.TryReturn(lease)).GetAwaiter().GetResult(); Assert.That(result.Code, Is.EqualTo(FORGE_POOL_RESULT.WRONG_THREAD)); }
        /// <summary>T11/T12: unrelated service epochs cannot resolve prior identities.</summary>
        [Test] public void DifferentEpochRejectsLease()
        { var lease = Spawn(); using (var other = new ObjectPoolingService(new ObjectPoolingSettings(), _scene)) Assert.That(other.TryReturn(lease).Code, Is.EqualTo(FORGE_POOL_RESULT.INVALID_LEASE)); }
        /// <summary>T01/T02: defaults and invalid capacity combinations.</summary>
        /// <param name="minimum">Caller-supplied int input selecting the minimum for this operation.</param>
        /// <param name="initial">Caller-supplied int input selecting the initial for this operation.</param>
        /// <param name="maximum">Caller-supplied int input selecting the maximum for this operation.</param>
        [TestCase(-1, 0, 10)] [TestCase(3, 2, 10)] [TestCase(0, 11, 10)] [TestCase(0, 0, 0)]
        public void InvalidCapacityIsRejected(int minimum, int initial, int maximum)
        { _definition.Minimum = minimum; _definition.Initial = initial; _definition.Maximum = maximum; Assert.That(_service.Register(_definition).Code, Is.EqualTo(FORGE_POOL_RESULT.INVALID_DEFINITION)); }
        /// <summary>T02: nonfinite timers are invalid.</summary>
        /// <param name="value">The float value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)] [TestCase(-1f)]
        public void InvalidLifetimeIsRejected(float value) { _definition.LifetimeSeconds = value; Assert.That(_service.Register(_definition).Success, Is.False); }
        /// <summary>T03/T05: source identity is explicit and duplicates do not rewrite assets.</summary>
        [Test] public void DuplicateIdentityAndSceneTemplatesAreRejected()
        {
            Assert.That(_service.Register(_definition).Success, Is.True); var duplicate = Object.Instantiate(_definition);
            try { Assert.That(_service.Register(duplicate).Code, Is.EqualTo(FORGE_POOL_RESULT.INVALID_DEFINITION)); } finally { Object.DestroyImmediate(duplicate); }
            var live = new GameObject("Invalid scene template"); var other = ObjectPoolAuthoring.Draft(); other.Prefab = live;
            try { Assert.That(_service.Register(other).Success, Is.False); } finally { Object.DestroyImmediate(live); Object.DestroyImmediate(other); }
        }
        /// <summary>T04: independent definitions share no capacity.</summary>
        [Test] public void TwoDefinitionsUsingOnePrefabHaveIndependentCaps()
        { Spawn(); var other = ObjectPoolAuthoring.Draft(_definition); try { Assert.That(_service.TrySpawn(other, Request(), out _).Success, Is.True); _service.CopySnapshots(_counts); Assert.That(_counts.Count, Is.EqualTo(2)); } finally { Object.DestroyImmediate(other); } }
        /// <summary>T24/T25: preparation is deduplicated and consumes a shared budget.</summary>
        [Test] public void SharedPreparationBudgetAndDeduplication()
        {
            _definition.Initial = 10; _definition.Maximum = 10; _service.Register(_definition);
            var one = _service.PrepareAsync(_definition.Identifier, _scene); var two = _service.PrepareAsync(_definition.Identifier, _scene); Assert.That(two, Is.SameAs(one));
            Tick(); Assert.That(Counts().Total, Is.EqualTo(4)); Assert.That(one.IsCompleted, Is.False);
            Tick(); Assert.That(Counts().Total, Is.EqualTo(8)); Tick(); Assert.That(one.IsCompletedSuccessfully, Is.True); Assert.That(one.Result.Created, Is.EqualTo(10));
        }
        /// <summary>T26: cancelling a waiter does not cancel shared preparation.</summary>
        [Test] public void CancelOneWaiterLeavesProducerAlive()
        {
            _definition.Initial = 8; _definition.Maximum = 8; _service.Register(_definition);
            using (var cancellation = new CancellationTokenSource())
            {
                var cancelled = _service.PrepareAsync(_definition.Identifier, _scene, cancellation.Token); var producer = _service.PrepareAsync(_definition.Identifier, _scene); cancellation.Cancel(); Tick(); Tick();
                Assert.That(producer.Result.Success, Is.True); Assert.That(Counts().Total, Is.EqualTo(8));
            }
        }
        /// <summary>T22/T23: preparation triggers do not become unconditional maintenance.</summary>
        /// <param name="preparation">Caller-supplied POOL_PREPARATION input selecting the preparation for this operation.</param>
        /// <param name="expected">Caller-supplied int input selecting the expected for this operation.</param>
        [TestCase(POOL_PREPARATION.FIRST_USE, 5)] [TestCase(POOL_PREPARATION.EXPLICIT, 1)]
        public void FirstUseAndExplicitPreparationRemainDistinct(POOL_PREPARATION preparation, int expected)
        { _definition.Initial = 5; _definition.Maximum = 5; _definition.Preparation = preparation; Spawn(); Tick(); Assert.That(Counts().Total, Is.EqualTo(expected)); }
        /// <summary>T27: scope close settles preparation with cancellation.</summary>
        [Test] public void CloseCancelsPreparationAndRejectsAdmission()
        {
            _definition.Initial = 10; _definition.Maximum = 10; _service.Register(_definition); var task = _service.PrepareAsync(_definition.Identifier, _scene);
            _service.PrepareForSceneUnload(_scene); Assert.That(task.Result.Code, Is.EqualTo(FORGE_POOL_RESULT.CANCELLED)); Assert.That(_service.TrySpawn(_definition, Request(), out _).Code, Is.EqualTo(FORGE_POOL_RESULT.SCENE_UNLOADING));
            Tick();
            _service.CopySnapshots(_counts);
            Assert.That(_counts, Is.Empty, "A closed scope without stock is removed at the scheduler boundary.");
            _service.ReopenSceneScope(_scene);
            Spawn();
            var reopened = _service.PrepareAsync(_definition.Identifier, _scene);
            Assert.That(reopened, Is.Not.SameAs(task));
            Tick();
            Assert.That(Counts().Total, Is.EqualTo(5));
            Assert.That(reopened.IsCompleted, Is.False);
            Tick();
            Tick();
            Assert.That(reopened.IsCompletedSuccessfully, Is.True);
            Assert.That(reopened.Result.Created, Is.EqualTo(10));
        }
        /// <summary>T29/T30/T32: shrinking honors healthy total floor and does not reclaim active objects.</summary>
        [Test] public void ShrinkRetainsTotalFloorIncludingActiveStock()
        {
            _definition.Initial = 4; _definition.Minimum = 2; _definition.Maximum = 4; _definition.IdleSeconds = 0; _service.Register(_definition);
            _service.PrepareAsync(_definition.Identifier, _scene); Tick(1, 1); var active = Spawn(); Tick(2, 2); Assert.That(Counts().Total, Is.EqualTo(2)); Assert.That(Counts().Active, Is.EqualTo(1)); Assert.That(_service.TryGetInstance(active, out _).Success, Is.True);
        }
        /// <summary>Retires the oldest idle clone even when a younger clone occupies a lower slot index.</summary>
        [Test] public void ShrinkSelectsOldestIdleCloneWhenActiveStockIsMixedIn()
        {
            _definition.Initial = _definition.Minimum = 3;
            _definition.Maximum = 4;
            _definition.IdleSeconds = 10;
            var newer = Spawn();
            var older = Spawn();
            var active = Spawn();
            Spawn();
            Assert.That(_service.TryGetInstance(older, out var olderInstance).Success, Is.True);
            Assert.That(_service.TryGetInstance(newer, out var newerInstance).Success, Is.True);

            Assert.That(_service.TryReturn(older).Success, Is.True);
            Tick(1, 1);
            Assert.That(_service.TryReturn(newer).Success, Is.True);
            Tick(2, 2);
            Tick(12, 12);

            Assert.That(olderInstance == null, Is.True);
            Assert.That(newerInstance != null, Is.True);
            Assert.That(_service.TryGetInstance(active, out _).Success, Is.True);
            var stock = Counts();
            Assert.That((stock.Total, stock.Inactive, stock.ShrinkDestructions), Is.EqualTo((3, 1, 1)));
        }
        /// <summary>T34: completed initial preparation is not restarted after shrink.</summary>
        [Test] public void ShrinkDoesNotOscillateWithPrewarm()
        {
            _definition.Initial = 4; _definition.Maximum = 4; _definition.IdleSeconds = 0; _service.Register(_definition);
            _service.PrepareAsync(_definition.Identifier, _scene);
            for (int frame = 1; frame < 8; frame++) Tick(frame, frame);
            Assert.That(Counts().Total, Is.Zero);
            Assert.That(Counts().Creations, Is.EqualTo(4));

            var lease = Spawn();
            Assert.That(_service.TryReturn(lease).Success, Is.True);
            Tick(8, 8);
            Assert.That(Counts().Active, Is.Zero);
            Assert.That(Counts().Pending, Is.Zero);
            Assert.That(Counts().Creations, Is.EqualTo(5));
        }
        /// <summary>T35: current pool behavior uses immutable snapshots.</summary>
        [Test] public void LiveDefinitionChangesApplyOnlyToFuturePoolLifetimes()
        { Spawn(); _definition.Maximum = 50; _definition.ReturnAfterLifetime = true; _definition.LifetimeSeconds = 0; Tick(); Assert.That(Counts().Maximum, Is.EqualTo(1)); Assert.That(Counts().Active, Is.EqualTo(1)); }
        /// <summary>T36/T37: selected clock controls expiry and zero waits for the scheduler boundary.</summary>
        /// <param name="unscaled">Caller-supplied bool input selecting the unscaled for this operation.</param>
        /// <param name="active">Caller-supplied int input selecting the active for this operation.</param>
        [TestCase(false, 1)] [TestCase(true, 0)]
        public void LifetimeClockRespectsPausedGameplay(bool unscaled, int active)
        { _definition.ReturnAfterLifetime = true; _definition.LifetimeSeconds = 2; _definition.UnscaledLifetime = unscaled; Spawn(); Tick(0, 3); Assert.That(Counts().Active, Is.EqualTo(active)); }
        /// <summary>T37: lifetime zero still returns a successful initial lease.</summary>
        [Test] public void ZeroLifetimeQueuesAfterActivation() { _definition.ReturnAfterLifetime = true; _definition.LifetimeSeconds = 0; var lease = Spawn(); Assert.That(_service.TryGetInstance(lease, out _).Success, Is.True); Tick(); Assert.That(Counts().Pending, Is.EqualTo(1)); Tick(); Assert.That(Counts().Inactive, Is.EqualTo(1)); }
        /// <summary>T44: empty participant sets cannot cause vacuous success.</summary>
        [Test] public void EmptyCompletionIsInvalid() { _definition.ReturnOnCompletion = true; Assert.That(_service.Register(_definition).Success, Is.False); }
        /// <summary>T52: explicit world pose/local scale wins before caller initialization.</summary>
        [Test] public void PoseIsPreparedBeforeInitializer()
        {
            var request = Request(); request.OverrideScale = true; request.Scale = new Vector3(2, 3, 4);
            request.Initialize = (instance, lease) => { Assert.That(instance.activeSelf, Is.False); Assert.That(instance.transform.position, Is.EqualTo(request.Position)); Assert.That(instance.transform.localScale, Is.EqualTo(request.Scale)); };
            Assert.That(_service.TrySpawn(_definition, request, out _).Success, Is.True);
        }
        /// <summary>T70: two-phase adapter ownership remains counted and cancellation prevents late commit.</summary>
        [Test] public void AdapterReservationCancellationRejectsLateCommit()
        {
            _service.Register(_definition); using (var cancellation = new CancellationTokenSource())
            {
                var request = Request(); request.ReservationCancellation = cancellation.Token;
                Assert.That(_service.AcquireInactive(_definition.Identifier, request, out var lease, out var instance).Success, Is.True); Assert.That(instance.activeSelf, Is.False); Assert.That(Counts().Pending, Is.EqualTo(1));
                cancellation.Cancel(); Assert.That(_service.CommitActivation(lease).Code, Is.EqualTo(FORGE_POOL_RESULT.CANCELLED)); Assert.That(_service.CommitActivation(lease).Success, Is.False);
            }
        }
        /// <summary>T70: external return is deferred until exact acknowledgement.</summary>
        [Test] public void AdapterCanDeferReturnWithoutReleasingCapacity()
        {
            var request = Request(); request.LifetimeController = new DeferringController(); _definition.ExternalLifetime = true;
            Assert.That(_service.TrySpawn(_definition, request, out var lease).Success, Is.True);
            Assert.That(_service.TryReturn(lease).Code, Is.EqualTo(FORGE_POOL_RESULT.RETURN_DEFERRED)); Tick(); Assert.That(Counts().Pending, Is.EqualTo(1));
            Assert.That(_service.CompleteDeferredReturn(lease).Success, Is.True); Tick(); Assert.That(Counts().Inactive, Is.EqualTo(1));
        }
        /// <summary>A denied return restores active membership after a nested activation observes the temporary deferral.</summary>
        [Test] public void DeniedReturnRestoresActiveCountAfterNestedActivation()
        {
            _definition.Maximum = 3;
            var controller = new DeferringController { Decision = FORGE_POOL_RETURN_DECISION.DENY };
            var request = Request();
            request.LifetimeController = controller;
            Assert.That(_service.TrySpawn(_definition, request, out var first).Success, Is.True);
            controller.BeforeDecision = () =>
            {
                Spawn();
                Assert.That(Counts().Active, Is.EqualTo(1));
                Assert.That(Counts().PeakActive, Is.EqualTo(1));
            };

            Assert.That(_service.TryReturn(first).Code, Is.EqualTo(FORGE_POOL_RESULT.RETURN_DENIED));
            Assert.That(Counts().Active, Is.EqualTo(2));
            Assert.That(Counts().PeakActive, Is.EqualTo(1));
            Spawn();
            Assert.That(Counts().PeakActive, Is.EqualTo(3));
        }

        /// <summary>T72/T73: explicit asset creation uses unique paths and fresh identities.</summary>
        [Test] public void AuthoringCreatesUniqueAssetsAndKeepsSourcePrefab()
        {
            string prefabPath = AssetDatabase.GetAssetPath(_definition.Prefab); byte[] before = System.IO.File.ReadAllBytes(prefabPath);
            var catalogue = ObjectPoolAuthoring.CreateCatalogue(_folder + "/Catalogue.asset"); var first = ObjectPoolAuthoring.Create(_definition, _folder + "/Pool.asset", catalogue);
            var draft = ObjectPoolAuthoring.Draft(first); try { var second = ObjectPoolAuthoring.Create(draft, _folder + "/Pool.asset", catalogue); Assert.That(second.Identifier, Is.Not.EqualTo(first.Identifier)); Assert.That(AssetDatabase.GetAssetPath(second), Is.Not.EqualTo(AssetDatabase.GetAssetPath(first))); Assert.That(catalogue.Definitions.Length, Is.EqualTo(2)); } finally { Object.DestroyImmediate(draft); }
            Assert.That(System.IO.File.ReadAllBytes(prefabPath), Is.EqualTo(before));
        }
        /// <summary>Preset authoring and identity repair participate in the actual Unity Undo history.</summary>
        [Test] public void PresetAndIdentityRepairCanBeUndone()
        {
            var catalogue = ObjectPoolAuthoring.CreateCatalogue(_folder + "/UndoCatalogue.asset");
            var asset = ObjectPoolAuthoring.Create(_definition, _folder + "/UndoPool.asset", catalogue);
            string original = asset.Identifier;
            Undo.IncrementCurrentGroup(); ObjectPoolAuthoring.RepairIdentifier(asset); Undo.FlushUndoRecordObjects();
            Assert.That(asset.Identifier, Is.Not.EqualTo(original)); Undo.PerformUndo(); Assert.That(asset.Identifier, Is.EqualTo(original));
            Undo.IncrementCurrentGroup(); ObjectPoolAuthoring.ApplyPreset(asset, POOL_PRESET.PROJECTILE_2D); Undo.FlushUndoRecordObjects();
            Assert.That(asset.ReturnAfterLifetime, Is.True); Undo.PerformUndo(); Assert.That(asset.ReturnAfterLifetime, Is.False);
            Assert.That(asset.Prefab, Is.SameAs(_definition.Prefab));
        }
        /// <summary>Triggers reject unsupported fabricated impact filters and invalid tags stay an authoring failure.</summary>
        [Test] public void ContactValidationRejectsUnsupportedFilters()
        {
            _definition.Trigger2D = true; _definition.MinimumImpact = 1;
            Assert.That(_definition.Validate(), Does.Contain("Triggers do not supply impact speed"));
            _definition.Trigger2D = false; _definition.MinimumImpact = 0; _definition.RequiredTag = "GeurtsMissingValidationTag";
            Assert.That(ObjectPoolAuthoring.Validate(_definition), Does.Contain("tag does not exist"));
        }
        /// <summary>T20: simulated exhaustion retires a slot instead of wrapping its generation.</summary>
        [Test] public void ExhaustedGenerationCannotAliasAnOldLease()
        {
            var old = Spawn(); _service.TryReturn(old); Tick();
            var pools = (System.Collections.IList)typeof(ObjectPoolingService).GetField("_pools", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(_service);
            var pool = pools[0]; var slots = (System.Collections.IList)pool.GetType().GetField("Slots", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(pool);
            var slot = slots[0]; slot.GetType().GetField("Generation", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(slot, ulong.MaxValue);
            var replacement = Spawn(); Assert.That(replacement.Slot, Is.Not.EqualTo(old.Slot)); Assert.That(_service.TryReturn(old).Success, Is.False); Assert.That(Counts().Total, Is.EqualTo(1));
        }
        /// <summary>T75: preview ownership cannot escape into a different scene.</summary>
        [Test] public void PreviewCannotTransferOutsideOwnedScene()
        {
            var other = EditorSceneManager.NewPreviewScene();
            try { _definition.Lifetime = POOL_LIFETIME.PERSISTENT; var lease = Spawn(); Assert.That(_service.TryTransferOwner(lease, other).Code, Is.EqualTo(FORGE_POOL_RESULT.INVALID_OWNER_SCENE)); Assert.That(_service.TryGetInstance(lease, out _).Success, Is.True); }
            finally { EditorSceneManager.ClosePreviewScene(other); }
        }
        /// <summary>T61: persistence cannot promise survival below a scene-owned parent.</summary>
        [Test] public void KeepActiveRejectsSceneOwnedParent()
        {
            _definition.Lifetime = POOL_LIFETIME.PERSISTENT; _definition.KeepActiveAcrossScenes = true;
            var parentScene = EditorSceneManager.NewPreviewScene(); var parent = new GameObject("Incompatible parent"); SceneManager.MoveGameObjectToScene(parent, parentScene);
            try { var request = Request(); request.Parent = parent.transform; Assert.That(_service.TrySpawn(_definition, request, out _).Code, Is.EqualTo(FORGE_POOL_RESULT.INVALID_PARENT)); }
            finally { Object.DestroyImmediate(parent); EditorSceneManager.ClosePreviewScene(parentScene); }
        }
        /// <summary>T75: preview close removes only the preview it owns.</summary>
        [Test] public void PreviewFailureAndCloseReleaseOwnedScenes()
        {
            int before = EditorSceneManager.previewSceneCount;
            using (var preview = new ObjectPoolingPreview(_definition)) { Assert.That(preview.Repeat(3).Success, Is.True); Assert.That(preview.Capacity().Success, Is.True); }
            Assert.That(EditorSceneManager.previewSceneCount, Is.EqualTo(before));
            _definition.Identifier = null; Assert.Throws<InvalidOperationException>(() => new ObjectPoolingPreview(_definition)); Assert.That(EditorSceneManager.previewSceneCount, Is.EqualTo(before));
        }
        /// <summary>Records exact lifetime cancellation so tests can detect duplicate cleanup.</summary>
        private sealed class CountingController : IForgePoolLifetimeController
        {
            public int Cancellations;
            public ForgePoolLease Cancelled;
            /// <summary>Defers return until the test or service releases the lease.</summary>
            /// <param name="lease">The requested lease.</param>
            /// <param name="reason">The cause of the attempted return.</param>
            /// <returns>The deferred decision.</returns>
            public FORGE_POOL_RETURN_DECISION RequestReturn(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason) => FORGE_POOL_RETURN_DECISION.DEFER;
            /// <summary>Records the notified lease and increments the cancellation count.</summary>
            /// <param name="lease">The lease whose ownership ended.</param>
            public void Cancel(ForgePoolLease lease) { Cancellations++; Cancelled = lease; }
        }
        /// <summary>Neutral participants receive ordered lifecycle calls and only genuine completion or failure causes return.</summary>
        /// <param name="state">Caller-supplied FORGE_POOL_COMPLETION_STATE input selecting the state for this operation.</param>
        /// <param name="returns">Caller-supplied bool input selecting the returns for this operation.</param>
        [TestCase(FORGE_POOL_COMPLETION_STATE.WAITING_TO_START, false)]
        [TestCase(FORGE_POOL_COMPLETION_STATE.RUNNING, false)]
        [TestCase(FORGE_POOL_COMPLETION_STATE.PAUSED, false)]
        [TestCase(FORGE_POOL_COMPLETION_STATE.COMPLETED, true)]
        [TestCase(FORGE_POOL_COMPLETION_STATE.FAILED, true)]
        [TestCase((FORGE_POOL_COMPLETION_STATE)999, true)]
        public void NeutralCompletionHonoursLifecycleAndState(FORGE_POOL_COMPLETION_STATE state, bool returns)
        {
            string path = AssetDatabase.GetAssetPath(_definition.Prefab);
            var contents = PrefabUtility.LoadPrefabContents(path);
            try { contents.AddComponent<NeutralPoolTestHook>(); PrefabUtility.SaveAsPrefabAsset(contents, path); }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
            _definition.Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var authored = _definition.Prefab.GetComponent<NeutralPoolTestHook>();
            _definition.ReturnOnCompletion = true;
            _definition.CompletionSources = new MonoBehaviour[] { authored };
            _definition.OrderedHooks = new MonoBehaviour[] { authored };
            Assert.That(_definition.Validate(), Is.Empty);
            var lease = Spawn(); _service.TryGetInstance(lease, out var instance);
            var hook = instance.GetComponent<NeutralPoolTestHook>();
            Assert.That(hook.Prepared, Is.EqualTo(1)); Assert.That(hook.Spawned, Is.EqualTo(1));
            hook.State = state; Tick(); Tick();
            Assert.That(_service.TryGetInstance(lease, out _).Success, Is.EqualTo(!returns));
            Assert.That(hook.Returned, Is.EqualTo(returns ? 1 : 0));
        }
        /// <summary>Injects a return decision and can exercise reentry before the decision is applied.</summary>
        private sealed class DeferringController : IForgePoolLifetimeController
        {
            internal FORGE_POOL_RETURN_DECISION Decision = FORGE_POOL_RETURN_DECISION.DEFER;
            internal Action BeforeDecision;

            /// <summary>Runs the optional fixture callback while the lease is temporarily deferred.</summary>
            /// <param name="lease">The lease for the requested return.</param>
            /// <param name="reason">The caller's reason for returning the lease.</param>
            /// <returns>The decision configured by the fixture.</returns>
            public FORGE_POOL_RETURN_DECISION RequestReturn(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason)
            {
                BeforeDecision?.Invoke();
                return Decision;
            }

            /// <summary>Accepts release of this fixture's ownership without additional cleanup.</summary>
            /// <param name="lease">The lease being cancelled by the pool.</param>
            public void Cancel(ForgePoolLease lease) { }
        }
    }
}

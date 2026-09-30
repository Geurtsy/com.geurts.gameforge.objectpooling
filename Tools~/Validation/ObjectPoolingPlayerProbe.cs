// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Geurts.GameForge.God;
using Geurts.GameForge.ObjectPooling;
using Geurts.GameForge.SceneLoading;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Profiling;

/// <summary>Explicitly imported isolated fixture; never installed into a consumer project automatically.</summary>
public sealed class ObjectPoolingPlayerProbe : MonoBehaviour
{
    [SerializeField, Tooltip("Asset fixture built through Unity Editor APIs.")] private ObjectPoolObject _general;
    [SerializeField, Tooltip("Particle/audio compatibility fixture.")] private ObjectPoolObject _effect;
    [SerializeField, Tooltip("2D contact fixture.")] private ObjectPoolObject _physics2D;
    [SerializeField, Tooltip("3D contact fixture.")] private ObjectPoolObject _physics3D;
    [SerializeField, Tooltip("2D impact threshold fixture.")] private ObjectPoolObject _collision2D;
    [SerializeField, Tooltip("3D impact threshold fixture.")] private ObjectPoolObject _collision3D;
    [SerializeField, Tooltip("Physics, child transform and trail reset fixture.")] private ObjectPoolObject _reset;
    private readonly List<ForgePoolSnapshot> _snapshots = new List<ForgePoolSnapshot>();
    private readonly List<string> _results = new List<string>();
    private ObjectPoolingService _service;
    private int _checks;
    private string _report;
    public static bool Complete { get; private set; }
    public static string Failure { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetState() { Complete = false; Failure = null; }
    private IEnumerator Start()
    {
        _report = FindArgument("-poolReport") ?? Path.Combine(Application.persistentDataPath, "ObjectPoolingProbe.txt");
        var work = Run();
        while (true)
        {
            bool next;
            try { next = work.MoveNext(); }
            catch (Exception error) { Failure = error.ToString(); Finish(false); yield break; }
            if (!next) break;
            yield return work.Current;
        }
        Finish(true);
    }
    private IEnumerator Run()
    {
        yield return null;
        Check(ObjectPoolingRuntime.Service != null, "God discovers and publishes the stripped pooling provider");
        _service = ObjectPoolingRuntime.Service as ObjectPoolingService;
        Check(_service != null, "Published provider is usable");
        var request = new ForgePoolSpawnRequest(gameObject.scene, Vector3.zero, Quaternion.identity);
        long calibrationBefore = GC.GetAllocatedBytesForCurrentThread();
        var calibrationRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "GC.Alloc", 1024, ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
        var knownAllocation = new byte[4096]; GC.KeepAlive(knownAllocation);
        calibrationRecorder.Stop();
        bool managedCounterValid = GC.GetAllocatedBytesForCurrentThread() - calibrationBefore >= 4096;
        bool allocationMarkersValid = calibrationRecorder.Valid && calibrationRecorder.Count > 0;
        _results.Add("Allocation calibration: managed-byte counter=" + managedCounterValid + "; GC.Alloc marker=" + allocationMarkersValid + "; positive-control samples=" + calibrationRecorder.Count);
        calibrationRecorder.Dispose();
        long coldBefore = GC.GetAllocatedBytesForCurrentThread(); long coldStart = System.Diagnostics.Stopwatch.GetTimestamp();
        var coldResult = _service.TrySpawn(_general, request, out var old);
        double coldMilliseconds = (System.Diagnostics.Stopwatch.GetTimestamp() - coldStart) * 1000d / System.Diagnostics.Stopwatch.Frequency;
        long coldBytes = GC.GetAllocatedBytesForCurrentThread() - coldBefore;
        Check(coldResult.Success, "First spawn");
        _results.Add("Cold scope/clone/first activation: " + (managedCounterValid ? coldBytes + " managed bytes" : "managed-byte counter unavailable") + "; " + coldMilliseconds.ToString("F3") + " ms; includes binding and hook initialization.");
        Check(_service.TryGetInstance(old, out var original).Success, "Resolve live lease");
        var lifecycle = original.GetComponent<PoolProbeLifecycle>(); Check(lifecycle.AwakeSawPrepared, "Explicit pool preparation precedes first native Awake");
        Check(_service.TryReturn(old).Success, "Return accepted");
        Check(!_service.TrySpawn(_general, request, out _).Success, "Return does not immediately release capacity");
        yield return null; yield return null;
        Check(_service.TrySpawn(_general, request, out var current).Success, "Next-frame reuse");
        _service.TryGetInstance(current, out var reused); Check(reused == original, "Same Unity clone reused");
        Check(lifecycle.Initializations == 1 && lifecycle.Preparations == 2, "Initialization occurs once and preparation repeats");
        Check(!_service.TryReturn(old).Success && _service.TryGetInstance(current, out _).Success, "Old generation cannot return new lease");
        _service.TryReturn(current); yield return null; yield return null;
        PoolProbeLifecycle.ReturnOnEnable = true;
        Check(_service.TrySpawn(_general, request, out _).Code == FORGE_POOL_RESULT.RETURNED_DURING_SPAWN, "Native OnEnable return cannot escape as successful spawn");
        PoolProbeLifecycle.ReturnOnEnable = false; yield return null; yield return null;

        // Measure only warmed bookkeeping. Explicitly advance scheduler boundaries, excluding coroutine allocations.
        _service.Tick(Time.frameCount + 10, Time.timeAsDouble, Time.unscaledTimeAsDouble);
        var warmRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "GC.Alloc", 1024, ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
        long before = GC.GetAllocatedBytesForCurrentThread(); long start = System.Diagnostics.Stopwatch.GetTimestamp();
        int cycles = 10000; int frame = Time.frameCount + 11;
        for (int i = 0; i < cycles; i++)
        {
            if (!_service.TrySpawn(_general, request, out var lease).Success) throw new Exception("Measured spawn failed");
            if (!_service.TryReturn(lease).Success) throw new Exception("Measured return failed");
            _service.Tick(frame++, Time.timeAsDouble, Time.unscaledTimeAsDouble);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before; warmRecorder.Stop(); int allocationSamples = warmRecorder.Count; warmRecorder.Dispose();
        double milliseconds = (System.Diagnostics.Stopwatch.GetTimestamp() - start) * 1000d / System.Diagnostics.Stopwatch.Frequency;
        _results.Add("Warm core 10000 cycles: " + (managedCounterValid ? allocated + " managed bytes" : "managed-byte counter unavailable") + "; " + (allocationMarkersValid ? allocationSamples + " GC.Alloc samples" : "GC.Alloc marker unavailable") + "; " + milliseconds.ToString("F3") + " ms. Scheduler advanced explicitly; excludes native frame/physics work.");
        if (allocationMarkersValid) Check(allocationSamples == 0, "Warm core allocation target using calibrated GC.Alloc marker");
        else if (managedCounterValid) Check(allocated == 0, "Warm core allocation target using calibrated managed-byte counter");
        else _results.Add("UNVERIFIED allocation target: this player exposes neither calibrated allocation instrument; use a Development player capture.");
        // Restore a fresh service rather than letting synthetic frame values affect engine-driven rules.
        BrickHost.Current.SetEnabled(ObjectPoolingBrick.PackageId, false); yield return null;
        Check(ObjectPoolingRuntime.Service == null, "Disable withdraws provider");
        BrickHost.Current.SetEnabled(ObjectPoolingBrick.PackageId, true); yield return null;
        _service = (ObjectPoolingService)ObjectPoolingRuntime.Service;
        Check(!_service.TryReturn(current).Success, "New epoch rejects previous lease");

        foreach (int capacity in new[] { 100, 1000 })
        {
            var definition = Instantiate(_general); definition.Identifier = Guid.NewGuid().ToString("N"); definition.Maximum = capacity; definition.Initial = capacity; definition.Minimum = 0; definition.Shrink = false;
            int preparationFrame = Time.frameCount; double preparationStart = Time.realtimeSinceStartupAsDouble;
            _service.Register(definition); var preparation = _service.PrepareAsync(definition.Identifier, gameObject.scene);
            float deadline = Time.realtimeSinceStartup + 60;
            while (!preparation.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
            Check(preparation.IsCompleted && preparation.Result.Success, "Spread prewarm capacity " + capacity);
            _results.Add("Prepared workload " + capacity + ": created=" + preparation.Result.Created + "; frames=" + (Time.frameCount - preparationFrame) + "; elapsed_ms=" + ((Time.realtimeSinceStartupAsDouble - preparationStart) * 1000).ToString("F3") + "; shared budget=4 creations/2ms.");
            Destroy(definition);
        }

        // Real particle completion plus owned AudioSource pause compatibility.
        Check(_service.TrySpawn(_effect, request, out var effect).Success, "Particle and audio effect spawned");
        _service.TryGetInstance(effect, out var effectObject);
        var audio = effectObject.GetComponent<ObjectPoolAudioSourceCompatibility>();
        Check(audio.Pause(effect), "Owned AudioSource pause accepted");
        yield return new WaitForSecondsRealtime(0.35f);
        Check(_service.TryGetInstance(effect, out _).Success, "All-completion waits for paused audio after particles finish");
        Check(audio.Resume(effect), "Owned AudioSource resumes");
        float effectDeadline = Time.realtimeSinceStartup + 5;
        while (_service.TryGetInstance(effect, out _).Success && Time.realtimeSinceStartup < effectDeadline) yield return null;
        Check(!_service.TryGetInstance(effect, out _).Success, "Real observed effect completion returns lease");
        yield return null; yield return null;
        Check(!audio.Play(effect), "Returned audio lease cannot restart inactive playback");

        // Real physics triggers, one per supported family, after disallowed layer filtering.
        foreach (var definition in new[] { _physics2D, _physics3D })
        {
            request.Position = new Vector3(0, 0, 0);
            Check(_service.TrySpawn(definition, request, out var lease).Success, "Physics fixture spawned: " + definition.DisplayName);
            var target = new GameObject("Contact target"); target.layer = 9;
            if (definition.Trigger2D) target.AddComponent<BoxCollider2D>(); else target.AddComponent<BoxCollider>();
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            Check(_service.TryGetInstance(lease, out _).Success, "Disallowed contact ignored");
            target.transform.position = new Vector3(20, 0, 0); yield return new WaitForFixedUpdate();
            target.layer = 8; target.transform.position = Vector3.zero;
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); yield return null;
            Check(!_service.TryGetInstance(lease, out _).Success, "Allowed real trigger returned lease"); Destroy(target);
        }

        // Physical collision callbacks exercise real relative speed instead of fabricated trigger impact values.
        foreach (var definition in new[] { _collision2D, _collision3D })
        {
            request.Position = new Vector3(-2, 0, 0);
            Check(_service.TrySpawn(definition, request, out var lease).Success, "Collision fixture spawned: " + definition.DisplayName);
            _service.TryGetInstance(lease, out var instance);
            var target = new GameObject("Impact target"); target.layer = 8;
            if (definition.Collision2D) { target.AddComponent<BoxCollider2D>(); instance.GetComponent<Rigidbody2D>().linearVelocity = Vector2.right; }
            else { target.AddComponent<BoxCollider>(); instance.GetComponent<Rigidbody>().linearVelocity = Vector3.right; }
            yield return new WaitForSeconds(1.6f);
            Check(_service.TryGetInstance(lease, out _).Success, "Low impact preserves lease: " + definition.DisplayName);
            if (definition.Collision2D) { var body = instance.GetComponent<Rigidbody2D>(); body.position = new Vector2(-3, 0); body.linearVelocity = Vector2.zero; }
            else { var body = instance.GetComponent<Rigidbody>(); body.position = new Vector3(-3, 0, 0); body.linearVelocity = Vector3.zero; }
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            if (definition.Collision2D) instance.GetComponent<Rigidbody2D>().linearVelocity = Vector2.right * 10;
            else instance.GetComponent<Rigidbody>().linearVelocity = Vector3.right * 10;
            float contactDeadline = Time.realtimeSinceStartup + 3;
            while (_service.TryGetInstance(lease, out _).Success && Time.realtimeSinceStartup < contactDeadline) yield return null;
            Check(!_service.TryGetInstance(lease, out _).Success, "Above-threshold physical impact returns: " + definition.DisplayName);
            Destroy(target); yield return null; yield return null;
        }

        request.Position = new Vector3(50, 0, 0);
        Check(_service.TrySpawn(_reset, request, out var resetLease).Success, "Reset fixture spawned");
        _service.TryGetInstance(resetLease, out var resetClone); var resetBody = resetClone.GetComponent<Rigidbody>(); var child = resetClone.transform.GetChild(0); var resetBody2 = child.GetComponent<Rigidbody2D>();
        resetBody.linearVelocity = new Vector3(4, 5, 6); resetBody.angularVelocity = Vector3.one;
        resetBody2.linearVelocity = new Vector2(3, 2); resetBody2.angularVelocity = 25;
        child.localPosition = Vector3.one * 5; child.localScale = Vector3.one * 2; child.gameObject.SetActive(false);
        _service.TryReturn(resetLease); yield return null; yield return null;
        Check(_service.TrySpawn(_reset, request, out var resetAgain).Success, "Reset clone reacquired");
        _service.TryGetInstance(resetAgain, out var resetReuse);
        Check(resetReuse == resetClone && child.localPosition == Vector3.up && child.localScale == Vector3.one && child.gameObject.activeSelf, "Selected child pose and activity restored on the same clone");
        Check(resetBody.linearVelocity == Vector3.zero && resetBody.angularVelocity == Vector3.zero && resetBody2.linearVelocity == Vector2.zero && resetBody2.angularVelocity == 0, "3D and kinematic 2D motion reset before activation");
        Check(!resetBody.isKinematic && resetBody.constraints == RigidbodyConstraints.FreezeRotationX && Mathf.Approximately(resetBody.linearDamping, .3f) && Mathf.Approximately(resetBody.angularDamping, .7f) && resetBody2.bodyType == RigidbodyType2D.Kinematic, "Reset preserves authored body modes, damping and constraints");
        Check(child.GetComponent<TrailRenderer>().positionCount == 0, "Trail geometry cleared on reuse");
        _service.TryReturn(resetAgain); yield return null; yield return null;

        // Uncoordinated teardown invalidates stale leases; persistent stock is reconstructed safely.
        var rawDefinition = Instantiate(_general); rawDefinition.Identifier = Guid.NewGuid().ToString("N"); rawDefinition.Lifetime = POOL_LIFETIME.PERSISTENT;
        var rawScene = SceneManager.CreateScene("Raw unload"); request.Owner = rawScene;
        Check(_service.TrySpawn(rawDefinition, request, out var rawLease).Success, "Raw unload fixture spawned");
        yield return SceneManager.UnloadSceneAsync(rawScene); yield return null; yield return null;
        Check(!_service.TryGetInstance(rawLease, out _).Success, "Raw native unload invalidates destroyed active lease");
        request.Owner = gameObject.scene; Check(_service.TrySpawn(rawDefinition, request, out var rebuilt).Success, "Persistent pool safely reconstructs after raw unload");
        _service.TryReturn(rebuilt); Destroy(rawDefinition); yield return null; yield return null;

        // Independent scene scopes and persistent keep-active behavior use real native scene unloading.
        const string readinessPath = "Assets/_Project/Scenes/Test/SCN_DevPlayground.unity";
        yield return SceneManager.LoadSceneAsync(readinessPath, LoadSceneMode.Additive);
        var sceneA = SceneManager.GetSceneByPath(readinessPath); var sceneB = SceneManager.CreateScene("Pooling B");
        var readiness = new SceneReadinessRegistry(); var preparationTask = readiness.PrepareAsync(readinessPath, default);
        Check(!preparationTask.IsCompleted, "Scene Loading waits for required explicit preparation");
        while (!preparationTask.IsCompleted) yield return null;
        Check(preparationTask.IsCompletedSuccessfully, "Scene Loading required readiness completes from real pooling work");
        request = new ForgePoolSpawnRequest(sceneA, Vector3.zero, Quaternion.identity);
        Check(_service.TrySpawn(_general, request, out var sceneLease).Success, "Scene-local A spawn");
        request.Owner = sceneB; Check(_service.TrySpawn(_general, request, out var otherSceneLease).Success, "Independent scene-local B capacity");
        var backend = new UnitySceneBackend("Assets/_Project/Scenes/Boot/SCN_BigBang.unity");
        var unload = backend.UnloadAsync(readinessPath, default); while (!unload.IsCompleted) yield return null;
        Check(unload.IsCompletedSuccessfully, "Scene Loading invokes pre-unload cooperation before native teardown");
        Check(!_service.TryGetInstance(sceneLease, out _).Success && _service.TryGetInstance(otherSceneLease, out _).Success, "Unloading A preserves B");
        var persistent = Instantiate(_general); persistent.Identifier = Guid.NewGuid().ToString("N"); persistent.Lifetime = POOL_LIFETIME.PERSISTENT;
        request.Owner = sceneB; Check(_service.TrySpawn(persistent, request, out var persistentLease).Success, "Persistent default active spawn");
        _service.TryGetInstance(persistentLease, out var persistentObject);
        Check(_service.PrepareForSceneUnload(sceneB).Success, "Persistent pre-unload return");
        yield return SceneManager.UnloadSceneAsync(sceneB); yield return null;
        request.Owner = gameObject.scene; Check(_service.TrySpawn(persistent, request, out var retained).Success, "Persistent stock retained");
        _service.TryGetInstance(retained, out var retainedObject); Check(persistentObject == retainedObject, "Coordinated unload preserved the actual clone");
        _service.TryReturn(retained); Destroy(persistent);
        var transferDefinition = Instantiate(_general); transferDefinition.Identifier = Guid.NewGuid().ToString("N"); transferDefinition.Lifetime = POOL_LIFETIME.PERSISTENT;
        var oldOwner = SceneManager.CreateScene("Transfer old"); var newOwner = SceneManager.CreateScene("Transfer new"); request.Owner = oldOwner;
        Check(_service.TrySpawn(transferDefinition, request, out var transferred).Success, "Persistent transfer fixture spawned");
        Check(_service.TryTransferOwner(transferred, newOwner).Success, "Explicit persistent owner transfer succeeds");
        _service.PrepareForSceneUnload(oldOwner); yield return SceneManager.UnloadSceneAsync(oldOwner);
        Check(_service.TryGetInstance(transferred, out _).Success, "Old owner unload leaves transferred lease usable");
        _service.PrepareForSceneUnload(newOwner); yield return SceneManager.UnloadSceneAsync(newOwner);
        Check(!_service.TryGetInstance(transferred, out _).Success, "New owner unload returns transferred lease"); Destroy(transferDefinition);
        var keep = Instantiate(_general); keep.Identifier = Guid.NewGuid().ToString("N"); keep.Lifetime = POOL_LIFETIME.PERSISTENT; keep.KeepActiveAcrossScenes = true;
        var sceneC = SceneManager.CreateScene("Pooling C"); request.Owner = sceneC;
        Check(_service.TrySpawn(keep, request, out var kept).Success, "Keep-active spawn"); _service.PrepareForSceneUnload(sceneC); yield return SceneManager.UnloadSceneAsync(sceneC);
        Check(_service.TryGetInstance(kept, out _).Success, "Keep-active clone survives owner unload"); _service.TryReturn(kept); Destroy(keep);
        yield return null; yield return null;
        Check(ObjectPoolingRuntime.Validate().StartsWith("Pass:"), "Final ownership health");
    }
    private void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); _checks++; _results.Add("PASS " + message); }
    private void Finish(bool success)
    {
        Complete = true;
        _results.Insert(0, (success ? "PASS" : "FAIL") + " checks=" + _checks + " Unity=" + Application.unityVersion + " platform=" + Application.platform + " CPU=" + SystemInfo.processorType + " OS=" + SystemInfo.operatingSystem);
        if (!success) _results.Add(Failure);
        Directory.CreateDirectory(Path.GetDirectoryName(_report)); File.WriteAllLines(_report, _results);
        ForgeLog.Info("Object pooling validation " + (success ? "passed" : "failed") + ": " + _report, FORGE_AUDIENCE.DEVELOPER, this, "Object Pooling");
#if !UNITY_EDITOR
        Application.Quit(success ? 0 : 1);
#endif
    }
    private static string FindArgument(string name) { string[] args = Environment.GetCommandLineArgs(); for (int i = 0; i + 1 < args.Length; i++) if (args[i] == name) return args[i + 1]; return null; }
}

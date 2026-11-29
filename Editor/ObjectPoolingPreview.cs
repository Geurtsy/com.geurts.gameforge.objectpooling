// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Geurts.GameForge.ObjectPooling.Editor
{
    /// <summary>Explicit bounded lifecycle preview in a separate preview scene, with deterministic cleanup.</summary>
    public sealed class ObjectPoolingPreview : IDisposable
    {
        private readonly Scene _scene;
        private readonly ObjectPoolingService _service;
        private readonly ObjectPoolObject _definition;
        private ForgePoolLease _lease;
        private int _frame;
        private bool _disposed;
        /// <summary>Shared read-only admission checks, also used before window preview actions.</summary>
        /// <param name="definition">Caller-supplied ObjectPoolObject input selecting the definition for this operation.</param>
        /// <returns>An actionable invalid-input reason, or an empty string/null for supported values as defined by this owner.</returns>
        public static string ValidateDefinition(ObjectPoolObject definition)
        {
            if (Application.isPlaying) return "Preview is available outside Play Mode.";
            string error = ObjectPoolAuthoring.Validate(definition); if (error.Length != 0) return error;
            foreach (var component in definition.Prefab.GetComponentsInChildren<MonoBehaviour>(true))
                if (component is IPoolLifecycle) return "This prefab has custom lifecycle/audio hooks. Use the isolated Play Mode test workflow for code with side effects.";
            if (definition.Prefab.GetComponentsInChildren<AudioSource>(true).Length > 0) return "Audio preview requires the explicit isolated Play Mode test workflow.";
            return "";
        }
        /// <summary>Creates isolated preview resources only after explicit user selection.</summary>
        public ObjectPoolingPreview(ObjectPoolObject definition)
        {
            string error = ValidateDefinition(definition); if (error.Length != 0) throw new InvalidOperationException(error);
            _scene = EditorSceneManager.NewPreviewScene(); _definition = definition;
            try { _service = new ObjectPoolingService(new ObjectPoolingSettings(), _scene); var result = _service.Register(definition); if (!result.Success) throw new InvalidOperationException(result.Message); }
            catch { _service?.Dispose(); EditorSceneManager.ClosePreviewScene(_scene); throw; }
            AssemblyReloadEvents.beforeAssemblyReload += Dispose; EditorApplication.playModeStateChanged += PlayModeChanged;
        }
        /// <summary>Spawns one preview object at the origin and returns the real result.</summary>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult Spawn() => _service.TrySpawn(_definition.Identifier, new ForgePoolSpawnRequest(_scene, Vector3.zero, Quaternion.identity), out _lease);
        /// <summary>Returns the current captured preview lease and advances its documented safe boundary.</summary>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult Return() { var result = _service.TryReturn(_lease); _service.Tick(++_frame, _frame, _frame); return result; }
        /// <summary>Runs at most 1000 reuse cycles with explicit frame boundaries.</summary>
        /// <param name="cycles">Caller-supplied int input selecting the cycles for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult Repeat(int cycles)
        { if (cycles < 1 || cycles > 1000) throw new ArgumentOutOfRangeException(nameof(cycles)); for (int i = 0; i < cycles; i++) { var result = Spawn(); if (!result.Success) return result; result = Return(); if (!result.Success) return result; } return default; }
        /// <summary>Exercises the authored cap up to 1000 instances, then returns every captured test lease.</summary>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgePoolResult Capacity()
        {
            if (_definition.Maximum > 1000) return new ForgePoolResult(FORGE_POOL_RESULT.UNSUPPORTED_CONFIGURATION, "Preview capacity is bounded to 1000; use the isolated player fixture for larger tests.");
            var leases = new System.Collections.Generic.List<ForgePoolLease>();
            try
            {
                for (int i = 0; i < _definition.Maximum; i++) { var result = _service.TrySpawn(_definition.Identifier, new ForgePoolSpawnRequest(_scene, Vector3.zero, Quaternion.identity), out var lease); if (!result.Success) return result; leases.Add(lease); }
                var overflow = _service.TrySpawn(_definition.Identifier, new ForgePoolSpawnRequest(_scene, Vector3.zero, Quaternion.identity), out _);
                return overflow.Code == FORGE_POOL_RESULT.CAPACITY_REACHED ? default : new ForgePoolResult(FORGE_POOL_RESULT.PREPARATION_FAILED, "Capacity admission did not reject overflow.");
            }
            finally { foreach (var lease in leases) _service.TryReturn(lease); _service.Tick(++_frame, _frame, _frame); }
        }
        /// <summary>Disposes the isolated preview when Unity transitions between Edit Mode and Play Mode.</summary>
        /// <param name="state">The transition reported by Unity.</param>
        private void PlayModeChanged(PlayModeStateChange state) { Dispose(); }
        /// <summary>Disposes only resources owned by this preview.</summary>
        public void Dispose() { if (_disposed) return; _disposed = true; AssemblyReloadEvents.beforeAssemblyReload -= Dispose; EditorApplication.playModeStateChanged -= PlayModeChanged; _service.Dispose(); EditorSceneManager.ClosePreviewScene(_scene); }
    }
}

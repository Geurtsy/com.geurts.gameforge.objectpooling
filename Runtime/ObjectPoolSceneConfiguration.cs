// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling
{
    /// <summary>Explicit scene-owned definitions; missing required pooling fails readiness instead of silently revealing gameplay.</summary>
    public sealed class ObjectPoolSceneConfiguration : MonoBehaviour, IForgePoolScenePreparation
    {
        [SerializeField, ForgeSection("Scene Pools"), BoxGroup("Scene Pools/Values", false), Tooltip("Definitions used by this loaded scene. Repeated references share one scope and preparation producer.")]
        private ObjectPoolObject[] _definitions = Array.Empty<ObjectPoolObject>();
        private Action _unsubscribe;
        private CancellationTokenSource _lifetime;
        private ObjectPoolingService _bound;
        public ObjectPoolObject[] Definitions => _definitions;
        public bool RequiresBlockingPreparation
        { get { foreach (var definition in _definitions) if (definition && definition.BlockReadiness) return true; return false; } }

        /// <summary>Attaches the active scene configuration to the running brick host during play.</summary>
        private void OnEnable() { if (Application.isPlaying) Bind(); }
        /// <summary>Detaches the capability listener and cancels this configuration's pending preparation.</summary>
        private void OnDisable() { _unsubscribe?.Invoke(); _unsubscribe = null; _lifetime?.Cancel(); _lifetime?.Dispose(); _lifetime = null; _bound = null; }
        /// <summary>Attaches already-enabled scene configurations when the pooling provider starts.</summary>
        internal static void RebindExisting()
        {
            foreach (var configuration in UnityEngine.Object.FindObjectsByType<ObjectPoolSceneConfiguration>(FindObjectsInactive.Exclude)) configuration.Bind();
        }
        /// <summary>Replaces the capability subscription and synchronizes the current provider.</summary>
        private void Bind()
        {
            _unsubscribe?.Invoke(); _unsubscribe = null;
            if (BrickHost.Current != null) _unsubscribe = BrickHost.Current.Subscribe<CapabilityChanged>(OnCapabilityChanged);
            BindProvider();
        }
        /// <summary>Rebinds the configuration when the pooling capability changes.</summary>
        /// <param name="change">A capability change announced by the brick host.</param>
        private void OnCapabilityChanged(CapabilityChanged change) { if (change.Contract == typeof(IForgeObjectPooling)) BindProvider(); }
        /// <summary>Cancels the old provider's work, registers scene definitions and starts eligible owner preparation.</summary>
        private void BindProvider()
        {
            var provider = ObjectPoolingRuntime.Service as ObjectPoolingService;
            if (ReferenceEquals(provider, _bound)) return;
            _lifetime?.Cancel(); _lifetime?.Dispose(); _lifetime = new CancellationTokenSource(); _bound = provider;
            if (_bound == null || !isActiveAndEnabled) return;
            foreach (var definition in _definitions)
            {
                var result = _bound.Register(definition);
                if (!result.Success) { Report(result); continue; }
                if (definition.Preparation == POOL_PREPARATION.OWNER_ACTIVATION) Observe(_bound.PrepareAsync(definition.Identifier, gameObject.scene, _lifetime.Token));
            }
        }
        /// <summary>Observes automatic preparation so failure is reported and a normal cancellation stays quiet.</summary>
        /// <param name="task">The preparation result owned by the active configuration.</param>
        private static async void Observe(Task<ForgePoolResult> task)
        { try { var result = await task; if (!result.Success && result.Code != FORGE_POOL_RESULT.CANCELLED) Report(result); } catch (Exception error) { ForgeLog.Exception(error, null, "Object Pooling"); } }
        /// <summary>Sends structured preparation or registration failures to Forge Diagnostics.</summary>
        /// <param name="result">The failure to report.</param>
        private static void Report(ForgePoolResult result) => ForgeLog.Warning(result.Code + ": " + result.Message, FORGE_AUDIENCE.DEVELOPER, null, "Object Pooling");

        /// <summary>Awaits the same deduplicated operations as owner activation, respecting this component's lifetime.</summary>
        /// <param name="cancellationToken">Caller-owned cancellation token; already completed changes retain their documented ownership.</param>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        public async Task<ForgePoolResult> PreparePoolsAsync(CancellationToken cancellationToken)
        {
            if (!isActiveAndEnabled) return new ForgePoolResult(FORGE_POOL_RESULT.CANCELLED);
            BindProvider();
            if (_bound == null) return new ForgePoolResult(FORGE_POOL_RESULT.SERVICE_UNAVAILABLE, "This scene requires Object Pooling. Enable the brick before retrying readiness.");
            var provider = _bound;
            using (var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime.Token))
            {
                foreach (var definition in _definitions)
                {
                    if (!definition || !definition.BlockReadiness) continue;
                    var result = provider.Register(definition); if (!result.Success) return result;
                    result = await provider.PrepareAsync(definition.Identifier, gameObject.scene, linked.Token); if (!result.Success) return result;
                }
                return linked.IsCancellationRequested ? new ForgePoolResult(FORGE_POOL_RESULT.CANCELLED) : default;
            }
        }
    }
}

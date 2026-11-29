// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections.Generic;
using Geurts.GameForge.God;
using QFSW.QC;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling
{
    /// <summary>Resolves God's current capability for every call; never retains a stopped provider.</summary>
    public static class ObjectPoolingRuntime
    {
        public static IForgeObjectPooling Service => BrickHost.Current != null && BrickHost.Current.TryGet<IForgeObjectPooling>(out var service) ? service : null;
        /// <summary>Uses explicit asset registration without introducing a second service registry.</summary>
        /// <param name="definition">Caller-supplied ObjectPoolObject input selecting the definition for this operation.</param>
        /// <param name="request">Explicit selected inputs and arguments for this operation; no implicit project-wide scope is added.</param>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgePoolResult TrySpawn(ObjectPoolObject definition, in ForgePoolSpawnRequest request, out ForgePoolLease lease)
        { lease = default; return Service is ObjectPoolingService provider ? provider.TrySpawn(definition, request, out lease) : new ForgePoolResult(FORGE_POOL_RESULT.SERVICE_UNAVAILABLE); }
        /// <summary>Returns exactly the caller's captured generation.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <param name="reason">Actionable explanation returned to the caller when the requested capability cannot proceed.</param>
        /// <returns>The ForgePoolResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgePoolResult TryReturn(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason = FORGE_POOL_RETURN_REASON.EXPLICIT)
            => Service?.TryReturn(lease, reason) ?? new ForgePoolResult(FORGE_POOL_RESULT.SERVICE_UNAVAILABLE);
        /// <summary>Reports real counters, allocating text only for an explicit inspection request.</summary>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        [Command("GeurtsGameForge.ObjectPooling.List", "Lists actual local pool counts. Requires an active Diagnostics command-policy provider.")]
        [ForgeCommand(FORGE_AUDIENCE.DEVELOPER)]
        public static string Describe()
        {
            var service = Service; if (service == null) return "Unavailable. Enable Object Pooling and enter Play Mode.";
            var snapshots = new List<ForgePoolSnapshot>(); var result = service.CopySnapshots(snapshots); if (!result.Success) return result.Code.ToString();
            var text = new System.Text.StringBuilder();
            foreach (var value in snapshots) text.AppendLine(value.Name + ": active " + value.Active + ", inactive " + value.Inactive + ", pending " + value.Pending + ", total " + value.Total + "/" + value.Maximum + ". " + value.LastFailure);
            return snapshots.Count == 0 ? "Running. No pool scopes have been requested." : text.ToString();
        }
        /// <summary>Explains the read-only command and deferred-return boundary.</summary>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        [Command("GeurtsGameForge.ObjectPooling.Help", "Explains local pooling inspection and the safe reuse boundary.")]
        [ForgeCommand(FORGE_AUDIENCE.DEVELOPER)]
        public static string Help() => "GeurtsGameForge.ObjectPooling.List\n  Developer; read-only counts.\nGeurtsGameForge.ObjectPooling.Describe\n  Developer; definition identifier.\nGeurtsGameForge.ObjectPooling.Validate\n  Developer; read-only ownership checks.\nAccepted return becomes reusable no earlier than the next frame. Without Diagnostics command policy, use Editor inspection or the code API.";
        /// <summary>Describes one definition's live scopes.</summary>
        /// <param name="identifier">Stable identity selecting the requested owner, definition or authored route; existing saved identities are retained.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        [Command("GeurtsGameForge.ObjectPooling.Describe", "Describes the live scopes for one exact definition identifier.")]
        [ForgeCommand(FORGE_AUDIENCE.DEVELOPER)]
        public static string DescribeDefinition(string identifier)
        {
            var values = new List<ForgePoolSnapshot>(); if (Service == null) return "Service unavailable."; Service.CopySnapshots(values);
            var text = new System.Text.StringBuilder(); foreach (var value in values) if (value.DefinitionId == identifier) text.AppendLine(value.Name + " scope " + value.Pool + ": " + value.Total + "/" + value.Maximum + ". " + value.LastFailure);
            return text.Length == 0 ? "No live scope for that identifier." : text.ToString();
        }
        /// <summary>Checks actual ledger counts without creating objects.</summary>
        /// <returns>An actionable invalid-input reason, or an empty string/null for supported values as defined by this owner.</returns>
        [Command("GeurtsGameForge.ObjectPooling.Validate", "Checks pool ownership counts without spawning or changing gameplay.")]
        [ForgeCommand(FORGE_AUDIENCE.DEVELOPER)]
        public static string Validate()
        {
            var values = new List<ForgePoolSnapshot>(); if (Service == null) return "Unavailable: enter Play Mode with the brick enabled.";
            Service.CopySnapshots(values); foreach (var value in values) if (value.Total > value.Maximum || value.Total != value.Active + value.Inactive + value.Pending) return "Failed ownership accounting: " + value.Name;
            return "Pass: " + values.Count + " live pool ledgers checked. This read-only check does not exercise gameplay.";
        }
    }

    /// <summary>Single brick-owned scheduler; disabling the brick immediately invalidates all work.</summary>
    public sealed class ObjectPoolingRunner : MonoBehaviour
    {
        internal ObjectPoolingService Service;
        /// <summary>Drives the Unity frame boundary required for deferred returns, preparation and authored lifetime rules.</summary>
        private void Update() { Service?.Tick(Time.frameCount, Time.timeAsDouble, Time.unscaledTimeAsDouble); }
        /// <summary>Disposes the scheduler's pool service once and releases its reference when the host object is destroyed.</summary>
        private void OnDestroy() { Service?.Dispose(); Service = null; }
    }
}

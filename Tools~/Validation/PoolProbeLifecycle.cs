// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using Geurts.GameForge.ObjectPooling;

/// <summary>Real player hook probe for first activation, reuse and reentrant OnEnable return.</summary>
public sealed class PoolProbeLifecycle : ObjectPoolBehaviour
{
    public static bool ReturnOnEnable;
    public int Initializations { get; private set; }
    public int Preparations { get; private set; }
    public bool AwakeSawPrepared { get; private set; }
    private void Awake() { AwakeSawPrepared = Initializations == 1 && Preparations == 1; }
    private void OnEnable() { if (ReturnOnEnable) ObjectPoolingRuntime.TryReturn(Lease); }
    /// <summary>Counts explicit once-per-instance initialization.</summary>
    public override void PoolInitialize() { Initializations++; }
    /// <summary>Captures generation and counts preparation before activation.</summary>
    /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
    public override void PoolPrepare(ForgePoolLease lease) { base.PoolPrepare(lease); Preparations++; }
}

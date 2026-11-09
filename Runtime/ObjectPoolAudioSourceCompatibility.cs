// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling
{
    /// <summary>Compatibility for existing Unity AudioSource content. Owns playback and pause; the optional Audio brick owns new shared game audio.</summary>
    public sealed class ObjectPoolAudioSourceCompatibility : ObjectPoolBehaviour, IPoolCompletionSource
    {
        [SerializeField, ForgeSection("Playback"), BoxGroup("Playback/Values", false), Required, Tooltip("Existing local source whose playback this participant exclusively owns while leased.")]
        private AudioSource _source = default;
        [SerializeField, ForgeSection("Playback"), BoxGroup("Playback/Values", false), Tooltip("Start the authored clip after the pool commits activation.")]
        private bool _playOnSpawn = true;
        private POOL_COMPLETION_STATE _state;
        private int _startFrame;
        private bool _prepared;
        /// <summary>Clears prior playback and captures this generation.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        public override void PoolPrepare(ForgePoolLease lease) { base.PoolPrepare(lease); _prepared = lease.Epoch != System.Guid.Empty; if (_source) _source.Stop(); _state = _source ? POOL_COMPLETION_STATE.WAITING_TO_START : POOL_COMPLETION_STATE.FAILED; }
        /// <summary>Starts owned playback when configured.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        public override void PoolSpawned(ForgePoolLease lease) { if (_playOnSpawn) Play(lease); }
        /// <summary>Starts the current generation's authored clip, reporting missing content as failure.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool Play(ForgePoolLease lease)
        { if (!_prepared || !lease.Equals(Lease)) return false; if (!_source || !_source.clip) { _state = POOL_COMPLETION_STATE.FAILED; return false; } _source.Play(); _startFrame = Time.frameCount; _state = POOL_COMPLETION_STATE.RUNNING; return true; }
        /// <summary>Pauses owned playback without reporting natural completion.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool Pause(ForgePoolLease lease) { if (!_prepared || !lease.Equals(Lease) || !_source || _state != POOL_COMPLETION_STATE.RUNNING) return false; _source.Pause(); _state = POOL_COMPLETION_STATE.PAUSED; return true; }
        /// <summary>Resumes only playback paused through this participant.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool Resume(ForgePoolLease lease) { if (!_prepared || !lease.Equals(Lease) || !_source || _state != POOL_COMPLETION_STATE.PAUSED) return false; _source.UnPause(); _state = POOL_COMPLETION_STATE.RUNNING; return true; }
        /// <summary>Reads observed owned playback; arbitrary external AudioSource control is unsupported.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <returns>The POOL_COMPLETION_STATE result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public POOL_COMPLETION_STATE GetCompletion(ForgePoolLease lease)
        {
            if (!_prepared || !lease.Equals(Lease) || !_source) return POOL_COMPLETION_STATE.FAILED;
            if (_state == POOL_COMPLETION_STATE.RUNNING && Time.frameCount > _startFrame && !AudioListener.pause && !_source.isPlaying) _state = POOL_COMPLETION_STATE.COMPLETED;
            return _state;
        }
        /// <summary>Stops only this participant's source and clears its previous generation.</summary>
        /// <param name="lease">Caller-supplied ForgePoolLease input selecting the lease for this operation.</param>
        /// <param name="reason">Actionable explanation returned to the caller when the requested capability cannot proceed.</param>
        public override void PoolReturning(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason) { if (!lease.Equals(Lease)) return; _prepared = false; if (_source) _source.Stop(); _state = POOL_COMPLETION_STATE.WAITING_TO_START; }
        /// <summary>Stops playback before clone retirement.</summary>
        public override void PoolDispose() { _prepared = false; if (_source) _source.Stop(); }
    }
}

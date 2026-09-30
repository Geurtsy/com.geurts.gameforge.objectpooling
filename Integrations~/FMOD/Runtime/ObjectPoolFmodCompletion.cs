// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using FMOD;
using FMOD.Studio;
using FMODUnity;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling.FMOD
{
    /// <summary>Owns one FMOD event instance for one pool lease. Core pooling contains no FMOD dependency.</summary>
    public sealed class ObjectPoolFmodCompletion : ObjectPoolBehaviour, IPoolCompletionSource
    {
        [SerializeField, BoxGroup("Owned Playback"), Tooltip("FMOD event with banks explicitly loaded by the game's existing audio setup.")]
        private EventReference _event;
        [SerializeField, BoxGroup("Owned Playback"), Tooltip("Start this owned event after successful pool activation.")]
        private bool _playOnSpawn = true;
        private EventInstance _instance;
        private POOL_COMPLETION_STATE _state;
        private bool _owned;
        private int _startedFrame;
        private bool _prepared;

        /// <summary>Releases prior owned playback and starts generation tracking while inactive.</summary>
        public override void PoolPrepare(ForgePoolLease lease) { ReleaseOwned(); base.PoolPrepare(lease); _prepared = lease.Epoch != Guid.Empty; _state = POOL_COMPLETION_STATE.WAITING_TO_START; }
        /// <summary>Starts the authored event when enabled, without loading banks or controlling unrelated audio.</summary>
        public override void PoolSpawned(ForgePoolLease lease) { if (_playOnSpawn) Play(lease); }
        /// <summary>Starts one event for the exact current generation and reports API failures distinctly.</summary>
        public bool Play(ForgePoolLease lease)
        {
            if (!_prepared || !lease.Equals(Lease) || _owned) return false;
            try
            {
                if (_event.IsNull) throw new InvalidOperationException("Assign an FMOD event and load its banks before spawning.");
                _instance = RuntimeManager.CreateInstance(_event); _owned = _instance.isValid();
                if (!_owned) throw new InvalidOperationException("FMOD returned an invalid event instance.");
                Check(_instance.set3DAttributes(RuntimeUtils.To3DAttributes(gameObject)));
                Check(_instance.start()); _startedFrame = Time.frameCount; _state = POOL_COMPLETION_STATE.RUNNING; return true;
            }
            catch (Exception error) { _state = POOL_COMPLETION_STATE.FAILED; ForgeLog.Exception(error, this, "Object Pooling"); ReleaseOwned(); return false; }
        }
        /// <summary>Changes pause only for this adapter's exact current lease.</summary>
        public bool SetPaused(ForgePoolLease lease, bool paused)
        {
            if (!_prepared || !lease.Equals(Lease) || !_owned || !_instance.isValid()) return false;
            var result = _instance.setPaused(paused); if (result != RESULT.OK) { _state = POOL_COMPLETION_STATE.FAILED; return false; } return true;
        }
        /// <summary>Polls validity, pause and playback separately; starting/stopping are not completed.</summary>
        public POOL_COMPLETION_STATE GetCompletion(ForgePoolLease lease)
        {
            if (!_prepared || !lease.Equals(Lease)) return POOL_COMPLETION_STATE.FAILED;
            if (_state == POOL_COMPLETION_STATE.FAILED || _state == POOL_COMPLETION_STATE.WAITING_TO_START) return _state;
            if (!_owned || !_instance.isValid()) return POOL_COMPLETION_STATE.FAILED;
            if (_instance.getPaused(out bool paused) != RESULT.OK || _instance.getPlaybackState(out PLAYBACK_STATE playback) != RESULT.OK) return POOL_COMPLETION_STATE.FAILED;
            if (paused) return POOL_COMPLETION_STATE.PAUSED;
            if (Time.frameCount <= _startedFrame) return POOL_COMPLETION_STATE.RUNNING;
            return playback == PLAYBACK_STATE.STOPPED ? POOL_COMPLETION_STATE.COMPLETED : POOL_COMPLETION_STATE.RUNNING;
        }
        /// <summary>Forced return stops only this lease's owned event before reuse.</summary>
        public override void PoolReturning(ForgePoolLease lease, FORGE_POOL_RETURN_REASON reason) { if (!lease.Equals(Lease)) return; _prepared = false; ReleaseOwned(); _state = POOL_COMPLETION_STATE.WAITING_TO_START; }
        /// <summary>Releases outstanding owned event resources on final clone disposal.</summary>
        public override void PoolDispose() { _prepared = false; ReleaseOwned(); }
        private void ReleaseOwned()
        {
            if (!_owned) return; _owned = false;
            if (_instance.isValid())
            {
                RESULT stop = _instance.stop(global::FMOD.Studio.STOP_MODE.IMMEDIATE); RESULT release = _instance.release();
                if (stop != RESULT.OK || release != RESULT.OK) ForgeLog.Warning("FMOD pool cleanup failed: " + stop + "/" + release, FORGE_AUDIENCE.DEVELOPER, this, "Object Pooling");
            }
            _instance.clearHandle();
        }
        private static void Check(RESULT result) { if (result != RESULT.OK) throw new InvalidOperationException("FMOD pool playback failed: " + result); }
    }
}

using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Net.Bridges;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    public sealed class ActionPosePlayback
    {
        private const int MIN_TICKS = 1;
        private const float FULL_WEIGHT = 1f;
        private const float NO_WEIGHT = 0f;
        private const float PHASE_END = 1f;

        private uint _instanceId;
        private byte _phaseIndex;
        private uint _phaseStartedAtTick;
        private int _phaseDurationTicks;
        private bool _isActive;
        private bool _isReleasing;
        private uint _releasedAtTick;
        private int _releaseTicks;
        private float _releaseFromProgress;

        public bool IsActive => _isActive;

        public bool IsReleasing => _isReleasing;

        public CombatActionPhase Phase => (CombatActionPhase)_phaseIndex;

        public float Progress { get; private set; }

        public float PhaseElapsedTicks => Progress * _phaseDurationTicks;

        public float Weight { get; private set; }

        public void Stop()
        {
            _isActive = false;
            _isReleasing = false;
            _instanceId = 0u;
            Progress = 0f;
            Weight = NO_WEIGHT;
        }

        public void Update(uint tick, float alpha, in VisibleCombatAction action, int phaseDurationTicks)
        {
            bool hasRestarted = _isActive == false
                || _isReleasing
                || action.InstanceId != _instanceId
                || action.PhaseIndex != _phaseIndex;

            _isReleasing = false;
            Weight = FULL_WEIGHT;

            if (hasRestarted)
            {
                _instanceId = action.InstanceId;
                _phaseIndex = action.PhaseIndex;
                _phaseStartedAtTick = action.HasStartedAtTick ? action.PhaseStartedAtTick : tick;
                _phaseDurationTicks = math.max(phaseDurationTicks, MIN_TICKS);
                _isActive = true;
            }

            bool knowsPhaseBounds = action.HasStartedAtTick && action.PhaseEndsAtTick > action.PhaseStartedAtTick;

            if (knowsPhaseBounds)
            {
                _phaseStartedAtTick = action.PhaseStartedAtTick;
                _phaseDurationTicks = (int)(action.PhaseEndsAtTick - action.PhaseStartedAtTick);
            }

            // Prediction rollback can put the current tick before the phase start.
            float elapsed = ElapsedSince(_phaseStartedAtTick, tick, alpha);
            Progress = math.saturate(elapsed / _phaseDurationTicks);
        }

        public bool TryContinueRelease(uint tick, float alpha, int releaseTicks, bool wasFinished)
        {
            if (_isActive == false)
                return false;

            if (_isReleasing == false)
            {
                if (wasFinished == false)
                {
                    Stop();

                    return false;
                }

                StartRelease(tick, releaseTicks);
            }

            float elapsed = ElapsedSince(_releasedAtTick, tick, alpha);
            float share = math.saturate(elapsed / _releaseTicks);

            Progress = math.lerp(_releaseFromProgress, PHASE_END, share);
            Weight = FULL_WEIGHT - share;

            if (Weight > NO_WEIGHT)
                return true;

            Stop();

            return false;
        }

        private void StartRelease(uint tick, int releaseTicks)
        {
            _isReleasing = true;
            _releasedAtTick = tick;
            _releaseTicks = math.max(releaseTicks, MIN_TICKS);
            _releaseFromProgress = Progress;
        }

        private static float ElapsedSince(uint startTick, uint tick, float alpha)
        {
            return tick < startTick ? 0f : tick - startTick + math.saturate(alpha);
        }
    }
}

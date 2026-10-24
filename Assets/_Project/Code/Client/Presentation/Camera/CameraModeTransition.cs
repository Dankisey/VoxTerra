using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Camera
{
    public sealed class CameraModeTransition
    {
        private const float LEFT_WEIGHT = 0f;
        private const float ENTERED_WEIGHT = 1f;

        private bool _isStarted;
        private bool _isEntering;
        private uint _startTick;
        private float _startWeight;
        private uint _seenChangeTick;
        private readonly CombatCameraTickInterpolator _combatCameraTickInterpolator;

        public CameraModeTransition(CombatCameraTickInterpolator combatCameraTickInterpolatorDependency)
        {
            _combatCameraTickInterpolator = combatCameraTickInterpolatorDependency;
        }

        public float WeightAt(bool isEntered, uint changedAtTick, uint tick, float tickPercent, int transitionTicks)
        {
            if (_isStarted == false)
                StartAtRest(isEntered, changedAtTick, tick);

            bool hasModeChanged = _seenChangeTick != changedAtTick;

            if (hasModeChanged)
                RestartFromCurrentWeight(isEntered, changedAtTick, tick, transitionTicks);

            float currentWeight = WeightAtTick(tick, transitionTicks);
            float nextTickWeight = WeightAtTick(tick + 1u, transitionTicks);

            return _combatCameraTickInterpolator.Interpolate(currentWeight, nextTickWeight, tickPercent);
        }

        private void StartAtRest(bool isEntered, uint changedAtTick, uint tick)
        {
            _isStarted = true;
            _seenChangeTick = changedAtTick;
            _isEntering = isEntered;
            _startTick = tick;
            _startWeight = TargetWeight();
        }

        private void RestartFromCurrentWeight(bool isEntered, uint changedAtTick, uint tick, int transitionTicks)
        {
            float weightBeforeModeChange = WeightAtTick(tick, transitionTicks);

            _seenChangeTick = changedAtTick;
            _startTick = changedAtTick;
            _startWeight = weightBeforeModeChange;
            _isEntering = isEntered;
        }

        private float WeightAtTick(uint tick, int transitionTicks)
        {
            float target = TargetWeight();

            if (transitionTicks <= 0)
                return target;

            uint elapsed = tick < _startTick ? 0u : tick - _startTick;
            float progress = math.saturate(elapsed / (float)transitionTicks);

            return math.lerp(_startWeight, target, progress);
        }

        private float TargetWeight()
        {
            return _isEntering ? ENTERED_WEIGHT : LEFT_WEIGHT;
        }
    }
}

using _Project.Code.Client.Features.Input;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Camera
{
    /// <summary>
    /// Вес боевой позы камеры: 0 — свободная, 1 — за плечом, между ними перелёт за заданное число тиков.
    /// </summary>
    /// <remarks>
    /// Смена режима посреди перелёта стартует новый перелёт от текущего веса, а не от края,
    /// иначе камера прыгала бы.
    /// </remarks>
    public sealed class CombatCameraTransition
    {
        private const float FREE_WEIGHT = 0f;
        private const float COMBAT_WEIGHT = 1f;

        private readonly CameraSettings _settings;

        private bool _isStarted;
        private bool _isHeadingToCombat;
        private uint _startTick;
        private float _startWeight;
        private uint _seenModeChangeTick;

        public CombatCameraTransition(CameraSettings settings)
        {
            _settings = settings;
        }

        public float WeightAt(CombatCameraInputState input)
        {
            uint tick = input.CurrentTick;

            if (_isStarted == false)
                StartAtRest(input);

            bool hasModeChanged = _seenModeChangeTick != input.ChangedAtTick;

            if (hasModeChanged)
                RestartFromCurrentWeight(input);

            float currentWeight = WeightAtTick(tick);
            float nextTickWeight = WeightAtTick(tick + 1u);

            return CombatCameraTickInterpolation.Interpolate(currentWeight, nextTickWeight, input.TickPercent);
        }

        private void StartAtRest(CombatCameraInputState input)
        {
            _isStarted = true;
            _seenModeChangeTick = input.ChangedAtTick;
            _isHeadingToCombat = input.IsCombatMode;
            _startTick = input.CurrentTick;
            _startWeight = TargetWeight();
        }

        private void RestartFromCurrentWeight(CombatCameraInputState input)
        {
            float weightBeforeModeChange = WeightAtTick(input.CurrentTick);

            _seenModeChangeTick = input.ChangedAtTick;
            _startTick = input.ChangedAtTick;
            _startWeight = weightBeforeModeChange;
            _isHeadingToCombat = input.IsCombatMode;
        }

        private float WeightAtTick(uint tick)
        {
            float target = TargetWeight();
            int transitionTicks = _settings.CombatTransitionTicks;

            if (transitionTicks == 0)
                return target;

            uint elapsed = tick < _startTick ? 0u : tick - _startTick;
            float progress = math.saturate(elapsed / (float)transitionTicks);

            return math.lerp(_startWeight, target, progress);
        }

        private float TargetWeight()
        {
            return _isHeadingToCombat ? COMBAT_WEIGHT : FREE_WEIGHT;
        }
    }
}

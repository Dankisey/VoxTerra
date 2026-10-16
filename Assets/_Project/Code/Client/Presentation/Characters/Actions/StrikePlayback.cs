using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Net.Bridges;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    /// <remarks>
    /// Положение — чистая функция от номера тика, без накопления по кадрам: иначе при откате
    /// предсказания поза не повторится. Владелец берёт границы фазы из своего состояния, зритель —
    /// длительность из каталога и начало с тика смены фазы: опоздание на пол-RTT, а не другое движение.
    /// </remarks>
    public sealed class StrikePlayback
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

        /// <summary>Идёт ли сейчас удар, у которого есть заданное движение.</summary>
        public bool IsActive => _isActive;

        /// <summary>Отдаёт ли удар кости обратно процедурному слою прямо сейчас.</summary>
        public bool IsReleasing => _isReleasing;

        public CombatActionPhase Phase => (CombatActionPhase)_phaseIndex;

        /// <summary>Доля пройденной фазы от нуля до единицы.</summary>
        public float Progress { get; private set; }

        /// <summary>Сколько тиков пройдено внутри фазы: короткие детали оружия используют те же часы, что поза.</summary>
        public float PhaseElapsedTicks => Progress * _phaseDurationTicks;

        /// <summary>Насколько поза удара перевешивает процедурную. Единица — целиком удар.</summary>
        public float Weight { get; private set; }

        public void Stop()
        {
            _isActive = false;
            _isReleasing = false;
            _instanceId = 0u;
            Progress = 0f;
            Weight = NO_WEIGHT;
        }

        /// <param name="alpha">Доля времени до следующего тика, 0..1.</param>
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

            // Тик раньше стартового — обычное дело при откате предсказания: движение стоит в начале фазы.
            float elapsed = ElapsedSince(_phaseStartedAtTick, tick, alpha);
            Progress = math.saturate(elapsed / _phaseDurationTicks);
        }

        /// <summary>Отдаёт кости процедурному слою за несколько тиков, а не бросает их на одном кадре.</summary>
        /// <remarks>
        /// Без возврата кисть с клинком прыгала из финальной позы в стойку щелчком. Возвращает
        /// <c>false</c>, когда отдавать нечего. Прерванный на замахе удар не доигрывается:
        /// показывал бы то, чего в симуляции нет.
        /// </remarks>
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

            // Дуга доводится до конца фазы, а не бросается, где её застали; вес падает — поза уходит в стойку.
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

using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Где удар находится прямо сейчас: какая фаза и какая доля её пройдена.
    /// </summary>
    /// <remarks>
    /// То же место, что раньше занимал <see cref="ClipPlayback"/>, и по той же причине:
    /// позиция внутри движения обязана быть <b>чистой функцией</b> от номера тика. Ни одного
    /// слагаемого, накопленного по кадрам, — иначе при откате предсказания поза перестанет
    /// повторяться.
    ///
    /// <b>У владельца границы фазы берутся из его состояния, у зрителя — из каталога.</b>
    /// Владелец знает точные тики начала и конца фазы; зритель получает по сети только
    /// номер фазы, и её длительность он берёт из боевого каталога, а началом считает тик,
    /// в котором фаза сменилась. На экране это опоздание на половину RTT, а не разъехавшееся
    /// движение.
    /// </remarks>
    public sealed class StrikePlayback
    {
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

        /// <summary>Фаза, которую показываем.</summary>
        public CombatActionPhase Phase => (CombatActionPhase)_phaseIndex;

        /// <summary>Доля пройденной фазы от нуля до единицы.</summary>
        public float Progress { get; private set; }

        /// <summary>Насколько поза удара перевешивает процедурную. Единица — целиком удар.</summary>
        public float Weight { get; private set; }

        public void Stop()
        {
            _isActive = false;
            _isReleasing = false;
            _instanceId = 0u;
            Progress = 0f;
            Weight = 0f;
        }

        /// <summary>
        /// Пересчитывает положение внутри удара на текущий кадр.
        /// </summary>
        /// <param name="tick">Номер тика симуляции.</param>
        /// <param name="alpha">Доля времени до следующего тика, 0..1.</param>
        /// <param name="action">Действие, как его видит отображение.</param>
        /// <param name="phaseDurationTicks">Длительность фазы из боевого каталога.</param>
        public void Update(uint tick, float alpha, in VisibleCombatAction action, int phaseDurationTicks)
        {
            bool restarted = _isActive == false
                || _isReleasing
                || action.InstanceId != _instanceId
                || action.PhaseIndex != _phaseIndex;

            _isReleasing = false;
            Weight = 1f;

            if (restarted)
            {
                _instanceId = action.InstanceId;
                _phaseIndex = action.PhaseIndex;
                _phaseStartedAtTick = action.HasStartedAtTick ? action.PhaseStartedAtTick : tick;
                _phaseDurationTicks = math.max(phaseDurationTicks, 1);
                _isActive = true;
            }

            if (action.HasStartedAtTick && action.PhaseEndsAtTick > action.PhaseStartedAtTick)
            {
                _phaseStartedAtTick = action.PhaseStartedAtTick;
                _phaseDurationTicks = (int)(action.PhaseEndsAtTick - action.PhaseStartedAtTick);
            }

            // Тик меньше стартового — обычное состояние при откате предсказания, а не ошибка:
            // движение просто стоит в начале фазы, пока время до него не дошло.
            float elapsed = tick < _phaseStartedAtTick
                ? 0f
                : tick - _phaseStartedAtTick + math.saturate(alpha);

            Progress = math.saturate(elapsed / _phaseDurationTicks);
        }

        /// <summary>
        /// Отдаёт кости процедурному слою за несколько тиков вместо того, чтобы бросить их
        /// на одном кадре.
        /// </summary>
        /// <remarks>
        /// Зовётся, когда действие кончилось, а поза удара ещё стоит на костях. Без этого
        /// возврата кисть с клинком прыгает из финальной позы в боевую стойку за один кадр —
        /// снаружи это читается как щелчок, и ровно на нём заканчивалась каждая связка.
        ///
        /// Возвращает <c>false</c>, когда отдавать больше нечего: удар кончился совсем.
        /// Прерванный на замахе удар не доигрывается — держать позу незаконченного удара
        /// значило бы показывать то, чего в симуляции нет.
        /// </remarks>
        public bool Release(uint tick, float alpha, int releaseTicks, bool wasFinished)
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

                _isReleasing = true;
                _releasedAtTick = tick;
                _releaseTicks = math.max(releaseTicks, 1);
                _releaseFromProgress = Progress;
            }

            float elapsed = tick < _releasedAtTick ? 0f : tick - _releasedAtTick + math.saturate(alpha);
            float share = math.saturate(elapsed / _releaseTicks);

            // Дуга доводится до конца своей фазы, а не бросается там, где её застали.
            // Доигранному удару это ничего не меняет — он и так стоит на единице, — а
            // прерванный за эти тики успевает показать остаток движения вместо того, чтобы
            // исчезнуть. Вес при этом падает, поэтому поза уходит в стойку, а не застывает.
            Progress = math.lerp(_releaseFromProgress, 1f, share);
            Weight = 1f - share;

            if (Weight > 0f)
                return true;

            Stop();

            return false;
        }
    }
}

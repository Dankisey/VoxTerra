using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Заряд действия: сколько его накопили и насколько он силён. Одинаково у сервера и владельца.</summary>
    /// <remarks>
    /// Заряд не хранится отдельным числом: это тики удержания от старта действия до отпускания
    /// (или до текущего тика, пока держат), обрезанные полным зарядом. Всё, что для этого нужно, —
    /// начало действия и тик отпускания — уже лежит в состоянии действия.
    /// </remarks>
    public static class ActionCharge
    {
        private const float NONE = 0f;
        private const float FULL = 1f;

        /// <summary>Копит ли действие заряд прямо сейчас: кнопку держат, а отпускания ещё не было.</summary>
        public static bool IsCharging(CombatActionState action)
        {
            bool isDrawing = action.PhaseIndex == (byte)CombatActionPhase.Draw;
            bool isHolding = action.PhaseIndex == (byte)CombatActionPhase.Hold;

            return isDrawing || isHolding;
        }

        /// <summary>Заряд в тиках к этому тику, не больше полного.</summary>
        public static uint TicksAt(ChargeHoldRuleData charge, uint startedAtTick, uint tick)
        {
            bool hasNotStartedCharging = charge == null || tick <= startedAtTick;

            if (hasNotStartedCharging)
                return 0u;

            uint elapsed = tick - startedAtTick;
            uint maximum = (uint)math.max(0, charge.MaxChargeTicks);

            return math.min(elapsed, maximum);
        }

        /// <summary>Заряд, с которым действие отпустили.</summary>
        public static uint TicksAtRelease(ChargeHoldRuleData charge, CombatActionState action)
        {
            return TicksAt(charge, action.ActionStartedAtTick, action.ReleasedAtTick);
        }

        public static bool IsFull(ChargeHoldRuleData charge, uint chargeTicks)
        {
            return charge != null && chargeTicks >= (uint)charge.MaxChargeTicks;
        }

        /// <summary>Сила заряда: от слабейшего результата (0) до полного (1).</summary>
        public static float Fraction(ChargeHoldRuleData charge, uint chargeTicks)
        {
            if (charge == null)
                return NONE;

            uint minimum = (uint)math.max(0, charge.MinChargeTicks);
            uint maximum = (uint)math.max(charge.MinChargeTicks, charge.MaxChargeTicks);
            bool hasNoChargeRange = chargeTicks <= minimum || maximum == minimum;

            if (hasNoChargeRange)
                return chargeTicks >= maximum ? FULL : NONE;

            return math.saturate((chargeTicks - minimum) / (float)(maximum - minimum));
        }

        /// <summary>Фаза, в которой оказывается действие, отпущенное в фазу definition.</summary>
        /// <remarks>
        /// У заряжаемого действия активная фаза называется выпуском, а замах — натяжением
        /// и удержанием: так их различает отображение, которому натяжение и выпуск рисовать
        /// по-разному. Остальные фазы называются как у всех.
        /// </remarks>
        public static CombatActionPhase PhaseEnteredOnRelease(ActionTriggerPhase phase)
        {
            return phase == ActionTriggerPhase.Active ? CombatActionPhase.Release : (CombatActionPhase)(byte)phase;
        }
    }
}

using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Actions
{
    public static class ActionCharge
    {
        private const float NONE = 0f;
        private const float FULL = 1f;

        public static bool IsCharging(CombatActionState action)
        {
            bool isDrawing = action.PhaseIndex == (byte)CombatActionPhase.Draw;
            bool isHolding = action.PhaseIndex == (byte)CombatActionPhase.Hold;

            return isDrawing || isHolding;
        }

        public static uint TicksAt(ChargeHoldRuleData charge, uint startedAtTick, uint tick)
        {
            bool hasNotStartedCharging = charge == null || tick <= startedAtTick;

            if (hasNotStartedCharging)
                return 0u;

            uint elapsed = tick - startedAtTick;
            uint maximum = (uint)math.max(0, charge.MaxChargeTicks);

            return math.min(elapsed, maximum);
        }

        public static uint TicksAtRelease(ChargeHoldRuleData charge, CombatActionState action)
        {
            return TicksAt(charge, action.ActionStartedAtTick, action.ReleasedAtTick);
        }

        public static bool IsFull(ChargeHoldRuleData charge, uint chargeTicks)
        {
            return charge != null && chargeTicks >= (uint)charge.MaxChargeTicks;
        }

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

        public static CombatActionPhase PhaseEnteredOnRelease(ActionTriggerPhase phase)
        {
            return phase == ActionTriggerPhase.Active ? CombatActionPhase.Release : (CombatActionPhase)(byte)phase;
        }
    }
}

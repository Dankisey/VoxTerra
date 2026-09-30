namespace _Project.Code.Shared.Combat
{
    /// <summary>Когда какая фаза боевого действия идёт — по его definition, без взгляда на текущее состояние.</summary>
    /// <remarks>
    /// Считается так же, как фазы двигает машина (<c>CombatActionStateMachine</c>): фаза начинается
    /// со следующего тика после конца предыдущей, поэтому замах, активная фаза и отход занимают
    /// не меньше тика даже с нулём. Фиксация с нулём не наступает вовсе. Разойдись эти числа
    /// с машиной — и инструкция сработает в тик, когда действие уже в другой фазе.
    /// </remarks>
    public static class CombatActionTimeline
    {
        private const int SHORTEST_PHASE_TICKS = 1;
        private const int NO_TICKS = 0;

        /// <summary>Тик, с которого начинается фаза действия, начатого на <paramref name="actionStartedAtTick"/>.</summary>
        public static uint PhaseStartTickOf(CombatActionDefinition definition, uint actionStartedAtTick, ActionTriggerPhase phase)
        {
            uint tick = actionStartedAtTick;

            if (phase == ActionTriggerPhase.Windup)
                return tick;

            tick += (uint)LengthOf(definition, ActionTriggerPhase.Windup);

            if (phase == ActionTriggerPhase.Active)
                return tick;

            tick += (uint)LengthOf(definition, ActionTriggerPhase.Active);

            if (phase == ActionTriggerPhase.Recovery)
                return tick;

            return tick + (uint)LengthOf(definition, ActionTriggerPhase.Recovery);
        }

        /// <summary>Сколько тиков фаза занимает на деле.</summary>
        public static int LengthOf(CombatActionDefinition definition, ActionTriggerPhase phase)
        {
            int authoredTicks = AuthoredTicksOf(definition, phase);

            if (phase == ActionTriggerPhase.Finish)
                return authoredTicks > NO_TICKS ? authoredTicks : NO_TICKS;

            return authoredTicks > SHORTEST_PHASE_TICKS ? authoredTicks : SHORTEST_PHASE_TICKS;
        }

        /// <summary>Задана ли у действия эта фаза: ноль тиков в definition означает «фазы нет».</summary>
        public static bool HasPhase(CombatActionDefinition definition, ActionTriggerPhase phase)
        {
            return AuthoredTicksOf(definition, phase) > NO_TICKS;
        }

        public static int AuthoredTicksOf(CombatActionDefinition definition, ActionTriggerPhase phase)
        {
            return phase switch
            {
                ActionTriggerPhase.Windup => definition.WindupTicks,

                ActionTriggerPhase.Active => definition.ActiveTicks,

                ActionTriggerPhase.Recovery => definition.RecoveryTicks,

                _ => definition.FinishTicks
            };
        }
    }
}

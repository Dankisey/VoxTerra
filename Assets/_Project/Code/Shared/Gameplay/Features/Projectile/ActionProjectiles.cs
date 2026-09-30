using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Сколько снарядов выпускает боевое действие — столько ключей владелец разложит по его запуску.</summary>
    /// <remarks>
    /// Номер снаряда в действии — его место среди снарядов тех инструкций, что срабатывают в этот тик,
    /// в порядке инструкций и их эффектов. Так их нумерует сервер, создавая запросы, и так же владелец.
    /// </remarks>
    public static class ActionProjectiles
    {
        public static int CountIn(ActionInstructionData instruction)
        {
            if (instruction == null)
                return 0;

            int count = 0;

            foreach (CombatEffectData effect in instruction.Effects)
            {
                if (IsProjectileLaunch(effect))
                    count++;
            }

            return count;
        }

        /// <summary>Сколько снарядов выпускают инструкции действия, срабатывающие в этот тик.</summary>
        public static int CountFiringAt(CombatActionDefinition definition, CombatActionState action, uint tick)
        {
            if (definition == null)
                return 0;

            int count = 0;

            foreach (ActionInstructionData instruction in definition.Instructions)
            {
                bool firesNow = instruction != null
                    && ActionTriggerClock.FiresAt(instruction.Trigger, definition, action, tick);

                if (firesNow)
                    count += CountIn(instruction);
            }

            return count;
        }

        /// <remarks>
        /// Эффект без снаряда сервер пропускает, не заводя под него номера, — владелец тоже.
        /// Выстрел из заряда — тоже снаряд действия и нумеруется в том же ряду.
        /// </remarks>
        public static bool IsProjectileLaunch(CombatEffectData effect)
        {
            bool isSpawn = effect is SpawnProjectileCombatEffectData spawn && spawn.Projectile != null;

            return isSpawn || ChargedShots.IsLaunch(effect);
        }
    }
}

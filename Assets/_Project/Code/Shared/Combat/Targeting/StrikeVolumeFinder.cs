using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;

namespace _Project.Code.Shared.Combat.Targeting
{
    /// <summary>Находит у боевого действия объём удара — фигуру, которой бьёт его клинок.</summary>
    /// <remarks>
    /// Нужен тем, кто рисует или предсказывает удар, не выпуская эффектов: косметике владельца,
    /// гизмо, проверкам поз. Удар с несколькими объёмами пока не встречается, берётся первый.
    /// </remarks>
    public static class StrikeVolumeFinder
    {
        /// <returns>Объём первой инструкции, которая бьёт объёмом удара; <c>null</c>, если такой нет.</returns>
        public static CombatHitShapeDefinition Find(CombatActionDefinition action)
        {
            if (action == null)
                return null;

            foreach (ActionInstructionData instruction in action.Instructions)
            {
                CombatTargetingData targeting = instruction?.Targeting;
                CombatTargetingModule module = null;
                bool hasModule = targeting != null && CombatTargetingModules.Default.TryGet(targeting.GetType(), out module);

                if (hasModule && module.TryGetStrikeVolume(targeting, out CombatHitShapeDefinition volume))
                    return volume;
            }

            return null;
        }

        /// <returns>Объём первой инструкции, которая ищет цели в объёме, — удара или «целей в объёме»; <c>null</c>, если такой нет.</returns>
        public static CombatHitShapeDefinition FindTargetVolume(CombatActionDefinition action)
        {
            if (action == null)
                return null;

            foreach (ActionInstructionData instruction in action.Instructions)
            {
                CombatTargetingData targeting = instruction?.Targeting;
                CombatTargetingModule module = null;
                bool hasModule = targeting != null && CombatTargetingModules.Default.TryGet(targeting.GetType(), out module);

                if (hasModule && module.TryGetTargetVolume(targeting, out CombatHitShapeDefinition volume))
                    return volume;
            }

            return null;
        }
    }
}

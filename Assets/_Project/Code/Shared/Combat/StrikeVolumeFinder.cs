namespace _Project.Code.Shared.Combat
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
                if (instruction != null && instruction.Targeting is StrikeVolumeCombatTargetingData strike)
                    return strike.Volume;
            }

            return null;
        }
    }
}

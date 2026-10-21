using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Randomness;

namespace _Project.Code.Shared.AI
{
    /// <summary>Выбирает строку таблицы атак: из готовых и подходящих по дистанции — бросок по весам.</summary>
    /// <remarks>
    /// Статический: кирпичи поведения — данные ассета без сервисов, а выбор — чистый расчёт над снимком.
    /// Бросок привязан к существу и тику решения, поэтому повтор того же решения выбирает то же.
    /// </remarks>
    public static class MobAttackChooser
    {
        private const int NO_ATTACK = -1;

        /// <param name="distance">Дистанция до врага, измеренная кирпичом его способом.</param>
        public static bool TryChoose(in MobSituation situation, float distance, out int index)
        {
            index = NO_ATTACK;
            int totalWeight = TotalWeightOfFitting(situation, distance);

            if (totalWeight <= 0)
                return false;

            RandomKey key = RandomKey.Of(RandomStream.AttackChoice, situation.WorldSeed)
                .WithSubject(situation.NetworkId)
                .WithTick(situation.Tick);
            float roll = DeterministicRandom.Fraction(key) * totalWeight;

            for (int candidate = 0; candidate < situation.Attacks.Count; candidate++)
            {
                if (IsFitting(situation, candidate, distance) == false)
                    continue;

                index = candidate;
                roll -= situation.Attacks[candidate].Weight;

                if (roll < 0f)
                    return true;
            }

            // Бросок у самой верхней границы веса: остаётся последняя подходящая строка.
            return true;
        }

        /// <summary>Есть ли готовая строка, которой подходит эта дистанция.</summary>
        public static bool HasReadyFitting(in MobSituation situation, float distance)
        {
            return TotalWeightOfFitting(situation, distance) > 0;
        }

        public static bool IsReady(in MobSituation situation, int index)
        {
            uint bit = 1u << index;

            return (situation.ReadyAttacks & bit) != 0u;
        }

        public static bool TryFindReadyAction(in MobSituation situation, CombatActionDefinition action, out int index)
        {
            index = NO_ATTACK;
            bool canStart = situation.CanStartAttack && action != null && situation.Attacks != null;

            if (canStart == false)
                return false;

            for (int candidate = 0; candidate < situation.Attacks.Count; candidate++)
            {
                bool isReadyAction = situation.Attacks[candidate]?.Action == action && IsReady(situation, candidate);

                if (isReadyAction == false)
                    continue;

                index = candidate;

                return true;
            }

            return false;
        }

        private static int TotalWeightOfFitting(in MobSituation situation, float distance)
        {
            if (situation.Attacks == null)
                return 0;

            int totalWeight = 0;

            for (int candidate = 0; candidate < situation.Attacks.Count; candidate++)
            {
                if (IsFitting(situation, candidate, distance))
                    totalWeight += situation.Attacks[candidate].Weight;
            }

            return totalWeight;
        }

        private static bool IsFitting(in MobSituation situation, int index, float distance)
        {
            MobAttackOption option = situation.Attacks[index];

            return option != null && option.IsOnlyFromBehaviour == false && option.FitsCombatPhase(situation.CombatPhase)
                && IsReady(situation, index) && option.Fits(distance);
        }
    }
}

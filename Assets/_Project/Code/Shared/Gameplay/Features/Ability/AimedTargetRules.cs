using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Решает, есть ли у таргетной способности цель, с которой можно стартовать.</summary>
    /// <remarks>
    /// Шаг владельца видит только свою команду, поэтому и решает по ней: номер того, кто стоял
    /// под перекрестием, и точка, в которую луч в него упёрся. Так решение переигрывается из
    /// сохранённых команд одинаково. Сторону цели шаг спрашивает у моста
    /// (<see cref="IAimTargetFilter"/>), а видимость и всё остальное проверяет сервер
    /// (<see cref="Systems.AimedTargetFinder"/>).
    /// </remarks>
    public static class AimedTargetRules
    {
        public const uint NO_TARGET = 0u;

        /// <summary>
        /// Способность без цели под прицелом стартует всегда, таргетная — только с целью нужной
        /// стороны в пределах дальности.
        /// </summary>
        /// <remarks>Без фильтра сторон (в тестах шага) сторона не проверяется: её всё равно проверит сервер.</remarks>
        public static bool CanStart(CombatActionDefinition definition, float3 casterFeet, InputCommand input, IAimTargetFilter aimTargets)
        {
            AimedTargetCombatTargetingData aimedTarget = AimedTargetingOf(definition);

            if (aimedTarget == null)
                return true;

            bool hasClaimedTarget = input.AimTargetNetworkId != NO_TARGET;
            bool isWithinReach = IsWithinReach(casterFeet, input.AimPoint, aimedTarget.MaxDistance);

            if (hasClaimedTarget == false || isWithinReach == false)
                return false;

            bool hasSideFilter = aimTargets != null;

            return hasSideFilter == false || aimTargets.Accepts(input.AimTargetNetworkId, aimedTarget.Side);
        }

        /// <summary>Кого способность запомнит на старте; у способности без цели под прицелом — никого.</summary>
        public static uint TargetOf(CombatActionDefinition definition, InputCommand input)
        {
            bool needsTarget = AimedTargetingOf(definition) != null;

            return needsTarget ? input.AimTargetNetworkId : NO_TARGET;
        }

        /// <remarks>Дальность меряется от ступней исполнителя, одинаково в шаге и на сервере.</remarks>
        public static bool IsWithinReach(float3 casterFeet, float3 point, float maxDistance)
        {
            return math.distancesq(casterFeet, point) <= maxDistance * maxDistance;
        }

        /// <remarks>
        /// Цель у действия одна на все инструкции: её запоминают на старте, и её же берёт каждая
        /// инструкция с выбором «цель под прицелом». Правило старта даёт первая такая инструкция.
        /// </remarks>
        private static AimedTargetCombatTargetingData AimedTargetingOf(CombatActionDefinition definition)
        {
            if (definition == null)
                return null;

            foreach (ActionInstructionData instruction in definition.Instructions)
            {
                if (instruction != null && instruction.Targeting is AimedTargetCombatTargetingData aimedTarget)
                    return aimedTarget;
            }

            return null;
        }
    }
}

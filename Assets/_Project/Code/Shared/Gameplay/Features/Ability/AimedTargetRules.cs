using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <remarks>
    /// Решает только по команде владельца, чтобы решение одинаково переигрывалось из сохранённых команд.
    /// Видимость и всё остальное проверяет сервер (<see cref="Systems.AimedTargetFinder"/>).
    /// </remarks>
    public static class AimedTargetRules
    {
        public const uint NO_TARGET = 0u;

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

        public static uint TargetOf(CombatActionDefinition definition, InputCommand input)
        {
            bool needsTarget = AimedTargetingOf(definition) != null;

            return needsTarget ? input.AimTargetNetworkId : NO_TARGET;
        }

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

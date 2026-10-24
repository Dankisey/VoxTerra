using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    public sealed class AimedTargetRules
    {
        public const uint NO_TARGET = 0u;

        public bool CanStart(CombatActionDefinition definition, float3 casterFeet, InputCommand input, IAimTargetFilter aimTargets)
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

        public uint TargetOf(CombatActionDefinition definition, InputCommand input)
        {
            bool needsTarget = AimedTargetingOf(definition) != null;

            return needsTarget ? input.AimTargetNetworkId : NO_TARGET;
        }

        public bool IsWithinReach(float3 casterFeet, float3 point, float maxDistance)
        {
            return math.distancesq(casterFeet, point) <= maxDistance * maxDistance;
        }

        private AimedTargetCombatTargetingData AimedTargetingOf(CombatActionDefinition definition)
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

using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.InputRules;

namespace _Project.Code.Shared.Combat.Definitions
{
    /// <summary>Цепочка <c>With…</c> для фаз, правил ввода и инструкций, общая для всех видов боевого действия.</summary>
    /// <remarks>
    /// Обобщённая, чтобы после неё способность оставалась способностью и цепочка продолжалась
    /// её собственными <c>With…</c>: откатом, зарядами, толчком.
    /// </remarks>
    public static class CombatActionDefinitionExtensions
    {
        public static T WithWindupTicks<T>(this T definition, int windupTicks) where T : CombatActionDefinition
        {
            definition.SetWindupTicks(windupTicks);

            return definition;
        }

        public static T WithActiveTicks<T>(this T definition, int activeTicks) where T : CombatActionDefinition
        {
            definition.SetActiveTicks(activeTicks);

            return definition;
        }

        public static T WithRecoveryTicks<T>(this T definition, int recoveryTicks) where T : CombatActionDefinition
        {
            definition.SetRecoveryTicks(recoveryTicks);

            return definition;
        }

        /// <summary>Пловец может начать это действие.</summary>
        public static T WithUsableInWater<T>(this T definition) where T : CombatActionDefinition
        {
            definition.SetUsableInWater(true);

            return definition;
        }

        public static T WithFinishTicks<T>(this T definition, int finishTicks) where T : CombatActionDefinition
        {
            definition.SetFinishTicks(finishTicks);

            return definition;
        }

        public static T WithPressRules<T>(this T definition, params ActionPressRuleData[] rules) where T : CombatActionDefinition
        {
            definition.SetPressRules(rules);

            return definition;
        }

        public static T WithHoldRules<T>(this T definition, params ActionHoldRuleData[] rules) where T : CombatActionDefinition
        {
            definition.SetHoldRules(rules);

            return definition;
        }

        public static T WithReleaseRules<T>(this T definition, params ActionReleaseRuleData[] rules) where T : CombatActionDefinition
        {
            definition.SetReleaseRules(rules);

            return definition;
        }

        public static T WithInstructions<T>(this T definition, params ActionInstructionData[] instructions) where T : CombatActionDefinition
        {
            definition.SetInstructions(instructions);

            return definition;
        }
    }
}

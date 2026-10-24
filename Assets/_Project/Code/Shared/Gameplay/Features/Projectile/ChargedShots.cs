using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.InputRules;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public static class ChargedShots
    {
        public static float SpeedOf(ChargedShotCombatEffectData shot, float charge)
        {
            if (shot == null)
                return 0f;

            return math.lerp(shot.MinSpeed, shot.MaxSpeed, charge);
        }

        public static float DamageMultiplierOf(ChargedShotCombatEffectData shot, float charge)
        {
            if (shot == null)
                return 0f;

            return math.lerp(shot.MinDamageMultiplier, shot.MaxDamageMultiplier, charge);
        }

        public static float ChargeAtRelease(CombatActionDefinition definition, CombatActionState action)
        {
            ChargeHoldRuleData charge = ActionInputRules.ChargeOf(definition);
            uint chargeTicks = ActionCharge.TicksAtRelease(charge, action);

            return ActionCharge.Fraction(charge, chargeTicks);
        }

        public static bool AreIn(ActionInstructionData instruction)
        {
            if (instruction == null)
                return false;

            foreach (CombatEffectData effect in instruction.Effects)
            {
                if (effect is ChargedShotCombatEffectData)
                    return true;
            }

            return false;
        }

        public static bool IsLaunch(CombatEffectData effect)
        {
            return effect is ChargedShotCombatEffectData shot && shot.Projectile != null;
        }
    }
}

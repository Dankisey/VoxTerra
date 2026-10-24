using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.InputRules;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public sealed class ChargedShots
    {
        private readonly ActionCharge _actionCharge;
        private readonly ActionInputRules _actionInputRules;

        public ChargedShots(ActionCharge actionChargeDependency, ActionInputRules actionInputRulesDependency)
        {
            _actionCharge = actionChargeDependency;
            _actionInputRules = actionInputRulesDependency;
        }

        public float SpeedOf(ChargedShotCombatEffectData shot, float charge)
        {
            if (shot == null)
                return 0f;

            return math.lerp(shot.MinSpeed, shot.MaxSpeed, charge);
        }

        public float DamageMultiplierOf(ChargedShotCombatEffectData shot, float charge)
        {
            if (shot == null)
                return 0f;

            return math.lerp(shot.MinDamageMultiplier, shot.MaxDamageMultiplier, charge);
        }

        public float ChargeAtRelease(CombatActionDefinition definition, CombatActionState action)
        {
            ChargeHoldRuleData charge = _actionInputRules.ChargeOf(definition);
            uint chargeTicks = _actionCharge.TicksAtRelease(charge, action);

            return _actionCharge.Fraction(charge, chargeTicks);
        }

        public bool AreIn(ActionInstructionData instruction)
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

        public bool IsLaunch(CombatEffectData effect)
        {
            return effect is ChargedShotCombatEffectData shot && shot.Projectile != null;
        }
    }
}

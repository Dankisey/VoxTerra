using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    /// <summary>Игровая способность: боевое действие, у которого есть откат, заряды и свой толчок.</summary>
    [CreateAssetMenu(fileName = "Ability", menuName = "CubePG/Combat/Ability")]
    public sealed class AbilityDefinition : CombatActionDefinition
    {
        private const int SINGLE_CHARGE = 1;
        private const int AT_PHASE_START = 0;

        [Header("Ability")]
        [Tooltip("Ticks before one spent charge comes back. Zero means the ability is always ready.")]
        [Min(0)] [SerializeField] private int _cooldownTicks;

        [Tooltip("How many uses are stored up. One is an ordinary ability with no reserve; the cooldown returns one charge at a time.")]
        [Min(1)] [SerializeField] private int _maxCharges = SINGLE_CHARGE;

        [Tooltip("Push the ability gives to the caster. Leave the speed at zero for an ability that does not move anyone.")]
        [SerializeField] private AbilitySelfImpulse _selfImpulse = new AbilitySelfImpulse();

        public int CooldownTicks => _cooldownTicks;

        /// <remarks>
        /// Откат восстанавливает <b>один</b> заряд, а не весь запас: иначе способность
        /// с тремя зарядами отличалась бы от способности с одним только силой залпа.
        /// </remarks>
        public int MaxCharges => _maxCharges < SINGLE_CHARGE ? SINGLE_CHARGE : _maxCharges;

        /// <summary>Толчок, который способность даёт самому исполнителю.</summary>
        public AbilitySelfImpulse SelfImpulse => _selfImpulse ?? (_selfImpulse = new AbilitySelfImpulse());

        /// <summary>Способность с одной инструкцией: в начале активной фазы взять цели и применить эффекты.</summary>
        public static AbilityDefinition Create(
            ushort id,
            CombatTargetingData targeting,
            params CombatEffectData[] effects
        )
        {
            ActionInstructionData atActiveStart = new ActionInstructionData(
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, AT_PHASE_START),
                targeting,
                effects
            );

            AbilityDefinition definition = CreateInstance<AbilityDefinition>();
            definition.SetId(id);
            definition.SetInstructions(new[] { atActiveStart });

            return definition;
        }

        public AbilityDefinition WithCooldownTicks(int cooldownTicks)
        {
            _cooldownTicks = cooldownTicks;

            return this;
        }

        public AbilityDefinition WithMaxCharges(int maxCharges)
        {
            _maxCharges = maxCharges < SINGLE_CHARGE ? SINGLE_CHARGE : maxCharges;

            return this;
        }

        public AbilityDefinition WithSelfImpulse(AbilitySelfImpulse selfImpulse)
        {
            _selfImpulse = selfImpulse;

            return this;
        }
    }
}

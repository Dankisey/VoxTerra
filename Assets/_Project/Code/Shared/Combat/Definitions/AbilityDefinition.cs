using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    [CreateAssetMenu(fileName = "Ability", menuName = "VoxTerra/Combat/Ability")]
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

        public int MaxCharges => _maxCharges < SINGLE_CHARGE ? SINGLE_CHARGE : _maxCharges;

        public AbilitySelfImpulse SelfImpulse => _selfImpulse ?? (_selfImpulse = new AbilitySelfImpulse());

        public sealed class AbilityDefinitionCreator
        {
            public AbilityDefinition Create(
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

            AbilityDefinition definition = ScriptableObject.CreateInstance<AbilityDefinition>();
            definition.SetId(id);
            definition.SetInstructions(new[] { atActiveStart });

            return definition;
            }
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

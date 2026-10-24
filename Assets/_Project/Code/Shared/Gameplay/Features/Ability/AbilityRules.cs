using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    public sealed class AbilityRules
    {
        public const int NO_SLOT = -1;
        public const int FIRST_SLOT = 0;
        public const int SECOND_SLOT = 1;
        public const int THIRD_SLOT = 2;

        private const uint IDLE_RECHARGE = 0u;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionTimeline _combatActionTimeline;

        public AbilityRules(CharacterCapabilityRules characterCapabilityRulesDependency, CombatActionTimeline combatActionTimelineDependency)
        {
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _combatActionTimeline = combatActionTimelineDependency;
        }

        public int SlotOf(PlayerInputButtons button)
        {
            return button switch
            {
                PlayerInputButtons.AbilityOne => FIRST_SLOT,

                PlayerInputButtons.AbilityTwo => SECOND_SLOT,

                PlayerInputButtons.AbilityThree => THIRD_SLOT,

                _ => NO_SLOT
            };
        }

        public uint ReadyAtTick(PlayerSimulationState state, int slot)
        {
            return slot switch
            {
                FIRST_SLOT => state.Abilities.SlotOneReadyAtTick,

                SECOND_SLOT => state.Abilities.SlotTwoReadyAtTick,

                THIRD_SLOT => state.Abilities.SlotThreeReadyAtTick,

                _ => uint.MaxValue
            };
        }

        public PlayerSimulationState WithReadyAtTick(PlayerSimulationState state, int slot, uint tick)
        {
            switch (slot)
            {
                case FIRST_SLOT:
                    state.Abilities.SlotOneReadyAtTick = tick;
                    break;

                case SECOND_SLOT:
                    state.Abilities.SlotTwoReadyAtTick = tick;
                    break;

                case THIRD_SLOT:
                    state.Abilities.SlotThreeReadyAtTick = tick;
                    break;
            }

            return state;
        }

        public byte Charges(PlayerSimulationState state, int slot)
        {
            return slot switch
            {
                FIRST_SLOT => state.Abilities.SlotOneCharges,

                SECOND_SLOT => state.Abilities.SlotTwoCharges,

                THIRD_SLOT => state.Abilities.SlotThreeCharges,

                _ => 0
            };
        }

        public PlayerSimulationState WithCharges(PlayerSimulationState state, int slot, int charges)
        {
            byte value = charges < 0 ? (byte)0 : (byte)charges;

            switch (slot)
            {
                case FIRST_SLOT:
                    state.Abilities.SlotOneCharges = value;
                    break;

                case SECOND_SLOT:
                    state.Abilities.SlotTwoCharges = value;
                    break;

                case THIRD_SLOT:
                    state.Abilities.SlotThreeCharges = value;
                    break;
            }

            return state;
        }

        public byte FullChargesOf(AbilitySlots slots, int slot)
        {
            AbilityDefinition definition = slots.At(slot);

            return definition == null ? (byte)0 : (byte)definition.MaxCharges;
        }

        public bool CanUse(PlayerSimulationState state, AbilitySlots slots, int slot)
        {
            AbilityDefinition ability = slots.At(slot);
            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(state.Health.IsDead, state.Combat.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            return ability != null && _characterCapabilityRules.CanStart(capabilities, ability) && Charges(state, slot) > 0;
        }

        public PlayerSimulationState Use(PlayerSimulationState state, AbilityDefinition definition, int slot, uint tick)
        {
            uint readyAtTick = ReadyAtTickWhenRecharging(ReadyAtTick(state, slot), definition, tick);

            state = WithCharges(state, slot, Charges(state, slot) - 1);

            return WithReadyAtTick(state, slot, readyAtTick);
        }

        public uint ReadyAtTickWhenRecharging(uint readyAtTick, AbilityDefinition definition, uint tick)
        {
            bool isRechargeIdle = tick >= readyAtTick;

            return isRechargeIdle ? tick + (uint)definition.CooldownTicks : readyAtTick;
        }

        public PlayerSimulationState WithSelfImpulse(PlayerSimulationState state, AbilitySlots slots, InputCommand input)
        {
            if (state.Combat.Action.ActionId != (ushort)CombatActionId.Ability)
                return state;

            AbilityDefinition definition = slots.At(state.Combat.Action.ComboIndex);
            bool hasSelfImpulse = definition != null && definition.SelfImpulse.Speed > 0f;

            if (hasSelfImpulse == false)
                return state;

            bool hasActivePhase = _combatActionTimeline.TryGetPhaseStartTick(definition, state.Combat.Action, ActionTriggerPhase.Active, out uint activeStartTick);
            bool isActiveStartTick = hasActivePhase && activeStartTick == input.ClaimedTick;

            if (isActiveStartTick)
                state.Movement.PendingImpulse += definition.SelfImpulse.Of(state.Combat.Action.LockedYaw, input.Pitch);

            return state;
        }

        public PlayerSimulationState Recharge(PlayerSimulationState state, AbilitySlots slots, uint tick)
        {
            for (int slot = 0; slot < AbilitySlots.CAPACITY; slot++)
            {
                AbilityDefinition definition = slots.At(slot);

                if (definition != null)
                    state = RechargeSlot(state, definition, slot, tick);
            }

            return state;
        }

        private PlayerSimulationState RechargeSlot(PlayerSimulationState state, AbilityDefinition definition, int slot, uint tick)
        {
            int charges = Charges(state, slot);
            bool hasNoCooldown = definition.CooldownTicks <= 0;

            if (hasNoCooldown)
            {
                charges = definition.MaxCharges;
            }
            else
            {
                while (charges < definition.MaxCharges && tick >= ReadyAtTick(state, slot))
                {
                    charges++;
                    uint nextReadyAtTick = ReadyAtTick(state, slot) + (uint)definition.CooldownTicks;
                    state = WithReadyAtTick(state, slot, nextReadyAtTick);
                }
            }

            if (charges >= definition.MaxCharges)
                state = WithReadyAtTick(state, slot, IDLE_RECHARGE);

            return WithCharges(state, slot, charges);
        }
    }
}

using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Правила запуска способности: слот, заряды и откат. Считают и владелец, и сервер.</summary>
    /// <remarks>Ресурса у способностей нет — только заряды и откат. Все границы — абсолютные тики.</remarks>
    public static class AbilityRules
    {
        public const int NO_SLOT = -1;
        public const int FIRST_SLOT = 0;
        public const int SECOND_SLOT = 1;
        public const int THIRD_SLOT = 2;

        private const uint IDLE_RECHARGE = 0u;
        private const uint MIN_WINDUP_TICKS = 1u;

        public static int SlotOf(PlayerInputButtons button)
        {
            return button switch
            {
                PlayerInputButtons.AbilityOne => FIRST_SLOT,

                PlayerInputButtons.AbilityTwo => SECOND_SLOT,

                PlayerInputButtons.AbilityThree => THIRD_SLOT,

                _ => NO_SLOT
            };
        }

        public static uint ReadyAtTick(PlayerSimulationState state, int slot)
        {
            return slot switch
            {
                FIRST_SLOT => state.AbilityOneReadyAtTick,

                SECOND_SLOT => state.AbilityTwoReadyAtTick,

                THIRD_SLOT => state.AbilityThreeReadyAtTick,

                _ => uint.MaxValue
            };
        }

        public static PlayerSimulationState WithReadyAtTick(PlayerSimulationState state, int slot, uint tick)
        {
            switch (slot)
            {
                case FIRST_SLOT:
                    state.AbilityOneReadyAtTick = tick;
                    break;

                case SECOND_SLOT:
                    state.AbilityTwoReadyAtTick = tick;
                    break;

                case THIRD_SLOT:
                    state.AbilityThreeReadyAtTick = tick;
                    break;
            }

            return state;
        }

        public static byte Charges(PlayerSimulationState state, int slot)
        {
            return slot switch
            {
                FIRST_SLOT => state.AbilityOneCharges,

                SECOND_SLOT => state.AbilityTwoCharges,

                THIRD_SLOT => state.AbilityThreeCharges,

                _ => 0
            };
        }

        public static PlayerSimulationState WithCharges(PlayerSimulationState state, int slot, int charges)
        {
            byte value = charges < 0 ? (byte)0 : (byte)charges;

            switch (slot)
            {
                case FIRST_SLOT:
                    state.AbilityOneCharges = value;
                    break;

                case SECOND_SLOT:
                    state.AbilityTwoCharges = value;
                    break;

                case THIRD_SLOT:
                    state.AbilityThreeCharges = value;
                    break;
            }

            return state;
        }

        /// <summary>Пустой слот даёт ноль зарядов и не запускается.</summary>
        public static byte FullChargesOf(AbilitySlots slots, int slot)
        {
            AbilityDefinition definition = slots.At(slot);

            return definition == null ? (byte)0 : (byte)definition.MaxCharges;
        }

        public static bool CanUse(PlayerSimulationState state, AbilitySlots slots, int slot)
        {
            bool hasAbility = slots.At(slot) != null;

            return hasAbility && state.IsDead == false && Charges(state, slot) > 0;
        }

        /// <summary>Тратит заряд и, если откат ещё не идёт, заводит его от текущего тика.</summary>
        /// <remarks>
        /// Идущее восстановление трата не продлевает — иначе запас восстанавливался бы тем медленнее,
        /// чем чаще им пользуются. Полный запас держит срок нулевым, поэтому трата из него всегда заводит откат.
        /// </remarks>
        public static PlayerSimulationState Use(PlayerSimulationState state, AbilityDefinition definition, int slot, uint tick)
        {
            uint readyAtTick = ReadyAtTickWhenRecharging(ReadyAtTick(state, slot), definition, tick);

            state = WithCharges(state, slot, Charges(state, slot) - 1);

            return WithReadyAtTick(state, slot, readyAtTick);
        }

        /// <summary>Срок заряда слота, которому с этого тика заряда не хватает.</summary>
        /// <remarks>
        /// Идущий откат остаётся как был, простаивающий заводится от этого тика. Одно правило
        /// и для траты, и для смены способности в слоте: разойдясь, они дали бы разный откат.
        /// </remarks>
        public static uint ReadyAtTickWhenRecharging(uint readyAtTick, AbilityDefinition definition, uint tick)
        {
            bool isRechargeIdle = tick >= readyAtTick;

            return isRechargeIdle ? tick + (uint)definition.CooldownTicks : readyAtTick;
        }

        /// <summary>Тик, с которого способность бьёт: конец замаха, но не раньше следующего тика.</summary>
        /// <remarks>
        /// Считается из definition, а не ловится по фазе: однотиковая активная фаза сменяется в том же
        /// шаге, где завелась, и «сейчас Active» не бывает. Число читают и сервер, и шаг владельца.
        /// </remarks>
        public static uint ActiveStartTickOf(uint actionStartedAtTick, AbilityDefinition definition)
        {
            if (definition == null)
                return 0u;

            uint windup = definition.WindupTicks > 1 ? (uint)definition.WindupTicks : MIN_WINDUP_TICKS;

            return actionStartedAtTick + windup;
        }

        /// <summary>Кладёт собственный импульс способности в накопитель владельца.</summary>
        /// <remarks>
        /// В шаге, а не эффектом: эффект доехал бы до владельца через ping, и прыжок читался бы
        /// телепортом. Вертикаль задана долей, чтобы высота не зависела от наклона взгляда.
        /// </remarks>
        public static PlayerSimulationState WithSelfImpulse(PlayerSimulationState state, AbilitySlots slots, InputCommand input)
        {
            if (state.Action.ActionId != (ushort)CombatActionId.Ability)
                return state;

            AbilityDefinition definition = slots.At(state.Action.ComboIndex);
            bool hasSelfImpulse = definition != null && definition.SelfImpulse.Speed > 0f;

            if (hasSelfImpulse == false)
                return state;

            bool isActiveStartTick = ActiveStartTickOf(state.Action.ActionStartedAtTick, definition) == input.ClaimedTick;

            if (isActiveStartTick)
                state.PendingImpulse += definition.SelfImpulse.Of(state.Action.LockedYaw, input.Pitch);

            return state;
        }

        /// <summary>Возвращает в слоты то, что успело восстановиться к этому тику.</summary>
        /// <remarks>
        /// По одному заряду, циклом: после отката предсказания тик может прийти сильно позже срока.
        /// Полный запас обнуляет срок. Нулевой откат значит «всегда готова». В пределах тика вызов идемпотентен.
        /// </remarks>
        public static PlayerSimulationState Recharge(PlayerSimulationState state, AbilitySlots slots, uint tick)
        {
            for (int slot = 0; slot < AbilitySlots.CAPACITY; slot++)
            {
                AbilityDefinition definition = slots.At(slot);

                if (definition != null)
                    state = RechargeSlot(state, definition, slot, tick);
            }

            return state;
        }

        private static PlayerSimulationState RechargeSlot(PlayerSimulationState state, AbilityDefinition definition, int slot, uint tick)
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

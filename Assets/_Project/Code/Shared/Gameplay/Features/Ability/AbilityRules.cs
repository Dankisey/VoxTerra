using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Чистые правила запуска способности: слот, кулдаун и общий ресурс.</summary>
    /// <remarks>
    /// Правила лежат отдельно от машины действий, потому что их считают обе стороны:
    /// владелец предсказывает списание ресурса и кулдаун, сервер повторяет тот же расчёт.
    /// Все границы — абсолютные тики, поэтому переигранный тик даёт тот же ответ.
    /// </remarks>
    public static class AbilityRules
    {
        public const int NO_SLOT = -1;

        /// <summary>Номер слота, на который нажали, или <see cref="NO_SLOT"/>.</summary>
        public static int SlotOf(PlayerInputButtons button)
        {
            if (button == PlayerInputButtons.AbilityOne)
                return 0;

            if (button == PlayerInputButtons.AbilityTwo)
                return 1;

            return button == PlayerInputButtons.AbilityThree ? 2 : NO_SLOT;
        }

        public static uint ReadyAtTick(PlayerSimulationState state, int slot)
        {
            if (slot == 0)
                return state.AbilityOneReadyAtTick;

            if (slot == 1)
                return state.AbilityTwoReadyAtTick;

            return slot == 2 ? state.AbilityThreeReadyAtTick : uint.MaxValue;
        }

        public static PlayerSimulationState WithReadyAtTick(PlayerSimulationState state, int slot, uint tick)
        {
            if (slot == 0)
                state.AbilityOneReadyAtTick = tick;
            else if (slot == 1)
                state.AbilityTwoReadyAtTick = tick;
            else if (slot == 2)
                state.AbilityThreeReadyAtTick = tick;

            return state;
        }

        /// <summary>Готова ли способность слота: есть definition, вышел кулдаун и хватает ресурса.</summary>
        public static bool CanUse(PlayerSimulationState state, AbilitySlots slots, int slot, uint tick)
        {
            AbilityDefinition definition = slots.At(slot);

            if (definition == null || state.IsDead)
                return false;

            if (tick < ReadyAtTick(state, slot))
                return false;

            return state.AbilityResource >= definition.ResourceCost;
        }

        /// <summary>Списывает ресурс и заводит кулдаун от текущего тика.</summary>
        public static PlayerSimulationState Use(PlayerSimulationState state, AbilityDefinition definition, int slot, uint tick)
        {
            state.AbilityResource -= definition.ResourceCost;

            if (state.AbilityResource < 0f)
                state.AbilityResource = 0f;

            return WithReadyAtTick(state, slot, tick + (uint)definition.CooldownTicks);
        }
    }
}

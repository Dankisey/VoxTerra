using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    /// <summary>Заводит запрос применения в тик, с которого у способности начинается активная фаза.</summary>
    /// <remarks>
    /// Старт, заряды и откат уже посчитал шаг владельца — здесь только перевод случившегося
    /// в запрос. Момент берётся из <see cref="AbilityRules.ActiveStartTickOf"/>, а не из текущей фазы:
    /// однотиковую активную фазу по фазе не поймать. Сверка с тиком команды не даёт replay FishNet
    /// выпустить эффекты дважды.
    /// </remarks>
    public sealed class CreateAbilityUsageRequestsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const ushort EMPTY_SLOT_ID = 0;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _sources;

        public CreateAbilityUsageRequestsSystem(Contexts contexts, CombatCatalog catalog)
        {
            _game = contexts.game;
            _catalog = catalog;
            _sources = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Input, GameMatcher.AbilityLoadout, GameMatcher.CombatActionState)
                .NoneOf(GameMatcher.Dead)
            );
        }

        public void Execute()
        {
            List<GameEntity> sources = _sources.GetEntities(_buffer);

            if (sources.Count == 0)
                return;

            sources.Sort(_byNetworkId);

            foreach (GameEntity source in sources)
                CreateRequestIfActivatedThisTick(source);
        }

        private void CreateRequestIfActivatedThisTick(GameEntity source)
        {
            CombatActionStateComponent action = source.combatActionState;

            if (action.ActionId != (ushort)CombatActionId.Ability)
                return;

            ushort abilityId = AbilityIdOf(source.abilityLoadout, action.ComboIndex);
            AbilityDefinition definition = abilityId == EMPTY_SLOT_ID ? null : _catalog.Definitions.AbilityById(abilityId);

            if (definition == null)
                return;

            InputCommand input = source.input.Value;
            bool isActiveStartTick = AbilityRules.ActiveStartTickOf(action.ActionStartedAtTick, definition) == input.ClaimedTick;

            if (isActiveStartTick == false)
                return;

            GameEntity request = _game.CreateEntity();
            request.AddAbilityUsageRequest(
                source.networkId.Value,
                abilityId,
                action.RequestId,
                input.ClaimedTick,
                action.LockedYaw,
                input.Pitch,
                input.CombatZoom,
                input.CameraPosition,
                ClaimedTargetOf(source),
                input.Yaw,
                input.AimPoint
            );
        }

        /// <remarks>Компонент цели кладёт шаг владельца; пока он ни разу не писал, цели нет.</remarks>
        private static uint ClaimedTargetOf(GameEntity source)
        {
            return source.hasCombatActionTarget ? source.combatActionTarget.Value : AimedTargetRules.NO_TARGET;
        }

        private static ushort AbilityIdOf(AbilityLoadoutComponent loadout, byte slot)
        {
            return slot switch
            {
                AbilityRules.FIRST_SLOT => loadout.AbilityOneId,

                AbilityRules.SECOND_SLOT => loadout.AbilityTwoId,

                AbilityRules.THIRD_SLOT => loadout.AbilityThreeId,

                _ => EMPTY_SLOT_ID
            };
        }
    }
}

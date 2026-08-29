using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    /// <summary>Заводит запрос применения в первый тик активной фазы способности.</summary>
    /// <remarks>
    /// Старт, стоимость и кулдаун считает предсказываемый шаг владельца, поэтому здесь
    /// решения нет — только перевод уже случившегося действия в запрос общего pipeline.
    /// Фаза сверяется с тиком последней команды: FishNet переигрывает тики владельца, и без
    /// этой сверки одна способность выпустила бы эффекты несколько раз.
    /// </remarks>
    public sealed class CreateAbilityUsageRequestsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly GameContext _game;
        private readonly IGroup<GameEntity> _sources;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId =
            (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public CreateAbilityUsageRequestsSystem(Contexts contexts)
        {
            _game = contexts.game;
            _sources = _game.GetGroup(GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Input,
                GameMatcher.AbilityLoadout,
                GameMatcher.CombatActionState).NoneOf(GameMatcher.Dead));
        }

        public void Execute()
        {
            List<GameEntity> sources = _sources.GetEntities(_buffer);

            if (sources.Count == 0)
                return;

            sources.Sort(_byNetworkId);

            for (int index = 0; index < sources.Count; index++)
                CreateRequestIfStartedThisTick(sources[index]);
        }

        private void CreateRequestIfStartedThisTick(GameEntity source)
        {
            CombatActionStateComponent action = source.combatActionState;

            if (action.ActionId != (ushort)CombatActionId.Ability
                || action.PhaseIndex != (byte)CombatActionPhase.Active
                || action.PhaseStartedAtTick != source.input.Value.ClaimedTick)
            {
                return;
            }

            ushort abilityId = AbilityIdOf(source.abilityLoadout, action.ComboIndex);

            if (abilityId == 0)
                return;

            GameEntity request = _game.CreateEntity();
            request.AddAbilityUsageRequest(
                source.networkId.Value,
                abilityId,
                action.RequestId,
                action.PhaseStartedAtTick,
                action.LockedYaw,
                source.input.Value.Pitch,
                source.input.Value.CombatZoom);
        }

        private static ushort AbilityIdOf(AbilityLoadoutComponent loadout, byte slot)
        {
            if (slot == 0)
                return loadout.AbilityOneId;

            if (slot == 1)
                return loadout.AbilityTwoId;

            return slot == 2 ? loadout.AbilityThreeId : (ushort)0;
        }
    }
}

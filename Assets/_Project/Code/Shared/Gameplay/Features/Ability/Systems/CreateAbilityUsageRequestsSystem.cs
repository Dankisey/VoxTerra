using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    /// <summary>Заводит запрос применения в тик, с которого у способности начинается активная фаза.</summary>
    /// <remarks>
    /// Старт, стоимость и кулдаун считает предсказываемый шаг владельца, поэтому здесь
    /// решения нет — только перевод уже случившегося действия в запрос общего pipeline.
    ///
    /// <b>Момент считается из definition, а не из текущей фазы, и это не вкусовщина.</b>
    /// Фазы двигает <see cref="CombatActionStateMachine"/> в самом конце шага владельца, и
    /// новая фаза всегда начинается со следующего тика. У способности с активной фазой длиной
    /// в один тик это значит, что фаза кончается в том же шаге, в котором началась: состояния
    /// «сейчас Active, и началась она сегодня» не существует ни на одном тике. Восемь из
    /// девяти способностей класса живут именно с одним тиком, и проверка по текущей фазе
    /// не пропускала ни одну из них — работал только пинок с двумя тиками.
    ///
    /// Начало активной фазы — это <c>ActionStartedAtTick + WindupTicks</c>, но не раньше
    /// следующего тика после старта: замах нулевой длины всё равно занимает тот тик, в котором
    /// действие началось.
    ///
    /// Сверка с тиком последней команды остаётся: FishNet переигрывает тики владельца, и без
    /// неё одна способность выпустила бы эффекты несколько раз.
    /// </remarks>
    public sealed class CreateAbilityUsageRequestsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _sources;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId =
            (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public CreateAbilityUsageRequestsSystem(Contexts contexts, CombatCatalog catalog)
        {
            _game = contexts.game;
            _catalog = catalog;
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
                CreateRequestIfActivatedThisTick(sources[index]);
        }

        private void CreateRequestIfActivatedThisTick(GameEntity source)
        {
            CombatActionStateComponent action = source.combatActionState;

            if (action.ActionId != (ushort)CombatActionId.Ability)
                return;

            ushort abilityId = AbilityIdOf(source.abilityLoadout, action.ComboIndex);

            if (abilityId == 0)
                return;

            AbilityDefinition definition = _catalog.Definitions.AbilityById(abilityId);

            if (definition == null)
                return;

            uint tick = source.input.Value.ClaimedTick;

            if (ActiveStartTickOf(action, definition) != tick)
                return;

            GameEntity request = _game.CreateEntity();
            request.AddAbilityUsageRequest(
                source.networkId.Value,
                abilityId,
                action.RequestId,
                tick,
                action.LockedYaw,
                source.input.Value.Pitch,
                source.input.Value.CombatZoom);
        }

        /// <summary>Тик, с которого способность бьёт. Замах короче тика всё равно занимает тик.</summary>
        private static uint ActiveStartTickOf(CombatActionStateComponent action, AbilityDefinition definition)
        {
            uint windup = definition.WindupTicks > 1 ? (uint)definition.WindupTicks : 1u;

            return action.ActionStartedAtTick + windup;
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

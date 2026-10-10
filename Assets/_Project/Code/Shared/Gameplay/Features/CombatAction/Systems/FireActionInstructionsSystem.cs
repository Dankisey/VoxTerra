using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using Entitas;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Systems
{
    /// <summary>Выпускает эффекты инструкций боевых действий, чей момент настал в этом шаге.</summary>
    /// <remarks>
    /// Одна система на удары оружия, способности и атаки мобов: действие находится по номеру
    /// из его состояния, а момент каждой инструкции считается из definition (<see cref="ActionTriggerClock"/>)
    /// по заявленному тику шага, а не ловится по текущей фазе. Старт, заряды и откат уже посчитал шаг
    /// владельца — здесь только перевод случившегося в эффекты.
    ///
    /// Проверки у двух способов выбрать цели разные: объём удара судится
    /// строгой лаг-компенсацией (<see cref="StrikeVolumeJudge"/>), остальные выборы берут цели в окне
    /// отката, а вне его — нынешние (<see cref="ActionTargetResolver"/>), и отбрасывают только шаг из будущего.
    /// Исполнители идут по <c>NetworkId</c>, цели тоже: от порядка зависит порядок запросов.
    ///
    /// Инструкцию с выстрелом из заряда (стрела лука) исполняет не она, а <c>LaunchChargedShotsSystem</c>
    /// в фиче снарядов: скорость и сила стрелы берутся из заряда.
    ///
    /// Инструкции на событие идут после инструкций по фазам: событие «попал» отвечает на то, что они
    /// задели в этом же тике. Что случилось, помнит <see cref="ActionEventRecorder"/>; ответ на событие
    /// даётся один раз за запуск действия.
    /// </remarks>
    public sealed class FireActionInstructionsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const float FULL_POTENCY = 1f;
        private const ushort NO_DEFINITION = 0;

        /// <summary>Порядок ответа на события: «попал» последним — он отвечает и на то, что задели инструкции других событий.</summary>
        private static readonly ActionEvent[] EventsInAnswerOrder =
        {
            ActionEvent.Landed,
            ActionEvent.HitTarget
        };

        private readonly List<GameEntity> _sourceBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _sources;
        private readonly IGroup<GameEntity> _targets;
        private readonly ActionHitRecords _records;
        private readonly ActionTargetResolver _targetResolver;
        private readonly StrikeVolumeJudge _strikes;

        public FireActionInstructionsSystem(Contexts contexts, IWorld world, CombatCatalog catalog, ICombatHistory history = null)
        {
            _game = contexts.game;
            _catalog = catalog;
            _sources = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CombatActionState, GameMatcher.CanPerformCombatActions)
            );
            _targets = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Health)
                .NoneOf(GameMatcher.Dead)
            );
            _records = new ActionHitRecords(_game);
            _targetResolver = new ActionTargetResolver(_game, world, catalog, history);
            _strikes = new StrikeVolumeJudge(_game, world, catalog, history);
        }

        private uint CurrentTick => (uint)_game.simulationTick.Value;

        public void Execute()
        {
            List<GameEntity> sources = _sources.GetEntities(_sourceBuffer);

            if (sources.Count == 0)
                return;

            sources.Sort(_byNetworkId);

            List<GameEntity> targets = _targets.GetEntities(_targetBuffer);
            targets.Sort(_byNetworkId);
            _records.Refresh();

            foreach (GameEntity source in sources)
                FireDueInstructions(source, targets);
        }

        private void FireDueInstructions(GameEntity source, List<GameEntity> targets)
        {
            CombatActionState action = source.combatActionState.Value;

            if (action.DefinitionId == NO_DEFINITION)
                return;

            CombatActionDefinition definition = _catalog.Definitions.ActionById(action.DefinitionId);

            if (definition == null)
            {
                Debug.LogError($"Действия {action.DefinitionId} нет в боевом каталоге");

                return;
            }

            if (MayPerform(source, definition) == false)
                return;

            uint tick = ActionStepTiming.JudgedTickOf(source, CurrentTick);

            FirePhaseInstructions(source, definition, action, tick, targets);
            FireEventInstructions(source, definition, tick, targets);
        }

        private void FirePhaseInstructions(
            GameEntity source,
            CombatActionDefinition definition,
            CombatActionState action,
            uint tick,
            List<GameEntity> targets
        )
        {
            for (int index = 0; index < definition.Instructions.Count; index++)
            {
                ActionInstructionData instruction = definition.Instructions[index];
                bool firesNow = instruction != null
                    && ChargedShots.AreIn(instruction) == false
                    && ActionTriggerClock.FiresAt(instruction.Trigger, definition, action, tick);

                if (firesNow)
                    FireUnlessFromFuture(ActionFiring.Of(source, definition, index, tick), targets);
            }
        }

        private void FireEventInstructions(GameEntity source, CombatActionDefinition definition, uint tick, List<GameEntity> targets)
        {
            foreach (ActionEvent actionEvent in EventsInAnswerOrder)
            {
                bool isDue = ActionEventRules.IsDue(actionEvent, ActionEventRecorder.MemoryOf(source));

                if (isDue == false)
                    continue;

                FireInstructionsOn(actionEvent, source, definition, tick, targets);
                ActionEventRecorder.MarkAnswered(source, actionEvent);
            }
        }

        private void FireInstructionsOn(
            ActionEvent actionEvent,
            GameEntity source,
            CombatActionDefinition definition,
            uint tick,
            List<GameEntity> targets
        )
        {
            for (int index = 0; index < definition.Instructions.Count; index++)
            {
                ActionInstructionData instruction = definition.Instructions[index];
                bool isOnThisEvent = instruction != null
                    && instruction.Trigger is EventActionTriggerData onEvent
                    && onEvent.Event == actionEvent;

                if (isOnThisEvent)
                    FireUnlessFromFuture(ActionFiring.Of(source, definition, index, tick), targets);
            }
        }

        /// <remarks>
        /// Способность исполняет только тот, у кого она в наборе: номер в состоянии кладёт шаг по слотам,
        /// и чужой номер там значит, что состояние пришло не из шага.
        /// </remarks>
        private static bool MayPerform(GameEntity source, CombatActionDefinition definition)
        {
            bool isAbility = definition is AbilityDefinition;

            if (isAbility == false)
                return true;

            return source.hasAbilityLoadout && HasInLoadout(source.abilityLoadout, definition.Id);
        }

        private static bool HasInLoadout(AbilityLoadoutComponent loadout, ushort abilityId)
        {
            return loadout.AbilityOneId == abilityId
                || loadout.AbilityTwoId == abilityId
                || loadout.AbilityThreeId == abilityId;
        }

        private void FireUnlessFromFuture(in ActionFiring firing, List<GameEntity> targets)
        {
            if (firing.Instruction.Targeting is StrikeVolumeCombatTargetingData strike)
            {
                AbilityTargetBuffer struck = _strikes.Strike(firing, strike.Volume, targets, _records);
                ActionEventRecorder.RememberHitTarget(firing.Source, struck);

                return;
            }

            bool isFromFuture = firing.Tick > CurrentTick;

            if (isFromFuture)
                return;

            AbilityTargetBuffer picked = _targetResolver.Resolve(firing, targets);
            AbilityTargetBuffer affected = firing.IsRepeating ? WithoutAlreadyHit(firing, picked) : picked;

            Emit(firing, affected);
            ActionEventRecorder.RememberHitTarget(firing.Source, affected);

            if (firing.IsRepeating)
                RecordHits(firing, affected);
        }

        private void Emit(in ActionFiring firing, in AbilityTargetBuffer targets)
        {
            CombatEffectContext context = new(
                firing.SourceNetworkId,
                CombatActionSource.KindOf(firing.Definition),
                CombatActionSource.IdOf(firing.Action, firing.Definition),
                CombatEffectEmitter.NextBatchId(_game),
                firing.Tick,
                FULL_POTENCY,
                targets.Point,
                targets.Direction
            );

            CombatEffectEmitter.Emit(_game, _catalog.Definitions, firing.Instruction.Effects, context, targets);
        }

        private AbilityTargetBuffer WithoutAlreadyHit(in ActionFiring firing, in AbilityTargetBuffer picked)
        {
            AbilityTargetBuffer fresh = default;
            fresh.Point = picked.Point;
            fresh.Direction = picked.Direction;

            for (int index = 0; index < picked.Count; index++)
            {
                uint targetNetworkId = picked.NetworkIdAt(index);

                if (_records.WasHit(firing, targetNetworkId) == false)
                    fresh.TryAdd(targetNetworkId);
            }

            return fresh;
        }

        private void RecordHits(in ActionFiring firing, in AbilityTargetBuffer affected)
        {
            for (int index = 0; index < affected.Count; index++)
                _records.Record(firing, affected.NetworkIdAt(index));
        }
    }
}

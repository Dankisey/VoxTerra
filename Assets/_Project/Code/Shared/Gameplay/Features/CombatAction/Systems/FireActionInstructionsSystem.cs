using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using Entitas;
using UnityEngine;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Systems
{
    public sealed class FireActionInstructionsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const float FULL_POTENCY = 1f;
        private const ushort NO_DEFINITION = 0;

        private readonly ActionEvent[] _eventsInAnswerOrder =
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
        private readonly ActionEventRecorder _actionEventRecorder;
        private readonly ActionEventRules _actionEventRules;
        private readonly ActionStepTiming _actionStepTiming;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly AimedTargetRules _aimedTargetRules;
        private readonly ChargedShots _chargedShots;
        private readonly CombatActionSource _combatActionSource;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatEffectEmitter _combatEffectEmitter;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly CombatTargetingModules _combatTargetingModules;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly LookDirection _lookDirection;
        private readonly TeamRelation _teamRelation;
        private readonly VoxelRaycast _voxelRaycast;
        private readonly AbilityAimCalculator _abilityAimCalculator;

        public FireActionInstructionsSystem(Contexts contexts, IWorld world, CombatCatalog catalog,
            ActionEventRecorder actionEventRecorderDependency,
            ActionEventRules actionEventRulesDependency,
            ActionStepTiming actionStepTimingDependency,
            ActionTriggerClock actionTriggerClockDependency,
            AimedTargetRules aimedTargetRulesDependency,
            ChargedShots chargedShotsDependency,
            CombatActionSource combatActionSourceDependency,
            CombatAimOrigin combatAimOriginDependency,
            CombatEffectEmitter combatEffectEmitterDependency,
            CombatHitQuery combatHitQueryDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            CombatPoseGeometry combatPoseGeometryDependency,
            CombatPoseReader combatPoseReaderDependency,
            CombatTargetingModules combatTargetingModulesDependency,
            LivingEntityFinder livingEntityFinderDependency,
            LookDirection lookDirectionDependency,
            TeamRelation teamRelationDependency,
            VoxelRaycast voxelRaycastDependency,
            AbilityAimCalculator abilityAimCalculatorDependency,
            ICombatHistory history = null)
        {
            _abilityAimCalculator = abilityAimCalculatorDependency;
            _actionEventRecorder = actionEventRecorderDependency;
            _actionEventRules = actionEventRulesDependency;
            _actionStepTiming = actionStepTimingDependency;
            _actionTriggerClock = actionTriggerClockDependency;
            _aimedTargetRules = aimedTargetRulesDependency;
            _chargedShots = chargedShotsDependency;
            _combatActionSource = combatActionSourceDependency;
            _combatAimOrigin = combatAimOriginDependency;
            _combatEffectEmitter = combatEffectEmitterDependency;
            _combatHitQuery = combatHitQueryDependency;
            _combatInvulnerability = combatInvulnerabilityDependency;
            _combatPoseGeometry = combatPoseGeometryDependency;
            _combatPoseReader = combatPoseReaderDependency;
            _combatTargetingModules = combatTargetingModulesDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _lookDirection = lookDirectionDependency;
            _teamRelation = teamRelationDependency;
            _voxelRaycast = voxelRaycastDependency;
            _game = contexts.game;
            _catalog = catalog;
            _sources = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CombatActionState, GameMatcher.CanPerformCombatActions)
            );
            _targets = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Health)
                .NoneOf(GameMatcher.Dead)
            );
            _records = new ActionHitRecords(_game);
            _targetResolver = new ActionTargetResolver(_game, world, catalog, history,
                aimedTargetRulesDependency: _aimedTargetRules,
                combatAimOriginDependency: _combatAimOrigin,
                combatHitQueryDependency: _combatHitQuery,
                combatPoseGeometryDependency: _combatPoseGeometry,
                combatPoseReaderDependency: _combatPoseReader,
                combatTargetingModulesDependency: _combatTargetingModules,
                livingEntityFinderDependency: _livingEntityFinder,
                lookDirectionDependency: _lookDirection,
                teamRelationDependency: _teamRelation,
                voxelRaycastDependency: _voxelRaycast,
                abilityAimCalculatorDependency: _abilityAimCalculator
            );
            _strikes = new StrikeVolumeJudge(_game, world, catalog, history,
                combatActionSourceDependency: _combatActionSource,
                combatAimOriginDependency: _combatAimOrigin,
                combatEffectEmitterDependency: _combatEffectEmitter,
                combatHitQueryDependency: _combatHitQuery,
                combatInvulnerabilityDependency: _combatInvulnerability,
                combatPoseGeometryDependency: _combatPoseGeometry,
                combatPoseReaderDependency: _combatPoseReader
            );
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
                Debug.LogError($"Action {action.DefinitionId} is missing from the combat catalog");

                return;
            }

            if (CanPerform(source, definition) == false)
                return;

            uint tick = _actionStepTiming.JudgedTickOf(source, CurrentTick);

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
                    && _chargedShots.AreIn(instruction) == false
                    && _actionTriggerClock.FiresAt(instruction.Trigger, definition, action, tick);

                if (firesNow)
                    FireUnlessFromFuture(new ActionFiring(source, definition, index, tick, actionTriggerClockDependency: _actionTriggerClock), targets);
            }
        }

        private void FireEventInstructions(GameEntity source, CombatActionDefinition definition, uint tick, List<GameEntity> targets)
        {
            foreach (ActionEvent actionEvent in _eventsInAnswerOrder)
            {
                bool isDue = _actionEventRules.IsDue(actionEvent, _actionEventRecorder.MemoryOf(source));

                if (isDue == false)
                    continue;

                FireInstructionsOn(actionEvent, source, definition, tick, targets);
                _actionEventRecorder.MarkAnswered(source, actionEvent);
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
                    && _actionTriggerClock.TryGetEventOf(instruction.Trigger, out ActionEvent triggerEvent)
                    && triggerEvent == actionEvent;

                if (isOnThisEvent)
                    FireUnlessFromFuture(new ActionFiring(source, definition, index, tick, actionTriggerClockDependency: _actionTriggerClock), targets);
            }
        }

        private bool CanPerform(GameEntity source, CombatActionDefinition definition)
        {
            bool isAbility = definition is AbilityDefinition;

            if (isAbility == false)
                return true;

            return source.hasAbilityLoadout && HasInLoadout(source.abilityLoadout, definition.Id);
        }

        private bool HasInLoadout(AbilityLoadoutComponent loadout, ushort abilityId)
        {
            return loadout.AbilityOneId == abilityId
                || loadout.AbilityTwoId == abilityId
                || loadout.AbilityThreeId == abilityId;
        }

        private void FireUnlessFromFuture(in ActionFiring firing, List<GameEntity> targets)
        {
            CombatTargetingData targeting = firing.Instruction.Targeting;
            CombatTargetingModule module = null;
            bool hasModule = targeting != null && _combatTargetingModules.TryGet(targeting.GetType(), out module);

            if (hasModule == false)
            {
                Debug.LogError("No supported targeting is set for combat instruction");

                return;
            }

            if (module.TryGetStrikeVolume(targeting, out CombatHitShapeDefinition volume))
            {
                AbilityTargetBuffer struck = _strikes.Strike(firing, volume, targets, _records);
                _actionEventRecorder.RememberHitTargetIfAny(firing.Source, struck);

                return;
            }

            bool isFromFuture = firing.Tick > CurrentTick;

            if (isFromFuture)
                return;

            AbilityTargetBuffer picked = _targetResolver.Resolve(firing, targets);
            AbilityTargetBuffer affected = firing.IsRepeating ? WithoutAlreadyHit(firing, picked) : picked;

            Emit(firing, affected);
            _actionEventRecorder.RememberHitTargetIfAny(firing.Source, affected);

            if (firing.IsRepeating)
                RecordHits(firing, affected);
        }

        private void Emit(in ActionFiring firing, in AbilityTargetBuffer targets)
        {
            CombatEffectContext context = new(
                firing.SourceNetworkId,
                _combatActionSource.KindOf(firing.Definition),
                _combatActionSource.IdOf(firing.Action, firing.Definition),
                _combatEffectEmitter.NextBatchId(_game),
                firing.Tick,
                FULL_POTENCY,
                targets.Point,
                targets.Direction
            );
            _combatEffectEmitter.Emit(_game, _catalog.Definitions, firing.Instruction.Effects, context, targets);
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

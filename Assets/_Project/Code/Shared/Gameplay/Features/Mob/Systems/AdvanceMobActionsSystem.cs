using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;

namespace _Project.Code.Shared.Gameplay.Features.Mob.Systems
{
    public sealed class AdvanceMobActionsSystem : IteratingSystem
    {
        private const uint NOTHING_HELD = 0u;

        private readonly GameContext _game;
        private readonly CombatCatalogData _definitions;
        private readonly MobSettings _settings;
        private readonly MobStrikeReachJudge _reach;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly MovementStep _movementStep;
        private readonly WindupTracking _windupTracking;
        private readonly ActionEventRules _actionEventRules;
        private readonly ActionEventRecorder _actionEventRecorder;

        public AdvanceMobActionsSystem(Contexts contexts, CombatCatalog catalog, MobSettings settings,
            CharacterCapabilityRules characterCapabilityRulesDependency,
            CombatActionStateMachine combatActionStateMachineDependency,
            LivingEntityFinder livingEntityFinderDependency,
            MovementStep movementStepDependency,
            WindupTracking windupTrackingDependency,
            BodyHitboxFinder bodyHitboxFinder,
            CombatHitQuery combatHitQuery,
            StrikeVolumeFinder strikeVolumeFinder,
            ActionEventRules actionEventRules,
            ActionEventRecorder actionEventRecorder
        )
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.CombatActionState, GameMatcher.Alive))
        {
            _actionEventRecorder = actionEventRecorder;
            _actionEventRules = actionEventRules;
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _combatActionStateMachine = combatActionStateMachineDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _movementStep = movementStepDependency;
            _windupTracking = windupTrackingDependency;
            _reach = new MobStrikeReachJudge(bodyHitboxFinder, combatHitQuery, strikeVolumeFinder, movementStep: _movementStep);
            _game = contexts.game;
            _definitions = catalog.Definitions;
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            CombatActionState action = entity.combatActionState.Value;
            uint tick = (uint)_game.simulationTick.Value;

            if (_characterCapabilityRules.IsStaggered(action))
            {
                if (tick >= action.PhaseEndsAtTick)
                    entity.ReplaceCombatActionState(_combatActionStateMachine.AdvanceStagger(action, tick));

                return;
            }

            bool hasNoAction = action.ActionId == (ushort)CombatActionId.None;

            if (hasNoAction)
                return;

            CombatActionDefinition definition = _definitions.ActionById(action.DefinitionId);

            if (HasLandedHitBeforeFollowUp(entity, action, definition))
            {
                CombatActionState followUp = _combatActionStateMachine.StartedAction(action, CombatActionId.CreatureAttack, definition.HitFollowUp, tick);
                entity.ReplaceCombatActionState(followUp.WithLockedYaw(action.LockedYaw));

                return;
            }

            if (HasGrabbedNothing(entity, action))
            {
                entity.ReplaceCombatActionState(_combatActionStateMachine.EndedEarly(action, tick));

                return;
            }

            if (TryFindEmptyHandAction(entity, action, definition, tick, out CombatActionDefinition emptyHand))
            {
                CombatActionState puzzled = _combatActionStateMachine.StartedAction(action, CombatActionId.CreatureAttack, emptyHand, tick);
                entity.ReplaceCombatActionState(puzzled.WithLockedYaw(action.LockedYaw));

                return;
            }

            if (entity.hasRotation && _windupTracking.IsTracking(action, definition, tick))
            {
                if (IsOutOfReach(entity, definition))
                {
                    entity.ReplaceCombatActionState(_combatActionStateMachine.EndedEarly(action, tick));

                    return;
                }

                action = action.WithLockedYaw(_movementStep.YawOf(entity.rotation.Value));
            }

            entity.ReplaceCombatActionState(_combatActionStateMachine.AdvanceAction(action, tick, definition));
        }

        private bool HasLandedHitBeforeFollowUp(GameEntity mob, CombatActionState action, CombatActionDefinition definition)
        {
            bool hasFollowUp = definition != null && definition.HitFollowUp != null;
            bool isActive = action.PhaseIndex == (byte)CombatActionPhase.Active;

            if (hasFollowUp == false || isActive == false)
                return false;

            return _actionEventRules.HasHappened(ActionEvent.HitTarget, _actionEventRecorder.MemoryOf(mob));
        }

        private bool HasGrabbedNothing(GameEntity mob, CombatActionState action)
        {
            bool holdsInThisAction = mob.hasHoldingBody && mob.holdingBody.ActionInstanceId == action.ActionInstanceId;

            return holdsInThisAction && mob.holdingBody.BodyNetworkId == NOTHING_HELD;
        }

        private bool TryFindEmptyHandAction(GameEntity mob, CombatActionState action, CombatActionDefinition definition, uint tick, out CombatActionDefinition emptyHand)
        {
            emptyHand = null;
            bool holdsInThisAction = mob.hasHoldingBody && mob.holdingBody.ActionInstanceId == action.ActionInstanceId;
            bool isBeforeThrow = definition != null && tick < action.ActionStartedAtTick + (uint)definition.WindupTicks;

            if (holdsInThisAction == false || isBeforeThrow == false)
                return false;

            if (_livingEntityFinder.Find(_game, mob.holdingBody.BodyNetworkId) != null)
                return false;

            emptyHand = _definitions.ActionById(mob.holdingBody.EmptyHandActionId);

            return emptyHand != null;
        }

        private bool IsOutOfReach(GameEntity mob, CombatActionDefinition definition)
        {
            if (IsReachChecked(mob, definition) == false)
                return false;

            GameEntity target = mob.hasMobTarget ? _livingEntityFinder.Find(_game, mob.mobTarget.NetworkId) : null;

            return target == null || _reach.IsInReach(mob, target, definition, _settings.AttackCancelMargin) == false;
        }

        private bool IsReachChecked(GameEntity mob, CombatActionDefinition definition)
        {
            MobSpeciesDefinition species = mob.hasMobSpeciesId ? _settings.SpeciesById(mob.mobSpeciesId.Value) : null;

            return species != null && species.TryGetAttackOf(definition.Id, out MobAttackOption attack) && attack.IsReachChecked;
        }
    }
}

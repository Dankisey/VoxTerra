using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Mob.Systems
{
    public sealed class AdvanceMobActionsSystem : IteratingSystem
    {
        private const uint NOTHING_HELD = 0u;

        private readonly GameContext _game;
        private readonly CombatCatalogData _definitions;
        private readonly MobSettings _settings;
        private readonly MobStrikeReachJudge _reach = new MobStrikeReachJudge();

        public AdvanceMobActionsSystem(Contexts contexts, CombatCatalog catalog, MobSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.CombatActionState, GameMatcher.Alive))
        {
            _game = contexts.game;
            _definitions = catalog.Definitions;
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            CombatActionState action = entity.combatActionState.Value;
            uint tick = (uint)_game.simulationTick.Value;

            if (CombatActionStateMachine.IsStaggered(action))
            {
                if (tick >= action.PhaseEndsAtTick)
                    entity.ReplaceCombatActionState(CombatActionStateMachine.AdvanceStagger(action, tick));

                return;
            }

            bool hasNoAction = action.ActionId == (ushort)CombatActionId.None;

            if (hasNoAction)
                return;

            CombatActionDefinition definition = _definitions.ActionById(action.DefinitionId);

            if (HasLandedHitBeforeFollowUp(entity, action, definition))
            {
                CombatActionState followUp = CombatActionStateMachine.StartedAction(action, CombatActionId.CreatureAttack, definition.HitFollowUp, tick);
                entity.ReplaceCombatActionState(followUp.WithLockedYaw(action.LockedYaw));

                return;
            }

            if (HasGrabbedNothing(entity, action))
            {
                entity.ReplaceCombatActionState(CombatActionStateMachine.EndedEarly(action, tick));

                return;
            }

            if (TryFindEmptyHandAction(entity, action, definition, tick, out CombatActionDefinition emptyHand))
            {
                CombatActionState puzzled = CombatActionStateMachine.StartedAction(action, CombatActionId.CreatureAttack, emptyHand, tick);
                entity.ReplaceCombatActionState(puzzled.WithLockedYaw(action.LockedYaw));

                return;
            }

            if (entity.hasRotation && WindupTracking.IsTracking(action, definition, tick))
            {
                if (IsOutOfReach(entity, definition))
                {
                    entity.ReplaceCombatActionState(CombatActionStateMachine.EndedEarly(action, tick));

                    return;
                }

                action = action.WithLockedYaw(MovementStep.YawOf(entity.rotation.Value));
            }

            entity.ReplaceCombatActionState(CombatActionStateMachine.AdvanceAction(action, tick, definition));
        }

        private static bool HasLandedHitBeforeFollowUp(GameEntity mob, CombatActionState action, CombatActionDefinition definition)
        {
            bool hasFollowUp = definition != null && definition.HitFollowUp != null;
            bool isActive = action.PhaseIndex == (byte)CombatActionPhase.Active;

            if (hasFollowUp == false || isActive == false)
                return false;

            return ActionEventRules.HasHappened(ActionEvent.HitTarget, ActionEventRecorder.MemoryOf(mob));
        }

        private static bool HasGrabbedNothing(GameEntity mob, CombatActionState action)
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

            if (LivingEntityFinder.Find(_game, mob.holdingBody.BodyNetworkId) != null)
                return false;

            emptyHand = _definitions.ActionById(mob.holdingBody.EmptyHandActionId);

            return emptyHand != null;
        }

        private bool IsOutOfReach(GameEntity mob, CombatActionDefinition definition)
        {
            if (IsReachChecked(mob, definition) == false)
                return false;

            GameEntity target = mob.hasMobTarget ? LivingEntityFinder.Find(_game, mob.mobTarget.NetworkId) : null;

            return target == null || _reach.IsInReach(mob, target, definition, _settings.AttackCancelMargin) == false;
        }

        private bool IsReachChecked(GameEntity mob, CombatActionDefinition definition)
        {
            MobSpeciesDefinition species = mob.hasMobSpeciesId ? _settings.SpeciesById(mob.mobSpeciesId.Value) : null;

            return species != null && species.TryGetAttackOf(definition.Id, out MobAttackOption attack) && attack.IsReachChecked;
        }
    }
}

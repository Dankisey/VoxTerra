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
    /// <remarks>
    /// У игрока это делает шаг владельца в конце своего тика, у существа — эта система: его никто
    /// не предсказывает, и состояние лежит в компоненте. Атака, которая копит заряд, у существа
    /// кончается сразу: держать кнопку некому. Замах, который следит за целью, система же и отменяет,
    /// если строка таблицы атак проверяет досягаемость, а враг ушёл из объёма удара до фиксации курса.
    /// Попадание в активной фазе переводит в ответное действие (<see cref="CombatActionDefinition.HitFollowUp"/>)
    /// новым запуском: его фазы считаются от своего начала, и клиент видит, чем кончился удар.
    /// Рука, не нашедшая своего, обрывает замах; схваченного убили до броска — существо переходит в действие пустой руки.
    /// </remarks>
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
                // Поздний ИИ стартует в этом же тике; шаг игрока начинает следующее действие только в следующем.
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

            // Пока замах следит за целью, курс удара едет за доворотом корпуса; после фиксации замирает.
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

        /// <remarks>Своего под рукой не нашлось — бросать нечего, и замах тихо обрывается.</remarks>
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

        /// <remarks>Врага не стало — бить некого; отменяет только строка, которая проверяет досягаемость.</remarks>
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

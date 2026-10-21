using _Project.Code.Shared.AI;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.World;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems
{
    /// <remarks>
    /// Решения существ друг от друга не зависят, поэтому порядок обхода не важен.
    /// Система — единственный владелец памяти о враге, состояния и намерений: выбор и снимок только читают.
    /// Признак «настороже» для зрителей — та же память о враге, поэтому его пишет тоже она, каждый тик.
    /// </remarks>
    public sealed class DecideMobBehaviourSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly MobSettings _settings;
        private readonly MobBrain _brain;
        private readonly MobTargetSelector _targets;
        private readonly MobSituationReader _situations;

        public DecideMobBehaviourSystem(Contexts contexts, MobSettings settings, MobBrain brain, WorldSeed seed)
            : base(contexts.game, GameMatcher.AllOf(
                    GameMatcher.Mob,
                    GameMatcher.NetworkId,
                    GameMatcher.MobSpeciesId,
                    GameMatcher.MobBehaviourState,
                    GameMatcher.Position,
                    GameMatcher.Health
                )
                .NoneOf(GameMatcher.Dead)
            )
        {
            _game = contexts.game;
            _settings = settings;
            _brain = brain;
            _targets = new MobTargetSelector(contexts.game);
            _situations = new MobSituationReader(contexts.game, settings, seed);
        }

        protected override void Execute(GameEntity mob)
        {
            ResetPhaseIfFullyHealed(mob);
            DecideIfDue(mob);
            mob.isMobAlert = mob.hasMobTarget;
        }

        private void DecideIfDue(GameEntity mob)
        {
            uint tick = (uint)_game.simulationTick.Value;
            MobBehaviourStateComponent state = mob.mobBehaviourState;

            if (_targets.CanKeepCurrentTarget(mob) == false)
                ForgetTarget(mob);

            if (tick < state.NextDecisionTick)
                return;

            MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);
            MobBehaviourDefinition behaviour = species?.Behaviour;

            if (behaviour == null || behaviour.StateCount == 0)
                return;

            MobTargetChoice targetChoice = ChooseTarget(mob, behaviour, tick);
            ApplyTargetChoice(mob, targetChoice);

            MobSituation situation = _situations.Read(mob, species, tick);
            MobDecision decision = _brain.Decide(behaviour, state.StateIndex, state.EnteredAtTick, situation);

            Apply(mob, decision, tick);
        }

        /// <remarks>Состояние со слепотой к врагам (возврат домой) забывает цель, а не выбирает новую.</remarks>
        private MobTargetChoice ChooseTarget(GameEntity mob, MobBehaviourDefinition behaviour, uint tick)
        {
            bool isBlindToEnemies = _brain.IgnoresEnemies(behaviour, mob.mobBehaviourState.StateIndex);

            return isBlindToEnemies ? MobTargetChoice.Forget : _targets.Choose(mob, behaviour, tick);
        }

        private static void ApplyTargetChoice(GameEntity mob, MobTargetChoice choice)
        {
            switch (choice.Kind)
            {
                case MobTargetChoiceKind.Forget:
                    ForgetTarget(mob);

                    break;

                case MobTargetChoiceKind.Remember:
                    mob.ReplaceMobTarget(choice.NetworkId, choice.Position, choice.SeenAtTick, choice.IsProvoked);

                    if (choice.ClearsIgnore)
                        mob.RemoveMobIgnoredTarget();

                    break;
            }
        }

        private static void Apply(GameEntity mob, MobDecision decision, uint tick)
        {
            mob.ReplaceMobBehaviourState(decision.StateIndex, decision.EnteredAtTick, decision.NextDecisionTick);

            if (decision.ChangesCombatPhase)
                mob.ReplaceMobCombatPhase(decision.CombatPhase);

            if (decision.ForgetsTarget)
                ForgetTarget(mob);

            ApplyMove(mob, decision);
            ApplyLook(mob, decision);

            if (decision.WantsAttack)
                mob.ReplaceMobAttackSelfRequest(decision.AttackYaw, (byte)decision.AttackIndex);

            bool changesStatuses = decision.ApplyStatusId != 0 || decision.DispelStatusId != 0;

            if (changesStatuses)
                mob.ReplaceMobStatusSelfRequest(decision.ApplyStatusId, decision.DispelStatusId);

            if (decision.HealsFully)
            {
                mob.isMobFullHealSelfRequest = true;
                mob.isMobCombatPhaseResetSelfRequest = true;
            }

            if (decision.IgnoredTargetId != 0u)
                mob.ReplaceMobIgnoredTarget(decision.IgnoredTargetId, tick + (uint)decision.IgnoreTicks);
        }

        private static void ResetPhaseIfFullyHealed(GameEntity mob)
        {
            bool hasFinishedHealing = mob.isMobCombatPhaseResetSelfRequest && mob.health.Current >= mob.health.Max;

            if (hasFinishedHealing == false)
                return;

            if (mob.hasMobCombatPhase)
                mob.ReplaceMobCombatPhase(0);

            mob.isMobCombatPhaseResetSelfRequest = false;
        }

        private static void ApplyMove(GameEntity mob, MobDecision decision)
        {
            switch (decision.Move)
            {
                case MobMoveOrder.Stop:
                    if (mob.hasMobMoveGoal)
                        mob.RemoveMobMoveGoal();

                    break;

                case MobMoveOrder.GoTo:
                    mob.ReplaceMobMoveGoal(decision.Goal, decision.SpeedShare, decision.StopDistance, false);

                    break;

                case MobMoveOrder.RunStraight:
                    mob.ReplaceMobMoveGoal(decision.Goal, decision.SpeedShare, decision.StopDistance, true);

                    break;
            }
        }

        private static void ApplyLook(GameEntity mob, MobDecision decision)
        {
            if (decision.HasLookGoal)
                mob.ReplaceMobLookGoal(decision.LookGoal, decision.LooksWhileMoving);
            else if (mob.hasMobLookGoal)
                mob.RemoveMobLookGoal();
        }

        private static void ForgetTarget(GameEntity mob)
        {
            if (mob.hasMobTarget)
                mob.RemoveMobTarget();
        }
    }
}

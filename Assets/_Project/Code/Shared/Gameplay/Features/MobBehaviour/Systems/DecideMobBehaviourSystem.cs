using _Project.Code.Shared.AI;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.World;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Pack;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems
{
    public sealed class DecideMobBehaviourSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly MobSettings _settings;
        private readonly MobBrain _brain;
        private readonly MobTargetSelector _targets;
        private readonly MobSituationReader _situations;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly MobAttackerHistory _mobAttackerHistory;
        private readonly MobAttackStarter _mobAttackStarter;
        private readonly MobChaseRange _mobChaseRange;
        private readonly MobTargetMemory _mobTargetMemory;
        private readonly PackAttackPermissionRules _packAttackPermissionRules;
        private readonly TeamRelation _teamRelation;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly GrabActionFinder _grabActionFinder;
        private readonly StrikeVolumeFinder _strikeVolumeFinder;
        private readonly MovementStep _movementStep;

        public DecideMobBehaviourSystem(Contexts contexts, MobSettings settings, MobBrain brain, WorldSeed seed,
            BodyHitboxFinder bodyHitboxFinderDependency,
            LivingEntityFinder livingEntityFinderDependency,
            MobAttackerHistory mobAttackerHistoryDependency,
            MobAttackStarter mobAttackStarterDependency,
            MobChaseRange mobChaseRangeDependency,
            MobTargetMemory mobTargetMemoryDependency,
            PackAttackPermissionRules packAttackPermissionRulesDependency,
            TeamRelation teamRelationDependency,
            CharacterCapabilityRules characterCapabilityRulesDependency,
            CombatHitQuery combatHitQueryDependency,
            GrabActionFinder grabActionFinderDependency,
            StrikeVolumeFinder strikeVolumeFinderDependency,
            MovementStep movementStepDependency
        )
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
            _movementStep = movementStepDependency;
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _combatHitQuery = combatHitQueryDependency;
            _grabActionFinder = grabActionFinderDependency;
            _strikeVolumeFinder = strikeVolumeFinderDependency;
            _bodyHitboxFinder = bodyHitboxFinderDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _mobAttackerHistory = mobAttackerHistoryDependency;
            _mobAttackStarter = mobAttackStarterDependency;
            _mobChaseRange = mobChaseRangeDependency;
            _mobTargetMemory = mobTargetMemoryDependency;
            _packAttackPermissionRules = packAttackPermissionRulesDependency;
            _teamRelation = teamRelationDependency;
            _game = contexts.game;
            _settings = settings;
            _brain = brain;
            _targets = new MobTargetSelector(contexts.game,
                livingEntityFinderDependency: _livingEntityFinder,
                mobAttackerHistoryDependency: _mobAttackerHistory,
                mobChaseRangeDependency: _mobChaseRange,
                mobTargetMemoryDependency: _mobTargetMemory,
                teamRelationDependency: _teamRelation
            );
            _situations = new MobSituationReader(contexts.game, settings, seed,
                bodyHitboxFinderDependency: _bodyHitboxFinder,
                livingEntityFinderDependency: _livingEntityFinder,
                mobAttackStarterDependency: _mobAttackStarter,
                packAttackPermissionRulesDependency: _packAttackPermissionRules,
                combatHitQuery: _combatHitQuery,
                strikeVolumeFinder: _strikeVolumeFinder,
                capabilities: _characterCapabilityRules,
                grabActionFinderDependency: _grabActionFinder,
                movementStep: _movementStep
            );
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

        private MobTargetChoice ChooseTarget(GameEntity mob, MobBehaviourDefinition behaviour, uint tick)
        {
            bool isBlindToEnemies = _brain.IgnoresEnemies(behaviour, mob.mobBehaviourState.StateIndex);

            return isBlindToEnemies ? new MobTargetChoice(MobTargetChoiceKind.Forget) : _targets.Choose(mob, behaviour, tick);
        }

        private void ApplyTargetChoice(GameEntity mob, MobTargetChoice choice)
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

        private void Apply(GameEntity mob, MobDecision decision, uint tick)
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

        private void ResetPhaseIfFullyHealed(GameEntity mob)
        {
            bool hasFinishedHealing = mob.isMobCombatPhaseResetSelfRequest && mob.health.Current >= mob.health.Max;

            if (hasFinishedHealing == false)
                return;

            if (mob.hasMobCombatPhase)
                mob.ReplaceMobCombatPhase(0);

            mob.isMobCombatPhaseResetSelfRequest = false;
        }

        private void ApplyMove(GameEntity mob, MobDecision decision)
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

        private void ApplyLook(GameEntity mob, MobDecision decision)
        {
            if (decision.HasLookGoal)
                mob.ReplaceMobLookGoal(decision.LookGoal, decision.LooksWhileMoving);
            else if (mob.hasMobLookGoal)
                mob.RemoveMobLookGoal();

            mob.isMobLooksWhileMoving = decision.HasLookGoal && decision.LooksWhileMoving;
        }

        private void ForgetTarget(GameEntity mob)
        {
            if (mob.hasMobTarget)
                mob.RemoveMobTarget();
        }
    }
}

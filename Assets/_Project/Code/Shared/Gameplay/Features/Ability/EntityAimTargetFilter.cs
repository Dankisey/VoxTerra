using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    public sealed class EntityAimTargetFilter : IAimTargetFilter
    {
        private readonly GameContext _game;
        private readonly GameEntity _owner;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly MobFactionRules _mobFactionRules;
        private readonly PlayerInteraction _playerInteraction;
        private readonly TeamRelation _teamRelation;

        public EntityAimTargetFilter(GameContext game, GameEntity owner,
            LivingEntityFinder livingEntityFinderDependency,
            MobFactionRules mobFactionRulesDependency,
            PlayerInteraction playerInteractionDependency,
            TeamRelation teamRelationDependency
        )
        {
            _livingEntityFinder = livingEntityFinderDependency;
            _mobFactionRules = mobFactionRulesDependency;
            _playerInteraction = playerInteractionDependency;
            _teamRelation = teamRelationDependency;
            _game = game;
            _owner = owner;
        }

        public bool Accepts(uint targetNetworkId, CombatTargetSide side)
        {
            GameEntity target = _livingEntityFinder.Find(_game, targetNetworkId);
            bool haveTarget = target != null && target != _owner && _owner != null;

            if (haveTarget == false)
                return false;

            bool haveTeams = target.hasTeamId && _owner.hasTeamId;
            bool haveFactions = _mobFactionRules.TryGetRelation(_owner, target, out _);
            bool areSidesKnown = haveTeams || haveFactions;

            if (areSidesKnown == false)
                return false;

            return _teamRelation.Matches(_owner, target, side) && _playerInteraction.CanAffect(_owner, target);
        }
    }
}

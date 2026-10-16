using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <remarks>
    /// На сервере спрашиваются серверные сущности, у владельца — зеркала: команду, PvP, смерть и сам
    /// признак игрока туда кладёт репликатор.
    /// </remarks>
    public sealed class EntityAimTargetFilter : IAimTargetFilter
    {
        private readonly GameContext _game;
        private readonly GameEntity _owner;

        public EntityAimTargetFilter(GameContext game, GameEntity owner)
        {
            _game = game;
            _owner = owner;
        }

        public bool Accepts(uint targetNetworkId, CombatTargetSide side)
        {
            GameEntity target = LivingEntityFinder.Find(_game, targetNetworkId);
            bool haveTarget = target != null && target != _owner && _owner != null;

            if (haveTarget == false)
                return false;

            bool haveTeams = target.hasTeamId && _owner.hasTeamId;
            bool haveFactions = MobFactionRules.TryGetRelation(_owner, target, out _);
            bool areSidesKnown = haveTeams || haveFactions;

            if (areSidesKnown == false)
                return false;

            return TeamRelation.Matches(_owner, target, side) && PlayerInteraction.CanAffect(_owner, target);
        }
    }
}

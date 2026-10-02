using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Годится ли тот, кто под перекрестием, — игрок или существо, — в цель способности: по компонентам сущностей.</summary>
    /// <remarks>
    /// На сервере спрашиваются серверные сущности, у владельца — зеркала: команду, PvP, смерть и сам
    /// признак игрока туда кладёт репликатор. Правила те же, что у эмиттера эффектов и серверной
    /// проверки цели: сторону решает <c>TeamRelation</c>, ляжет ли эффект на чужого игрока —
    /// <c>PlayerInteraction</c>. Сущность без команды союзником не бывает, и цель без неё не выбирается.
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
            bool areSidesKnown = target != null && target != _owner && target.hasTeamId && _owner.hasTeamId;

            if (areSidesKnown == false)
                return false;

            return TeamRelation.Matches(_owner, target, side) && PlayerInteraction.CanAffect(_owner, target);
        }
    }
}

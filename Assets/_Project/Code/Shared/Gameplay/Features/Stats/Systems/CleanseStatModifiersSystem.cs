using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.Stats.Systems
{
    /// <summary>Снимает с цели модификаторы статов, наложенные не союзником.</summary>
    /// <remarks>
    /// Вторая половина очистки, первая — в фиче статусов: метка это <c>ModifyStat</c>, а не статус.
    /// Свои и союзные модификаторы остаются, иначе второе дыхание гасило бы собственный клич.
    /// </remarks>
    public sealed class CleanseStatModifiersSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public CleanseStatModifiersSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.CleanseRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            CleanseRequestComponent request = entity.cleanseRequest;
            GameEntity target = StatModifierCarrierFinder.Find(_game, request.TargetNetworkId);

            if (target == null)
                return;

            CombatStatModifierBuffer modifiers = target.combatStatModifiers.Value;
            bool hasChanged = false;

            for (int index = modifiers.Count - 1; index >= 0; index--)
            {
                CombatStatModifierEntry modifier = modifiers.EntryAt(index);
                GameEntity source = _game.GetEntityWithNetworkId(modifier.SourceNetworkId);

                if (TeamRelation.AreAllies(target, source))
                    continue;

                modifiers.RemoveAt(index);
                hasChanged = true;
            }

            if (hasChanged == false)
                return;

            target.ReplaceCombatStatModifiers(modifiers);
            target.isCombatStatsDirty = true;
        }
    }
}

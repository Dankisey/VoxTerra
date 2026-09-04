using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.Stats.Systems
{
    /// <summary>Снимает с цели модификаторы статов, наложенные не союзником.</summary>
    /// <remarks>
    /// Вторая половина очистки: статусы снимает такая же система в фиче статусов. Модификаторы
    /// сюда попали не для симметрии — метка это обычный <c>ModifyStat</c>, и очистка, знающая
    /// только про статусы, её бы не сняла.
    ///
    /// Свои и союзные модификаторы остаются: иначе второе дыхание гасило бы собственный клич.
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

            if (request.TargetNetworkId == 0u)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.hasCombatStatModifiers == false)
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

using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Stats.Systems
{
    /// <summary>Кладёт модификатор в набор цели по стабильному ключу и помечает статы грязными.</summary>
    /// <remarks>
    /// Ключ — источник, definition и индекс эффекта: повторное применение той же способности
    /// продлевает свой модификатор вместо того, чтобы занять новый слот. Переполнение не
    /// молчит: набор ограничен, лишний модификатор отклоняется с явной ошибкой.
    /// </remarks>
    public sealed class ApplyStatModifierRequestsSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ApplyStatModifierRequestsSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.StatModifierRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            StatModifierRequestComponent request = entity.statModifierRequest;

            if (request.TargetNetworkId == 0u || request.StatId == 0)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.hasCombatStatModifiers == false)
                return;

            CombatStatModifierBuffer modifiers = target.combatStatModifiers.Value;
            bool applied = modifiers.TryAddOrRefresh(
                request.StatId,
                request.SourceNetworkId,
                request.DefinitionId,
                request.EffectId,
                request.Add,
                request.Multiply,
                request.DurationTicks,
                request.RemoveOnDeath,
                request.OriginalTick);

            if (applied == false)
            {
                Debug.LogError(
                    "Набор модификаторов переполнен: сущность "
                    + request.TargetNetworkId
                    + " не приняла стат "
                    + request.StatId
                    + " от definition "
                    + request.DefinitionId);

                return;
            }

            target.ReplaceCombatStatModifiers(modifiers);
            target.isCombatStatsDirty = true;
        }
    }
}

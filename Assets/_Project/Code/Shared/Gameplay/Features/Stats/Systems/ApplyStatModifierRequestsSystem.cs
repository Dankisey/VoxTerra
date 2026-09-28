using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Stats.Systems
{
    /// <remarks>
    /// Ключ модификатора — источник, definition и индекс эффекта: повторное применение продлевает
    /// свой модификатор, а не занимает новый слот. Переполнение не молчит. На мёртвую цель
    /// модификатор не ложится, как и статус: без флага снятия смертью возрождение его не снимает.
    /// </remarks>
    public sealed class ApplyStatModifierRequestsSystem : IteratingSystem
    {
        private const ushort NO_STAT_ID = 0;

        private readonly GameContext _game;

        public ApplyStatModifierRequestsSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.StatModifierRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            StatModifierRequestComponent request = entity.statModifierRequest;

            if (request.StatId == NO_STAT_ID)
                return;

            GameEntity target = StatModifierCarrierFinder.Find(_game, request.TargetNetworkId);
            bool canReceiveModifier = target != null && target.isDead == false;

            if (canReceiveModifier == false)
                return;

            CombatStatModifierBuffer modifiers = target.combatStatModifiers.Value;

            bool isApplied = modifiers.TryAddOrRefresh(
                request.StatId,
                request.SourceNetworkId,
                request.DefinitionId,
                request.EffectId,
                request.Add,
                request.Multiply,
                request.DurationTicks,
                request.RemoveOnDeath,
                request.OriginalTick
            );

            if (isApplied == false)
            {
                Debug.LogError(
                    $"Набор модификаторов переполнен: сущность {request.TargetNetworkId} "
                    + $"не приняла стат {request.StatId} от definition {request.DefinitionId}"
                );

                return;
            }

            target.ReplaceCombatStatModifiers(modifiers);
            target.isCombatStatsDirty = true;
        }
    }
}

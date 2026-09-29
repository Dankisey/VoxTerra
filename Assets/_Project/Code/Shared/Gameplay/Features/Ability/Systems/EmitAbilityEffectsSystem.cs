using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    /// <summary>Отдаёт эффекты способности общему эмиттеру одной пачкой.</summary>
    /// <remarks>Механики здесь нет: новая комбинация тех же эффектов не требует нового кода.</remarks>
    public sealed class EmitAbilityEffectsSystem : IteratingSystem
    {
        private const float FULL_POTENCY = 1f;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;

        public EmitAbilityEffectsSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.AbilityUsageRequest, GameMatcher.AbilityUsageValidated, GameMatcher.AbilityTargets))
        {
            _game = contexts.game;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            AbilityUsageRequestComponent usage = entity.abilityUsageRequest;
            AbilityDefinition definition = _catalog.Definitions.AbilityById(usage.AbilityId);

            if (definition == null)
                return;

            AbilityTargetBuffer targets = entity.abilityTargets.Value;
            CombatEffectContext context = new(
                usage.SourceNetworkId,
                CombatSourceKind.Ability,
                definition.Id,
                CombatEffectEmitter.NextBatchId(_game),
                usage.Tick,
                FULL_POTENCY,
                targets.Point,
                targets.Direction
            );

            CombatEffectEmitter.Emit(_game, _catalog.Definitions, definition.Effects, context, targets);
        }
    }
}

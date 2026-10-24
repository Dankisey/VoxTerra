using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public static class ProjectileImpactEmitter
    {
        public const uint NO_TARGET = 0u;

        public static uint Emit(
            GameContext game,
            CombatCatalogData definitions,
            ProjectileComponent projectile,
            float damageMultiplier,
            ProjectileDefinition definition,
            uint targetNetworkId,
            float3 position,
            float3 velocity,
            bool isHistoricallyValidated,
            bool isAtWeakSpot
        )
        {
            float3 flightDirection = math.normalizesafe(velocity);
            uint batchId = CombatEffectEmitter.NextBatchId(game);
            CombatEffectContext context = new CombatEffectContext(
                projectile.SourceNetworkId,
                CombatSourceKind.Projectile,
                projectile.DefinitionId,
                batchId,
                projectile.SpawnTick,
                damageMultiplier,
                position,
                flightDirection,
                isHistoricallyValidated
            )
                .WithWeakSpot(isAtWeakSpot);

            CombatEffectEmitter.Emit(game, definitions, definition.ImpactEffects, context, targetNetworkId);

            return batchId;
        }
    }
}

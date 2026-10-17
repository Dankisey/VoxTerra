using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Отдаёт эффекты попадания снаряда общему эмиттеру вместе с силой натяжения.</summary>
    /// <remarks>
    /// Цель может отсутствовать: снаряд в блоке приходит с <see cref="NO_TARGET"/>, и урон со статусами
    /// просто не находят, на кого лечь, а зона ставится. Истёкший в воздухе снаряд сюда не приходит:
    /// иначе ловушка, кинутая с обрыва, ставила бы зону посреди воздуха.
    /// </remarks>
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

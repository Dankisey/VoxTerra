using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Отдаёт эффекты попадания снаряда общему эмиттеру вместе с силой натяжения.</summary>
    /// <remarks>
    /// <b>Цель может отсутствовать, и это законный случай.</b> Снаряд, ткнувшийся в землю
    /// или в стену, приходит сюда с <see cref="NO_TARGET"/>: эффекты, которым цель не нужна, —
    /// постановка зоны и выпуск другого снаряда — отрабатывают, а урон и статусы просто
    /// не находят, на кого лечь. На этом стоит ловушка: она летит обычным снарядом
    /// и превращается в зону там, где упала.
    ///
    /// Сила попадания приходит отдельно от снаряда: её меняет скорость в момент попадания (<see cref="ProjectileDamage"/>).
    ///
    /// Срок жизни этого пути не касается: снаряд, истёкший в воздухе, исчезает молча.
    /// Иначе ловушка, кинутая с обрыва, ставила бы зону посреди воздуха.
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
            bool isHistoricallyValidated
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
            );

            CombatEffectEmitter.Emit(game, definitions, definition.ImpactEffects, context, targetNetworkId);

            return batchId;
        }
    }
}

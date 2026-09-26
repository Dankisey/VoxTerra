using _Project.Code.Shared.Combat;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <summary>Куда толкать: от источника к цели или вдоль прицела исполнителя.</summary>
    /// <remarks>
    /// Вертикаль добавляется числом, а не наклоном взгляда: иначе высота скачка зависела бы
    /// от того, куда смотрит игрок.
    /// </remarks>
    public static class KnockbackDirectionFinder
    {
        private const uint NO_SOURCE = 0u;

        private static readonly float3 DefaultForward = new(0f, 0f, 1f);

        public static float3 Find(GameContext game, in CombatEffectContext context, KnockbackCombatEffectData knockback, uint targetNetworkId)
        {
            bool isAlongAim = knockback.Direction == KnockbackDirectionSource.AlongAim;
            float3 horizontal = isAlongAim ? HorizontalAim(context) : AwayFromSource(game, context, targetNetworkId);

            if (knockback.LiftShare <= 0f)
                return horizontal;

            float3 lift = new(0f, knockback.LiftShare, 0f);

            return math.normalize(horizontal + lift);
        }

        private static float3 HorizontalAim(in CombatEffectContext context)
        {
            float3 direction = context.Direction;
            direction.y = 0f;
            bool hasDirection = math.lengthsq(direction) > math.EPSILON;

            return hasDirection ? math.normalize(direction) : DefaultForward;
        }

        /// <remarks>Без разницы позиций остаётся направление прицела.</remarks>
        private static float3 AwayFromSource(GameContext game, in CombatEffectContext context, uint targetNetworkId)
        {
            GameEntity source = context.SourceNetworkId == NO_SOURCE ? null : game.GetEntityWithNetworkId(context.SourceNetworkId);
            GameEntity target = game.GetEntityWithNetworkId(targetNetworkId);
            bool haveBothPositions = source != null && source.hasPosition && target != null && target.hasPosition;

            if (haveBothPositions == false)
                return HorizontalAim(context);

            float3 offset = target.position.Value - source.position.Value;
            offset.y = 0f;
            bool hasOffset = math.lengthsq(offset) > math.EPSILON;

            return hasOffset ? math.normalize(offset) : HorizontalAim(context);
        }
    }
}

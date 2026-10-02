using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Находит первого персонажа, которого касается шар снаряда.</summary>
    /// <remarks>
    /// Цели приходят уже отсортированными по <c>NetworkId</c>: «первый» обязан быть одним и тем же.
    /// Неуязвимую цель снаряд пролетает насквозь в любом пути — и в живом полёте, и в догоне:
    /// «неуязвима ли» отвечает один <see cref="CombatInvulnerability"/>, а в истории лежит его же ответ.
    /// </remarks>
    public sealed class ProjectileTargetFinder
    {
        private const byte BODY_ZONE = 0;
        private const float FULL_DAMAGE = 1f;

        private readonly List<CombatHitShape> _targetZones = new List<CombatHitShape>(1);
        private readonly CombatCatalogData _definitions;

        public ProjectileTargetFinder(CombatCatalogData definitions)
        {
            _definitions = definitions;
        }

        /// <summary>Цель по её нынешнему положению.</summary>
        public GameEntity FindAtPresent(float3 position, float radius, uint sourceNetworkId, List<GameEntity> targets, uint tick)
        {
            return Find(position, radius, sourceNetworkId, targets, null, tick);
        }

        /// <summary>Цель по её позе в прошлом тике — для снаряда, догоняющего тик выпуска.</summary>
        /// <remarks>
        /// Без истории (в тестах) берётся нынешнее положение. С историей цель, мёртвая
        /// или неуязвимая в тот тик, не задевается вовсе.
        /// </remarks>
        public GameEntity FindInPast(
            float3 position,
            float radius,
            uint sourceNetworkId,
            List<GameEntity> targets,
            ICombatHistory history,
            uint tick
        )
        {
            return Find(position, radius, sourceNetworkId, targets, history, tick);
        }

        private GameEntity Find(
            float3 position,
            float radius,
            uint sourceNetworkId,
            List<GameEntity> targets,
            ICombatHistory history,
            uint tick
        )
        {
            CombatHitShape projectileShape = ShapeOf(position, radius);

            foreach (GameEntity target in targets)
            {
                bool isSource = target.networkId.Value == sourceNetworkId;

                if (isSource)
                    continue;

                if (TryGetHittablePose(target, history, tick, out CombatHistoryPose pose) == false)
                    continue;

                if (IsTouching(projectileShape, target.networkId.Value, pose))
                    return target;
            }

            return null;
        }

        private static CombatHitShape ShapeOf(float3 position, float radius)
        {
            return new CombatHitShape(
                CombatHitShapeType.Sphere,
                position,
                0f,
                radius,
                0f,
                0f,
                BODY_ZONE,
                FULL_DAMAGE
            );
        }

        private bool TryGetHittablePose(GameEntity target, ICombatHistory history, uint tick, out CombatHistoryPose pose)
        {
            if (history == null)
            {
                pose = PresentPoseOf(target, tick);
            }
            else if (history.TryGetPose(tick, target.networkId.Value, out pose) == false)
            {
                return false;
            }

            bool isHittable = pose.IsAlive && pose.IsInvulnerable == false;

            return isHittable;
        }

        private CombatHistoryPose PresentPoseOf(GameEntity target, uint tick)
        {
            bool isInvulnerable = CombatInvulnerability.IsInvulnerable(target, _definitions, tick);

            return new CombatHistoryPose
            {
                NetworkId = target.networkId.Value,
                Position = target.position.Value,
                Rotation = target.hasRotation ? target.rotation.Value : quaternion.identity,
                Radius = target.capsuleShape.Radius,
                Height = target.capsuleShape.Height,
                IsAlive = LivingEntityFinder.IsLiving(target),
                IsInvulnerable = isInvulnerable
            };
        }

        private bool IsTouching(CombatHitShape projectileShape, uint targetNetworkId, CombatHistoryPose pose)
        {
            _targetZones.Clear();
            _targetZones.Add(CombatHitShape.Capsule(pose.Position, pose.Radius, pose.Height, BODY_ZONE, FULL_DAMAGE));
            HitboxPose hitboxPose = new HitboxPose(targetNetworkId, _targetZones);

            return CombatHitQuery.TryHit(projectileShape, hitboxPose, out _);
        }
    }
}

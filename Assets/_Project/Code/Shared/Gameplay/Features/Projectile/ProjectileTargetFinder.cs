using _Project.Code.Shared.Gameplay.Features.CombatAction;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Попадание снаряда в персонажа на отрезке подшага.</summary>
    public readonly struct ProjectileHit
    {
        public readonly GameEntity Target;

        /// <summary>Доля отрезка подшага до касания.</summary>
        public readonly float Fraction;

        /// <summary>Точка входа на поверхности задетой зоны.</summary>
        public readonly float3 ContactPoint;

        /// <summary>Поза цели, по которой судили попадание: нынешняя или из истории.</summary>
        /// <remarks>К ней крепится застрявшая стрела: в догоне нынешняя поза уже уехала от точки попадания.</remarks>
        public readonly RigidTransform TargetPose;

        public ProjectileHit(GameEntity target, float fraction, float3 contactPoint, RigidTransform targetPose)
        {
            Target = target;
            Fraction = fraction;
            ContactPoint = contactPoint;
            TargetPose = targetPose;
        }
    }

    /// <summary>Находит персонажа, которого шар снаряда касается раньше всех на отрезке подшага.</summary>
    /// <remarks>
    /// Цели приходят уже отсортированными по <c>NetworkId</c>: при равном касании побеждает меньший, и выбор
    /// один и тот же на сервере и в повторе. Неуязвимую цель снаряд пролетает насквозь в любом пути —
    /// и в живом полёте, и в догоне: «неуязвима ли» отвечает один <see cref="CombatInvulnerability"/>,
    /// а в истории лежит его же ответ.
    /// </remarks>
    public sealed class ProjectileTargetFinder
    {
        private const byte BODY_ZONE = 0;
        private const float FULL_DAMAGE = 1f;
        private const int ZONES_PER_BODY = 2;

        private readonly List<CombatHitShape> _targetZones = new List<CombatHitShape>(ZONES_PER_BODY);
        private readonly CombatCatalogData _definitions;

        public ProjectileTargetFinder(CombatCatalogData definitions)
        {
            _definitions = definitions;
        }

        /// <summary>Цель по её нынешнему положению.</summary>
        public bool TryFindAtPresent(
            float3 start,
            float3 end,
            float radius,
            uint sourceNetworkId,
            List<GameEntity> targets,
            uint tick,
            out ProjectileHit hit
        )
        {
            return TryFind(start, end, radius, sourceNetworkId, targets, null, tick, out hit);
        }

        /// <summary>Цель по её позе в прошлом тике — для снаряда, догоняющего тик выпуска.</summary>
        /// <remarks>
        /// Без истории (в тестах) берётся нынешнее положение. С историей цель, мёртвая
        /// или неуязвимая в тот тик, не задевается вовсе.
        /// </remarks>
        public bool TryFindInPast(
            float3 start,
            float3 end,
            float radius,
            uint sourceNetworkId,
            List<GameEntity> targets,
            ICombatHistory history,
            uint tick,
            out ProjectileHit hit
        )
        {
            return TryFind(start, end, radius, sourceNetworkId, targets, history, tick, out hit);
        }

        private bool TryFind(
            float3 start,
            float3 end,
            float radius,
            uint sourceNetworkId,
            List<GameEntity> targets,
            ICombatHistory history,
            uint tick,
            out ProjectileHit hit
        )
        {
            hit = default(ProjectileHit);
            bool hasHit = false;

            foreach (GameEntity target in targets)
            {
                bool isSource = target.networkId.Value == sourceNetworkId;

                if (isSource)
                    continue;

                if (TryGetHittablePose(target, history, tick, out CombatHistoryPose pose) == false)
                    continue;

                if (TrySweep(start, end, radius, target.networkId.Value, pose, out CombatSweepHit sweep) == false)
                    continue;

                bool isEarlier = hasHit == false || sweep.Fraction < hit.Fraction;

                if (isEarlier == false)
                    continue;

                hit = new ProjectileHit(target, sweep.Fraction, sweep.ContactPoint, new RigidTransform(RotationOf(pose), pose.Position));
                hasHit = true;
            }

            return hasHit;
        }

        /// <remarks>Поза без записанного поворота (нулевой кватернион) считается смотрящей вперёд, как и без компонента.</remarks>
        private static quaternion RotationOf(CombatHistoryPose pose)
        {
            bool hasRotation = math.lengthsq(pose.Rotation.value) > 0f;

            return hasRotation ? pose.Rotation : quaternion.identity;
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
                Hitbox = BodyHitboxFinder.Of(target),
                IsAlive = LivingEntityFinder.IsLiving(target),
                IsInvulnerable = isInvulnerable
            };
        }

        private bool TrySweep(float3 start, float3 end, float radius, uint targetNetworkId, CombatHistoryPose pose, out CombatSweepHit hit)
        {
            _targetZones.Clear();
            pose.Hitbox.AddZonesTo(_targetZones, pose.Position, pose.Rotation, BODY_ZONE, FULL_DAMAGE);
            HitboxPose hitboxPose = new HitboxPose(targetNetworkId, _targetZones);

            return CombatHitQuery.TrySweepSphere(start, end, radius, hitboxPose, out hit);
        }
    }
}

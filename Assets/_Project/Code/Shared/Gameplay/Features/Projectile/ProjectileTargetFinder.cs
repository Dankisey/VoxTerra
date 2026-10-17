using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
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

        /// <summary>Множитель урона задетой зоны: у слабого места больше единицы.</summary>
        public readonly float ZoneDamageMultiplier;

        public ProjectileHit(GameEntity target, float fraction, float3 contactPoint, RigidTransform targetPose, float zoneDamageMultiplier)
        {
            Target = target;
            Fraction = fraction;
            ContactPoint = contactPoint;
            TargetPose = targetPose;
            ZoneDamageMultiplier = zoneDamageMultiplier;
        }
    }

    /// <summary>Находит персонажа, которого шар снаряда касается раньше всех на отрезке подшага.</summary>
    /// <remarks>
    /// Цели приходят уже отсортированными по <c>NetworkId</c>: при равном касании побеждает меньший, и выбор
    /// один и тот же на сервере и в повторе.
    /// </remarks>
    public sealed class ProjectileTargetFinder
    {
        private const int ZONES_PER_BODY = 2;

        private readonly List<CombatHitShape> _targetZones = new List<CombatHitShape>(ZONES_PER_BODY);
        private readonly CombatCatalogData _definitions;

        public ProjectileTargetFinder(CombatCatalogData definitions)
        {
            _definitions = definitions;
        }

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
            return TryFind(start, end, radius, sourceNetworkId, targets, CombatPoseTime.AtPresent(tick), out hit);
        }

        /// <remarks>
        /// Прошлый тик требует запись в допустимом окне; мёртвая или неуязвимая в тот тик цель не задевается.
        /// </remarks>
        public bool TryFindInPast(
            float3 start,
            float3 end,
            float radius,
            uint sourceNetworkId,
            List<GameEntity> targets,
            ICombatHistory history,
            uint serverTick,
            uint tick,
            out ProjectileHit hit
        )
        {
            CombatPoseTime time = CombatPoseTime.AtTick(history, serverTick, tick);

            return TryFind(start, end, radius, sourceNetworkId, targets, time, out hit);
        }

        private bool TryFind(
            float3 start,
            float3 end,
            float radius,
            uint sourceNetworkId,
            List<GameEntity> targets,
            CombatPoseTime time,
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

                if (TryGetHittablePose(target, time, out CombatHistoryPose pose) == false)
                    continue;

                if (TrySweep(start, end, radius, target.networkId.Value, pose, out CombatSweepHit sweep) == false)
                    continue;

                bool isEarlier = hasHit == false || sweep.Fraction < hit.Fraction;

                if (isEarlier == false)
                    continue;

                hit = new ProjectileHit(target, sweep.Fraction, sweep.ContactPoint, CombatPoseGeometry.ToRigidTransform(pose), sweep.DamageMultiplier);
                hasHit = true;
            }

            return hasHit;
        }

        private bool TryGetHittablePose(GameEntity target, in CombatPoseTime time, out CombatHistoryPose pose)
        {
            if (CombatPoseReader.TryReadPose(target, time, out pose) == false)
                return false;

            if (time.IsPresent)
                pose.IsInvulnerable = CombatInvulnerability.IsInvulnerable(target, _definitions, time.Tick);

            bool isHittable = pose.IsAlive && pose.IsInvulnerable == false;

            return isHittable;
        }

        private bool TrySweep(float3 start, float3 end, float radius, uint targetNetworkId, CombatHistoryPose pose, out CombatSweepHit hit)
        {
            HitboxPose hitboxPose = CombatPoseGeometry.ToHitboxPose(targetNetworkId, pose, _targetZones);

            return CombatHitQuery.TrySweepSphere(start, end, radius, hitboxPose, out hit);
        }
    }
}

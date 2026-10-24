using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Health;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public readonly struct ProjectileHit
    {
        public readonly GameEntity Target;

        public readonly float Fraction;

        public readonly float3 ContactPoint;

        public readonly RigidTransform TargetPose;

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

    public sealed class ProjectileTargetFinder
    {
        private const int ZONES_PER_BODY = 2;

        private readonly List<CombatHitShape> _targetZones = new List<CombatHitShape>(ZONES_PER_BODY);
        private readonly CombatCatalogData _definitions;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;

        public ProjectileTargetFinder(CombatCatalogData definitions,
            CombatHitQuery combatHitQueryDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            CombatPoseGeometry combatPoseGeometryDependency,
            CombatPoseReader combatPoseReaderDependency
        )
        {
            _combatHitQuery = combatHitQueryDependency;
            _combatInvulnerability = combatInvulnerabilityDependency;
            _combatPoseGeometry = combatPoseGeometryDependency;
            _combatPoseReader = combatPoseReaderDependency;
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
            return TryFind(start, end, radius, sourceNetworkId, targets, new CombatPoseTime(tick), out hit);
        }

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
            CombatPoseTime time = new CombatPoseTime(history, serverTick, tick);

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

                hit = new ProjectileHit(target, sweep.Fraction, sweep.ContactPoint, _combatPoseGeometry.ToRigidTransform(pose), sweep.DamageMultiplier);
                hasHit = true;
            }

            return hasHit;
        }

        private bool TryGetHittablePose(GameEntity target, in CombatPoseTime time, out CombatHistoryPose pose)
        {
            if (_combatPoseReader.TryReadPose(target, time, out pose) == false)
                return false;

            if (time.IsPresent)
                pose.IsInvulnerable = _combatInvulnerability.IsInvulnerable(target, _definitions, time.Tick);

            bool isHittable = pose.IsAlive && pose.IsInvulnerable == false;

            return isHittable;
        }

        private bool TrySweep(float3 start, float3 end, float radius, uint targetNetworkId, CombatHistoryPose pose, out CombatSweepHit hit)
        {
            HitboxPose hitboxPose = _combatPoseGeometry.ToHitboxPose(targetNetworkId, pose, _targetZones);

            return _combatHitQuery.TrySweepSphere(start, end, radius, hitboxPose, out hit);
        }
    }
}

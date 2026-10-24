using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    public sealed class MobStrikeReachJudge
    {
        private const byte FIRST_ZONE = 0;
        private const float FULL_DAMAGE = 1f;
        private const float MIN_SIDEWAYS_DISTANCE = 0.0001f;
        private const float NO_YAW = 0f;

        private readonly List<CombatHitShape> _zones = new List<CombatHitShape>();
        private readonly MovementStep _movementStep;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly StrikeVolumeFinder _strikeVolumeFinder;

        public MobStrikeReachJudge(
            BodyHitboxFinder bodyHitboxFinderDependency,
            CombatHitQuery combatHitQueryDependency,
            StrikeVolumeFinder strikeVolumeFinderDependency,
            MovementStep movementStep
        )
        {
            _movementStep = movementStep;
            _bodyHitboxFinder = bodyHitboxFinderDependency;
            _combatHitQuery = combatHitQueryDependency;
            _strikeVolumeFinder = strikeVolumeFinderDependency;
        }

        public bool IsInReach(GameEntity mob, GameEntity target, CombatActionDefinition action, float margin)
        {
            CombatHitShapeDefinition volume = _strikeVolumeFinder.FindFirstTargetVolume(action);

            if (volume == null)
                return false;

            float3 feet = mob.position.Value;
            float3 targetFeet = target.position.Value;
            CombatHitShape reach = volume.ToWorld(feet, YawTowards(mob, feet, targetFeet)).GrownSideways(margin);

            _zones.Clear();
            _bodyHitboxFinder.Of(target).AddZonesTo(_zones, targetFeet, _bodyHitboxFinder.RotationOf(target), FIRST_ZONE, FULL_DAMAGE);

            return _combatHitQuery.TryHit(reach, new HitboxPose(target.networkId.Value, _zones), out _);
        }

        private float YawTowards(GameEntity mob, float3 feet, float3 targetFeet)
        {
            float2 sideways = targetFeet.xz - feet.xz;

            if (math.lengthsq(sideways) < MIN_SIDEWAYS_DISTANCE)
                return mob.hasRotation ? _movementStep.YawOf(mob.rotation.Value) : NO_YAW;

            return math.atan2(sideways.x, sideways.y);
        }
    }
}

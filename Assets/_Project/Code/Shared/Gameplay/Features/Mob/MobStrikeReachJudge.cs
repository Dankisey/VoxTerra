using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Достанет ли удар существа врага: объём, в котором удар ищет цели, против коробок тела врага.</summary>
    /// <remarks>
    /// Объём ставится от ступней существа курсом прямо на врага: замах, который следит за целью, ещё довернёт к нему.
    /// Запас расширяет объём только по горизонтали — высота остаётся той, по которой будет судить удар.
    /// </remarks>
    public sealed class MobStrikeReachJudge
    {
        private const byte FIRST_ZONE = 0;
        private const float FULL_DAMAGE = 1f;
        private const float MIN_SIDEWAYS_DISTANCE = 0.0001f;
        private const float NO_YAW = 0f;

        private readonly List<CombatHitShape> _zones = new List<CombatHitShape>();

        /// <returns><c>false</c> и у действия без объёма поиска целей: досягаемость тогда не проверить.</returns>
        public bool IsInReach(GameEntity mob, GameEntity target, CombatActionDefinition action, float margin)
        {
            CombatHitShapeDefinition volume = StrikeVolumeFinder.FindTargetVolume(action);

            if (volume == null)
                return false;

            float3 feet = mob.position.Value;
            float3 targetFeet = target.position.Value;
            CombatHitShape reach = volume.ToWorld(feet, YawTowards(mob, feet, targetFeet)).GrownSideways(margin);

            _zones.Clear();
            BodyHitboxFinder.Of(target).AddZonesTo(_zones, targetFeet, BodyHitboxFinder.RotationOf(target), FIRST_ZONE, FULL_DAMAGE);

            return CombatHitQuery.TryHit(reach, new HitboxPose(target.networkId.Value, _zones), out _);
        }

        /// <remarks>Враг прямо над или под существом курса не задаёт — остаётся нынешний.</remarks>
        private static float YawTowards(GameEntity mob, float3 feet, float3 targetFeet)
        {
            float2 sideways = targetFeet.xz - feet.xz;

            if (math.lengthsq(sideways) < MIN_SIDEWAYS_DISTANCE)
                return mob.hasRotation ? MovementStep.YawOf(mob.rotation.Value) : NO_YAW;

            return math.atan2(sideways.x, sideways.y);
        }
    }
}

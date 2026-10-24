using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Hitboxes
{
    public static class CombatPoseReader
    {
        public static CombatHistoryPose ReadPresentPose(GameEntity target, CombatCatalogData definitions, uint tick)
        {
            CombatHistoryPose pose = ReadBodyAt(target, target.position.Value);
            pose.IsAlive = LivingEntityFinder.IsLiving(target);
            pose.IsInvulnerable = CombatInvulnerability.IsInvulnerable(target, definitions, tick);

            return pose;
        }

        public static CombatHistoryPose ReadBodyAt(GameEntity target, float3 feet)
        {
            return new CombatHistoryPose
            {
                NetworkId = target.networkId.Value,
                Position = feet,
                Rotation = BodyHitboxFinder.RotationOf(target),
                Hitbox = BodyHitboxFinder.Of(target),
                IsAlive = LivingEntityFinder.IsLiving(target)
            };
        }

        public static bool TryReadPose(GameEntity target, in CombatPoseTime time, out CombatHistoryPose pose)
        {
            if (time.IsPresent)
            {
                pose = ReadBodyAt(target, target.position.Value);

                return true;
            }

            pose = default;
            bool canReadPast = time.History != null && time.History.CanRewindTo(time.ServerTick, time.Tick);

            return canReadPast && time.History.TryGetPose(time.Tick, target.networkId.Value, out pose);
        }
    }
}

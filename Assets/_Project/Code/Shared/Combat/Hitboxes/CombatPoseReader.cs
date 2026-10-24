using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Hitboxes
{
    public sealed class CombatPoseReader
    {
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly LivingEntityFinder _livingEntityFinder;

        public CombatPoseReader(
            BodyHitboxFinder bodyHitboxFinderDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            LivingEntityFinder livingEntityFinderDependency
        )
        {
            _bodyHitboxFinder = bodyHitboxFinderDependency;
            _combatInvulnerability = combatInvulnerabilityDependency;
            _livingEntityFinder = livingEntityFinderDependency;
        }

        public CombatHistoryPose ReadPresentPose(GameEntity target, CombatCatalogData definitions, uint tick)
        {
            CombatHistoryPose pose = ReadBodyAt(target, target.position.Value);
            pose.IsAlive = _livingEntityFinder.IsLiving(target);
            pose.IsInvulnerable = _combatInvulnerability.IsInvulnerable(target, definitions, tick);

            return pose;
        }

        public CombatHistoryPose ReadBodyAt(GameEntity target, float3 feet)
        {
            return new CombatHistoryPose
            {
                NetworkId = target.networkId.Value,
                Position = feet,
                Rotation = _bodyHitboxFinder.RotationOf(target),
                Hitbox = _bodyHitboxFinder.Of(target),
                IsAlive = _livingEntityFinder.IsLiving(target)
            };
        }

        public bool TryReadPose(GameEntity target, in CombatPoseTime time, out CombatHistoryPose pose)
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

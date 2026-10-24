using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Ability;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    public sealed class AimedTargetFinder
    {
        private const float REACH_TOLERANCE = 1f;

        private const float BODY_MIDDLE_SHARE = 0.5f;

        // Below the top face: a ray at the exact top touches the next block.
        private const float HEAD_SHARE = 0.9f;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly AimedTargetRules _aimedTargetRules;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly VoxelRaycast _voxelRaycast;
        private readonly TeamRelation _teamRelation;

        public AimedTargetFinder(GameContext game, IWorld world, CombatCatalog catalog, ICombatHistory history,
            AimedTargetRules aimedTargetRulesDependency,
            CombatAimOrigin combatAimOriginDependency,
            CombatPoseReader combatPoseReaderDependency,
            LivingEntityFinder livingEntityFinderDependency,
            VoxelRaycast voxelRaycastDependency,
            TeamRelation teamRelation
        )
        {
            _teamRelation = teamRelation;
            _aimedTargetRules = aimedTargetRulesDependency;
            _combatAimOrigin = combatAimOriginDependency;
            _combatPoseReader = combatPoseReaderDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _voxelRaycast = voxelRaycastDependency;
            _game = game;
            _world = world;
            _catalog = catalog;
            _history = history;
        }

        public void Find(in ActionFiring firing, AimedTargetCombatTargetingData targeting, ref AbilityTargetBuffer targets)
        {
            GameEntity source = firing.Source;
            GameEntity target = _livingEntityFinder.Find(_game, firing.ClaimedTargetNetworkId);

            if (IsEligible(source, target, targeting.Side) == false)
                return;

            CombatPoseTime time = new CombatPoseTime(_history, (uint)_game.simulationTick.Value, firing.Tick);

            if (_combatPoseReader.TryReadPose(target, time, out CombatHistoryPose pose) == false)
                return;

            float3 casterFeet = firing.SourceFeet;
            float3 nearestBodyPoint = NearestBodyPoint(pose, casterFeet);
            float reach = targeting.MaxDistance + REACH_TOLERANCE;

            if (_aimedTargetRules.IsWithinReach(casterFeet, nearestBodyPoint, reach) == false)
                return;

            float3 aimOrigin = _combatAimOrigin.Of(casterFeet, _catalog.Aim, SeenFrom(firing));

            if (IsVisibleFrom(aimOrigin, pose) == false)
                return;

            targets.TryAdd(target.networkId.Value);
            targets.Point = BodyPoint(pose, BODY_MIDDLE_SHARE);
        }

        private bool IsEligible(GameEntity source, GameEntity target, CombatTargetSide side)
        {
            bool isCharacter = target != null && target.hasPosition && target.hasCapsuleShape && target.hasHealth;

            if (isCharacter == false || target == source)
                return false;

            return _teamRelation.Matches(source, target, side);
        }

        private float3 NearestBodyPoint(CombatHistoryPose pose, float3 point)
        {
            pose.Hitbox.BoundsOf(pose.Position, pose.Rotation, out float3 minimum, out float3 maximum);

            return math.clamp(point, minimum, maximum);
        }

        private bool IsVisibleFrom(float3 origin, CombatHistoryPose pose)
        {
            bool isMiddleVisible = IsSeen(origin, BodyPoint(pose, BODY_MIDDLE_SHARE));

            return isMiddleVisible || IsSeen(origin, BodyPoint(pose, HEAD_SHARE));
        }

        private bool IsSeen(float3 origin, float3 point)
        {
            float3 offset = point - origin;
            float distance = math.length(offset);
            bool hasWall = _voxelRaycast.TryFirstSolid(_world, origin, offset, distance, out _);

            return hasWall == false;
        }

        private float3 BodyPoint(CombatHistoryPose pose, float heightShare)
        {
            return pose.Hitbox.PointAt(pose.Position, pose.Rotation, heightShare);
        }

        private InputCommand SeenFrom(in ActionFiring firing)
        {
            InputCommand command = firing.Command;
            command.Yaw = firing.Action.LockedYaw;

            return command;
        }
    }
}

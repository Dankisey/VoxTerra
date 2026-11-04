using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob.Systems
{
    public sealed class StaggerMobsRunningIntoWallsSystem : IteratingSystem
    {
        private const float WALL_PROBE_DISTANCE = 0.3f;

        private const float ABOVE_STEP_MARGIN = 0.05f;

        private readonly GameContext _game;
        private readonly CombatCatalogData _definitions;
        private readonly IWorld _world;

        public StaggerMobsRunningIntoWallsSystem(Contexts contexts, CombatCatalog catalog, IWorld world)
            : base(contexts.game, GameMatcher.AllOf(
                GameMatcher.Mob,
                GameMatcher.NetworkId,
                GameMatcher.CombatActionState,
                GameMatcher.Position,
                GameMatcher.CapsuleShape,
                GameMatcher.Alive
            ))
        {
            _game = contexts.game;
            _definitions = catalog.Definitions;
            _world = world;
        }

        protected override void Execute(GameEntity entity)
        {
            CombatActionState action = entity.combatActionState.Value;
            uint tick = (uint)_game.simulationTick.Value;

            if (IsRunningAlongCourse(action, tick, out CombatActionDefinition definition) == false)
                return;

            if (IsWallAhead(entity, action.LockedYaw) == false)
                return;

            uint self = entity.networkId.Value;
            _game.CreateEntity().AddStaggerRequest(self, self, definition.WallStaggerTicks);
        }

        private bool IsRunningAlongCourse(CombatActionState action, uint tick, out CombatActionDefinition definition)
        {
            definition = null;
            bool hasAction = action.ActionId != (ushort)CombatActionId.None && tick >= action.PhaseStartedAtTick;

            if (hasAction == false)
                return false;

            definition = _definitions.ActionById(action.DefinitionId);
            bool staggersAtWalls = definition != null && definition.ChasesAlongCourse && definition.WallStaggerTicks > 0;

            return staggersAtWalls && definition.ChasesIn((CombatActionPhase)action.PhaseIndex);
        }

        private bool IsWallAhead(GameEntity entity, float lockedYaw)
        {
            float stepHeight = entity.hasStepHeight ? entity.stepHeight.Value : 0f;
            float raise = stepHeight + ABOVE_STEP_MARGIN;
            float probeHeight = entity.capsuleShape.Height - raise;

            if (probeHeight <= 0f)
                return false;

            float3 forward = math.mul(quaternion.RotateY(lockedYaw), new float3(0f, 0f, 1f));
            float3 probe = entity.position.Value + forward * WALL_PROBE_DISTANCE + new float3(0f, raise, 0f);

            return default(VoxelBox).IsBlocked(_world, probe, entity.capsuleShape.Radius, probeHeight, out _, out _);
        }
    }
}

using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    public sealed class CarryHeldBodiesSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly MovementSettings _settings;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly MovementStep _movementStep;

        public CarryHeldBodiesSystem(Contexts contexts, IWorld world, MovementSettings settings,
            BodyHitboxFinder bodyHitboxFinderDependency,
            MovementStep movementStepDependency
        )
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.HeldBody, GameMatcher.Position, GameMatcher.CapsuleShape))
        {
            _bodyHitboxFinder = bodyHitboxFinderDependency;
            _movementStep = movementStepDependency;
            _game = contexts.game;
            _world = world;
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            HeldBodyComponent held = entity.heldBody;
            GameEntity holder = _game.GetEntityWithNetworkId(held.HolderNetworkId);

            if (holder == null || holder.hasPosition == false)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            quaternion holderRotation = _bodyHitboxFinder.RotationOf(holder);
            float3 holdPoint = holder.position.Value + math.mul(holderRotation, held.HoldPoint);
            int ticksSinceGrab = (int)(tick - held.GrabbedAtTick);
            float liftShare = math.saturate(ticksSinceGrab / (float)math.max(1, held.LiftTicks));
            float3 wanted = math.lerp(held.GrabbedFrom, holdPoint, liftShare);
            float3 position = entity.position.Value;
            float3 velocity = (wanted - position) / SimulationTime.TICK_DELTA;
            _movementStep.MoveThroughVoxels(_world, _settings, entity.capsuleShape.Radius, entity.capsuleShape.Height, ref position, ref velocity);

            entity.ReplacePosition(position);
            entity.ReplaceVelocity(float3.zero);
            entity.ReplaceRotation(holderRotation);

            if (entity.hasBodyYaw && holder.hasBodyYaw)
                entity.ReplaceBodyYaw(holder.bodyYaw.Value);
        }
    }
}

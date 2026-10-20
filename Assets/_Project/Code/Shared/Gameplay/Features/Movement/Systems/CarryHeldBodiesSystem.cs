using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>Тело в чужой руке едет за ней: ждёт руку на месте, поднимается к точке держания и висит там.</summary>
    /// <remarks>
    /// Последней в движении: держащий уже сдвинулся и повернулся в этом тике. Само тело остальное движение пропускает.
    /// Путь к руке проходит воксели той же коробкой тела — под низким потолком тело упирается, а не входит в блок,
    /// иначе брошенным оно застряло бы в нём.
    /// </remarks>
    public sealed class CarryHeldBodiesSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly MovementSettings _settings;

        public CarryHeldBodiesSystem(Contexts contexts, IWorld world, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.HeldBody, GameMatcher.Position, GameMatcher.CapsuleShape))
        {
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
            quaternion holderRotation = BodyHitboxFinder.RotationOf(holder);
            float3 holdPoint = holder.position.Value + math.mul(holderRotation, held.HoldPoint);
            int ticksSinceGrab = (int)(tick - held.GrabbedAtTick);
            float liftShare = math.saturate(ticksSinceGrab / (float)math.max(1, held.LiftTicks));
            float3 wanted = math.lerp(held.GrabbedFrom, holdPoint, liftShare);
            float3 position = entity.position.Value;
            float3 velocity = (wanted - position) / SimulationTime.TICK_DELTA;

            MovementStep.MoveThroughVoxels(_world, _settings, entity.capsuleShape.Radius, entity.capsuleShape.Height, ref position, ref velocity);

            entity.ReplacePosition(position);
            entity.ReplaceVelocity(float3.zero);
            entity.ReplaceRotation(holderRotation);

            if (entity.hasBodyYaw && holder.hasBodyYaw)
                entity.ReplaceBodyYaw(holder.bodyYaw.Value);
        }
    }
}

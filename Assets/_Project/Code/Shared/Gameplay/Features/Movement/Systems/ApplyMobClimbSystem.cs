using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>Исполняет вскарабкивание пути: хват, подъём по стене и подтягивание на её верх.</summary>
    /// <remarks>
    /// Во время лазания обычное движение уступает этому шагу. Состояние и поза используют
    /// тот же ClimbState, что игрок; каждый перенос проходит общие воксельные подшаги.
    /// </remarks>
    public sealed class ApplyMobClimbSystem : IteratingSystem
    {
        private const float POSITION_TOLERANCE = 0.001f;
        private const float HAND_HEIGHT_SHARE = 0.9f;
        private const float COMPLETE_PROGRESS = 1f;

        private readonly IWorld _world;
        private readonly MovementSettings _settings;

        public ApplyMobClimbSystem(Contexts contexts, IWorld world, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(
                    GameMatcher.Mob,
                    GameMatcher.Position,
                    GameMatcher.Velocity,
                    GameMatcher.CapsuleShape,
                    GameMatcher.PathAgent,
                    GameMatcher.MobSteering
                )
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
            _world = world;
            _settings = settings;
        }

        protected override void Execute(GameEntity mob)
        {
            bool wasClimbing = mob.hasClimb && mob.climb.Value.Mode != ClimbMode.None;
            bool hasPush = mob.hasPendingImpulse && math.lengthsq(mob.pendingImpulse.Value) > math.EPSILON;
            bool canClimb = _settings.Climb != null && mob.isCanMove && hasPush == false;

            if (canClimb == false)
            {
                if (wasClimbing)
                    Release(mob);

                return;
            }

            ClimbState climb = wasClimbing ? mob.climb.Value : default(ClimbState);

            if (wasClimbing == false && TryGrab(mob, ref climb) == false)
                return;

            if (climb.Mode == ClimbMode.Climbing)
                Climb(mob, ref climb);
            else
                Mantle(mob, ref climb);
        }

        private bool TryGrab(GameEntity mob, ref ClimbState climb)
        {
            bool hasNoAction = mob.hasCombatActionState == false || mob.combatActionState.Value.ActionId == (ushort)CombatActionId.None;
            bool hasMove = mob.hasDirection && MovementStep.HasMoveDirection(mob.direction.Value);
            bool canGrab = mob.pathAgent.Value.CanClimb && mob.hasMobMoveGoal && hasNoAction && hasMove;

            if (canGrab == false || TryGetClimbTarget(mob, out float3 target) == false)
                return false;

            float3 feet = mob.position.Value;
            float radius = mob.capsuleShape.Radius;
            float height = mob.capsuleShape.Height;
            float rise = target.y - feet.y;
            bool hasRise = rise > POSITION_TOLERANCE && rise <= mob.pathAgent.Value.ClimbBlocks + POSITION_TOLERANCE;
            bool hasRoomAbove = hasRise && VoxelBox.IsBlocked(_world, feet, radius, height + rise, out _, out _) == false;
            bool hasRoomAtTop = VoxelBox.IsBlocked(_world, target, radius, height, out _, out _) == false;
            bool hasLanding = hasRoomAtTop && VoxelBox.IsSupported(_world, target, radius);

            if (hasRoomAbove == false || hasLanding == false)
                return false;

            // Рулёжка хранит долю скорости в длине Direction. Медленный подход тоже давит в стену.
            float3 toWall = mob.direction.Value / math.sqrt(math.lengthsq(mob.direction.Value));
            bool hasWall = WallFinder.TryFindPushedWall(_world, feet, toWall, radius, height, out ClimbWallSide wall);
            bool canHold = hasWall && WallFinder.IsHolding(_world, feet, wall, radius, height);

            if (canHold == false)
                return false;

            climb.Mode = ClimbMode.Climbing;
            climb.Wall = wall;
            climb.FromWall = wall;
            climb.TransitionFrom = feet;
            climb.TransitionVia = feet;
            climb.TransitionTo = target;

            return true;
        }

        private bool TryGetClimbTarget(GameEntity mob, out float3 target)
        {
            target = float3.zero;

            if (mob.hasPath == false || mob.path.Waypoints == null)
                return false;

            int index = mob.mobSteering.WaypointIndex;
            PathWaypoint[] waypoints = mob.path.Waypoints;
            bool hasStep = index > 0 && index < waypoints.Length;
            bool isClimbStep = hasStep && waypoints[index].Move == PathMove.Climb;

            if (isClimbStep == false)
                return false;

            target = waypoints[index].Feet;

            return true;
        }

        private void Climb(GameEntity mob, ref ClimbState climb)
        {
            float3 feet = mob.position.Value;
            float radius = mob.capsuleShape.Radius;
            float height = mob.capsuleShape.Height;
            bool isHolding = WallFinder.IsHolding(_world, feet, climb.Wall, radius, height);

            if (isHolding == false)
            {
                Release(mob);

                return;
            }

            ClimbState mantle = climb;
            float mantleHeight = math.min(_settings.Climb.ClimbTopMantleHeight, height * HAND_HEIGHT_SHARE);
            bool hasLedge = LedgeMantle.TryStart(_world, feet, climb.Wall, radius, height, mantleHeight, ref mantle);
            bool isWantedLedge = hasLedge && math.abs(mantle.TransitionTo.y - climb.TransitionTo.y) <= POSITION_TOLERANCE;

            if (isWantedLedge)
            {
                climb = mantle;
                Mantle(mob, ref climb);

                return;
            }

            float3 wanted = feet + math.up() * (_settings.Climb.ClimbUpSpeed * SimulationTime.TICK_DELTA);
            bool hasMoved = TryMove(mob, wanted);
            bool canStillHold = WallFinder.IsHolding(_world, mob.position.Value, climb.Wall, radius, height);

            if (hasMoved == false || canStillHold == false)
            {
                Release(mob);

                return;
            }

            Hold(mob, climb);
        }

        private void Mantle(GameEntity mob, ref ClimbState climb)
        {
            climb.TransitionProgress = ClimbTransition.AdvancedProgress(climb, float2.zero, _settings.Climb);
            float3 wanted = ClimbTransition.FeetAt(climb, _settings.Climb);

            if (TryMove(mob, wanted) == false)
            {
                Release(mob);

                return;
            }

            bool isFinished = climb.TransitionProgress >= COMPLETE_PROGRESS;

            if (isFinished)
                Release(mob);
            else
                Hold(mob, climb);
        }

        /// <remarks>Даже проверенный путь может измениться: занявший его блок прекращает хват, без прохода сквозь него.</remarks>
        private bool TryMove(GameEntity mob, float3 wanted)
        {
            float3 feet = mob.position.Value;
            float3 velocity = (wanted - feet) / SimulationTime.TICK_DELTA;
            MovementStep.MoveThroughVoxels(_world, _settings, mob.capsuleShape.Radius, mob.capsuleShape.Height, ref feet, ref velocity);
            mob.ReplacePosition(feet);
            mob.ReplaceVelocity(float3.zero);

            return math.distance(feet, wanted) <= POSITION_TOLERANCE;
        }

        private void Hold(GameEntity mob, ClimbState climb)
        {
            mob.ReplaceClimb(climb);
        }

        private void Release(GameEntity mob)
        {
            if (mob.hasClimb)
                mob.RemoveClimb();

            mob.ReplaceVelocity(float3.zero);
        }
    }
}

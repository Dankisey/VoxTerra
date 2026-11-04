using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    public sealed class PlayerClimbing
    {
        private const float NO_STAMINA = 0f;
        private const float FULL_TURN = 2f * math.PI;
        private const float STOPPED_SPEED = 0.0001f;
        private readonly ClimbCorners _climbCorners;
        private readonly ClimbTransition _climbTransition;
        private readonly LedgeMantle _ledgeMantle;
        private readonly MovementStep _movementStep;
        private readonly StepUpRules _stepUpRules;
        private readonly SwimStep _swimStep;
        private readonly WallFinder _wallFinder;
        private readonly WaterDepth _waterDepth;

        public PlayerClimbing(
            ClimbCorners climbCornersDependency,
            ClimbTransition climbTransitionDependency,
            LedgeMantle ledgeMantleDependency,
            MovementStep movementStepDependency,
            StepUpRules stepUpRulesDependency,
            SwimStep swimStepDependency,
            WallFinder wallFinderDependency,
            WaterDepth waterDepthDependency
        )
        {
            _climbCorners = climbCornersDependency;
            _climbTransition = climbTransitionDependency;
            _ledgeMantle = ledgeMantleDependency;
            _movementStep = movementStepDependency;
            _stepUpRules = stepUpRulesDependency;
            _swimStep = swimStepDependency;
            _wallFinder = wallFinderDependency;
            _waterDepth = waterDepthDependency;
        }

        private struct WallStep
        {
            public float3 Feet;
            public float3 Sideways;
            public bool IsSidewaysBlocked;
            public bool IsUpBlocked;
            public bool IsClimbingDown;
            public bool IsCenterPastTheEdge;
        }

        public bool IsOnWall(ClimbState climb)
        {
            return climb.Mode != ClimbMode.None;
        }

        public PlayerSimulationState Advance(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            DodgeDefinition dodge,
            bool canMove,
            out bool isMovementHandled
        )
        {
            isMovementHandled = false;
            ClimbSettings climbSettings = settings.Climb;

            if (climbSettings == null)
                return state;

            uint tick = input.ClaimedTick;
            bool isOnWall = IsOnWall(state.Climb);
            bool isPushedOff = isOnWall && math.lengthsq(state.Movement.PendingImpulse) > 0f;
            bool mustLetGo = isOnWall && (canMove == false || isPushedOff);

            if (mustLetGo)
                return LetGo(state, tick);

            if (isOnWall == false)
            {
                float waterDepth = _waterDepth.Of(world, state.Movement.Position);
                bool isSwimming = _swimStep.IsSwimming(settings.Swim, waterDepth, body.Height);
                ClimbState grabbed;
                bool hasGrabbed = isSwimming
                    ? TryClimbOutOfWater(state, input, body, world, settings.Swim, waterDepth, tick, out grabbed)
                    : TryGrab(state, input, body, world, climbSettings, tick, out grabbed);

                if (hasGrabbed == false)
                    return state;

                state.Climb = grabbed;
                state.Movement.PendingImpulse = float3.zero;
            }

            if (_climbTransition.IsGoing(state.Climb))
            {
                isMovementHandled = true;

                return Transit(state, input, body, world, climbSettings, dodge, tick);
            }

            return ClimbWall(state, input, body, world, settings, climbSettings, dodge, tick, out isMovementHandled);
        }

        public float3 WithoutPushIntoLeftWall(ClimbState climb, float3 direction, uint tick)
        {
            bool isLeavingWall = climb.Mode == ClimbMode.None && climb.Wall != ClimbWallSide.None && tick < climb.GrabBlockedUntilTick;

            if (isLeavingWall == false)
                return direction;

            float3 toWall = _wallFinder.DirectionOf(climb.Wall);
            float push = math.dot(direction, toWall);

            return push > 0f ? direction - toWall * push : direction;
        }

        private bool TryGrab(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            ClimbSettings settings,
            uint tick,
            out ClimbState grabbed
        )
        {
            grabbed = state.Climb;
            MovementState movement = state.Movement;
            bool isRising = movement.Velocity.y > 0f;
            bool isBusy = state.Combat.Action.ActionId != (ushort)CombatActionId.None;
            bool isGrabBlocked = tick < state.Climb.GrabBlockedUntilTick;
            bool canGrab = movement.IsGrounded == false
                && isRising == false
                && isBusy == false
                && isGrabBlocked == false
                && _movementStep.HasMoveDirection(movement.Direction);

            if (canGrab == false)
                return false;

            bool hasWall = _wallFinder.TryFindPushedWall(world, movement.Position, movement.Direction, body.Radius, body.Height, out ClimbWallSide side);

            if (hasWall == false)
                return false;

            if (IsLeftToTheStepUp(world, movement.Position, side, body, grabbed))
                return false;

            if (_ledgeMantle.TryStart(world, movement.Position, side, body.Radius, body.Height, settings.MantleMaxHeight, ref grabbed))
                return true;

            bool canHold = _wallFinder.IsHolding(world, movement.Position, side, body.Radius, body.Height);
            bool canClimb = canHold && input.IsJumpHeld && state.Stamina.Current > NO_STAMINA;

            if (canClimb == false)
                return false;

            grabbed.Mode = ClimbMode.Climbing;
            grabbed.Wall = side;
            grabbed.FromWall = side;
            grabbed.HasReleasedJump = false;

            return true;
        }

        private bool IsLeftToTheStepUp(IWorld world, float3 feet, ClimbWallSide side, MovementBody body, ClimbState climb)
        {
            if (body.StepHeight <= 0f)
                return false;

            ClimbState lowLedge = climb;
            bool isLedgeWithinAStep = _ledgeMantle.TryStart(world, feet, side, body.Radius, body.Height, body.StepHeight, ref lowLedge);

            return isLedgeWithinAStep && _stepUpRules.IsStepFromTheGround(world, body, feet, lowLedge.TransitionTo.y);
        }

        private bool TryClimbOutOfWater(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            SwimSettings swim,
            float waterDepth,
            uint tick,
            out ClimbState grabbed
        )
        {
            grabbed = state.Climb;
            MovementState movement = state.Movement;
            bool isAfloat = _swimStep.IsAtSurface(swim, waterDepth, body.Height);
            bool isBusy = state.Combat.Action.ActionId != (ushort)CombatActionId.None;
            bool isGrabBlocked = tick < state.Climb.GrabBlockedUntilTick;
            bool canClimbOut = isAfloat
                && isBusy == false
                && isGrabBlocked == false
                && _movementStep.HasMoveDirection(movement.Direction);

            if (canClimbOut == false)
                return false;

            bool hasBank = _wallFinder.TryFindPushedWall(world, movement.Position, movement.Direction, body.Radius, body.Height, out ClimbWallSide side);
            float highestBank = body.StepHeight + waterDepth;

            return hasBank && _ledgeMantle.TryStart(world, movement.Position, side, body.Radius, body.Height, highestBank, ref grabbed);
        }

        private PlayerSimulationState Transit(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            ClimbSettings settings,
            DodgeDefinition dodge,
            uint tick
        )
        {
            ClimbState climb = state.Climb;
            bool isMantle = climb.Mode == ClimbMode.Mantling;
            float previousProgress = climb.TransitionProgress;
            bool isMoving = isMantle == false && math.lengthsq(input.MoveAxis) > 0f;

            if (isMoving && state.Stamina.Current <= NO_STAMINA)
                return LetGo(state, tick);

            climb.TransitionProgress = _climbTransition.AdvancedProgress(climb, input.MoveAxis, settings);

            bool hasMoved = climb.TransitionProgress != previousProgress;
            bool isFinished = climb.TransitionProgress >= 1f;
            bool isBackAtStart = isMantle == false && climb.TransitionProgress <= 0f;
            float3 feet = _climbTransition.FeetAt(climb, settings);
            MovementState movement = state.Movement;

            movement.Position = feet;
            movement.Velocity = float3.zero;
            movement.IsGrounded = isMantle && isFinished && default(VoxelBox).IsSupported(world, feet, body.Radius);
            state.Movement = Facing(movement, _climbTransition.YawAt(climb));

            if (isMantle == false)
                state = WithClimbingStamina(state, settings, dodge, tick, hasMoved);

            if (isFinished && climb.Mode == ClimbMode.Slipping)
            {
                state.Climb = climb;
                state = LetGo(state, tick);
                ClimbState released = state.Climb;
                released.GrabBlockedUntilTick = tick + (uint)settings.SlipGrabBlockTicks;
                state.Climb = released;

                return state;
            }

            if (isFinished)
            {
                climb.Mode = isMantle ? ClimbMode.None : ClimbMode.Climbing;
                climb.Wall = isMantle ? ClimbWallSide.None : climb.Wall;
                climb.FromWall = climb.Wall;
            }

            if (isBackAtStart)
            {
                climb.Mode = ClimbMode.Climbing;
                climb.Wall = climb.FromWall;
            }

            state.Climb = climb;

            return state;
        }

        private PlayerSimulationState ClimbWall(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            ClimbSettings climbSettings,
            DodgeDefinition dodge,
            uint tick,
            out bool isMovementHandled
        )
        {
            isMovementHandled = false;
            ClimbState climb = state.Climb;

            if (input.IsJumpHeld == false)
                climb.HasReleasedJump = true;

            state.Climb = climb;

            bool wantsLeap = climb.HasReleasedJump && input.IsJumpHeld;

            if (wantsLeap)
                return Leap(state, climbSettings, tick);

            float2 axis = math.clamp(input.MoveAxis, -1f, 1f);
            bool isMoving = math.lengthsq(axis) > 0f;

            if (isMoving && state.Stamina.Current <= NO_STAMINA)
                return LetGo(state, tick);

            float3 feet = state.Movement.Position;
            bool isClimbingUp = axis.y > 0f;
            bool hasReachedTheTop = isClimbingUp && _ledgeMantle.TryStart(
                world,
                feet,
                climb.Wall,
                body.Radius,
                body.Height,
                climbSettings.ClimbTopMantleHeight,
                ref climb
            );

            if (hasReachedTheTop)
            {
                isMovementHandled = true;

                return StartedTransition(state, input, climb, body, world, climbSettings, dodge, tick);
            }

            bool isClimbingDown = axis.y < 0f;
            bool isOnGround = default(VoxelBox).IsSupported(world, feet, body.Radius);

            if (isClimbingDown && isOnGround)
                return LetGo(state, tick);

            WallStep step = StepAlongWall(world, settings, climbSettings, body, feet, climb.Wall, axis);
            isMovementHandled = true;
            bool hasTurnedIntoCorner = step.IsSidewaysBlocked
                && _climbCorners.TryTurnInto(world, step.Feet, step.Sideways, body.Radius, body.Height, ref climb);
            bool hasStartedTransition = hasTurnedIntoCorner == false
                && TryStartWallTransition(world, step, body, climbSettings, ref climb);

            if (hasStartedTransition)
            {
                state.Movement = WithPosition(state.Movement, step.Feet);

                return StartedTransition(state, input, climb, body, world, climbSettings, dodge, tick);
            }

            return HeldOnWall(state, climb, step, feet, body, world, climbSettings, dodge, tick, isMoving);
        }

        private WallStep StepAlongWall(
            IWorld world,
            MovementSettings settings,
            ClimbSettings climbSettings,
            MovementBody body,
            float3 feet,
            ClimbWallSide wall,
            float2 axis
        )
        {
            float3 toWall = _wallFinder.DirectionOf(wall);
            float3 alongWall = math.cross(math.up(), toWall);
            float3 velocity = math.up() * (axis.y * climbSettings.ClimbUpSpeed) + alongWall * (axis.x * climbSettings.ClimbSideSpeed);
            float3 movedFeet = feet;
            _movementStep.MoveThroughVoxels(world, settings, body.Radius, body.Height, ref movedFeet, ref velocity);

            bool isGoingSideways = axis.x != 0f;
            bool isClimbingUp = axis.y > 0f;

            return new WallStep
            {
                Feet = movedFeet,
                Sideways = alongWall * math.sign(axis.x),
                IsSidewaysBlocked = isGoingSideways && math.abs(math.dot(velocity, alongWall)) < STOPPED_SPEED,
                IsUpBlocked = isClimbingUp && math.abs(velocity.y) < STOPPED_SPEED,
                IsClimbingDown = axis.y < 0f,
                IsCenterPastTheEdge = isGoingSideways && _climbCorners.IsCenterOnWall(world, movedFeet, wall, body.Height) == false
            };
        }

        private bool TryStartWallTransition(
            IWorld world,
            WallStep step,
            MovementBody body,
            ClimbSettings settings,
            ref ClimbState climb
        )
        {
            ClimbWallSide wall = climb.Wall;
            bool hasWrappedAround = step.IsCenterPastTheEdge
                && _climbCorners.TryWrapAround(world, step.Feet, wall, step.Sideways, body.Radius, body.Height, ref climb);

            if (hasWrappedAround)
                return true;

            bool hasPassedOverhang = step.IsUpBlocked
                && _climbCorners.TryClimbPastOverhang(world, step.Feet, wall, body.Radius, body.Height, settings, ref climb);

            if (hasPassedOverhang)
                return true;

            bool hasStartedSlip = step.IsUpBlocked
                && _climbCorners.TryStartSlip(world, step.Feet, wall, body.Radius, body.Height, settings, ref climb);

            if (hasStartedSlip)
                return true;

            return step.IsClimbingDown
                && _climbCorners.TryClimbUnderOverhang(world, step.Feet, wall, body.Radius, body.Height, settings, ref climb);
        }

        private PlayerSimulationState HeldOnWall(
            PlayerSimulationState state,
            ClimbState climb,
            WallStep step,
            float3 feet,
            MovementBody body,
            IWorld world,
            ClimbSettings settings,
            DodgeDefinition dodge,
            uint tick,
            bool isMoving
        )
        {
            bool isStillOnWall = _wallFinder.IsHolding(world, step.Feet, climb.Wall, body.Radius, body.Height);
            float3 heldFeet = isStillOnWall ? step.Feet : feet;
            float cornerTurn = _climbCorners.InnerCornerTurn(world, heldFeet, climb.Wall, body.Radius, body.Height, settings.CornerReach);
            MovementState movement = state.Movement;

            movement.Position = heldFeet;
            movement.Velocity = float3.zero;
            movement.IsGrounded = false;
            state.Movement = Facing(movement, _wallFinder.YawFacing(climb.Wall) + cornerTurn);
            state.Climb = climb;

            return WithClimbingStamina(state, settings, dodge, tick, isMoving);
        }

        private PlayerSimulationState StartedTransition(
            PlayerSimulationState state,
            InputCommand input,
            ClimbState climb,
            MovementBody body,
            IWorld world,
            ClimbSettings settings,
            DodgeDefinition dodge,
            uint tick
        )
        {
            state.Climb = climb;

            return Transit(state, input, body, world, settings, dodge, tick);
        }

        private PlayerSimulationState WithClimbingStamina(
            PlayerSimulationState state,
            ClimbSettings settings,
            DodgeDefinition dodge,
            uint tick,
            bool isMoving
        )
        {
            float staminaCost = isMoving ? settings.StaminaPerMovingTick : settings.StaminaPerHoldingTick;
            uint regenBlockedUntilTick = tick + (uint)dodge.StaminaRegenBlockTicks;
            state.Stamina.Current = math.max(NO_STAMINA, state.Stamina.Current - staminaCost);
            state.Stamina.RegenBlockedUntilTick = math.max(state.Stamina.RegenBlockedUntilTick, regenBlockedUntilTick);

            return state;
        }

        private PlayerSimulationState Leap(PlayerSimulationState state, ClimbSettings settings, uint tick)
        {
            float3 awayFromWall = -_wallFinder.DirectionOf(state.Climb.Wall);
            MovementState movement = state.Movement;
            movement.Velocity = new float3(0f, settings.LeapUpSpeed, 0f);
            state.Movement = movement;
            state.Movement.PendingImpulse += awayFromWall * settings.LeapAwaySpeed;
            state.Stamina.Current = math.max(NO_STAMINA, state.Stamina.Current - settings.LeapStaminaCost);

            ClimbState climb = state.Climb;
            climb.Mode = ClimbMode.None;
            climb.GrabBlockedUntilTick = tick + (uint)settings.LeapGrabBlockTicks;
            state.Climb = climb;

            return state;
        }

        private PlayerSimulationState LetGo(PlayerSimulationState state, uint tick)
        {
            MovementState movement = state.Movement;
            movement.Velocity = float3.zero;
            state.Movement = movement;

            ClimbState climb = state.Climb;
            climb.Mode = ClimbMode.None;
            climb.Wall = ClimbWallSide.None;
            climb.FromWall = ClimbWallSide.None;
            climb.GrabBlockedUntilTick = tick;
            state.Climb = climb;

            return state;
        }

        private MovementState WithPosition(MovementState movement, float3 feet)
        {
            movement.Position = feet;

            return movement;
        }

        private MovementState Facing(MovementState movement, float yaw)
        {
            float difference = yaw - movement.Yaw;
            float shortestTurn = difference - FULL_TURN * math.round(difference / FULL_TURN);

            movement.Yaw += shortestTurn;
            movement.Rotation = quaternion.RotateY(movement.Yaw);

            return movement;
        }
    }
}

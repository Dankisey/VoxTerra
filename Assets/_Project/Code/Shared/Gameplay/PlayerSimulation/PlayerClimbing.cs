using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    public static class PlayerClimbing
    {
        private const float NO_STAMINA = 0f;
        private const float FULL_TURN = 2f * math.PI;
        private const float STOPPED_SPEED = 0.0001f;

        /// <summary>Шаг вдоль стены этого тика: куда пришли ступни и во что упёрлись.</summary>
        private struct WallStep
        {
            public float3 Feet;
            public float3 Sideways;
            public bool IsSidewaysBlocked;
            public bool IsUpBlocked;
            public bool IsClimbingDown;
            public bool IsCenterPastTheEdge;
        }

        public static bool IsOnWall(ClimbState climb)
        {
            return climb.Mode != ClimbMode.None;
        }

        /// <summary>Ведёт лазание на этот тик: хват, шаг по стене, переход или отпускание.</summary>
        /// <param name="hasMovedBody">
        /// <c>true</c> — тело этого тика двигало лазание; <c>false</c> — его двигает обычный шаг,
        /// в том числе сразу после отскока или отпускания.
        /// </param>
        /// <returns>Состояние после тика; если игрок сошёл со стены — уже с отпущенной стеной.</returns>
        public static PlayerSimulationState Advance(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            DodgeDefinition dodge,
            bool canMove,
            out bool hasMovedBody
        )
        {
            hasMovedBody = false;
            ClimbSettings climbSettings = settings.Climb;

            if (climbSettings == null)
                return state;

            uint tick = input.ClaimedTick;
            bool isOnWall = IsOnWall(state.Climb);
            bool isPushedOff = isOnWall && math.lengthsq(state.PendingImpulse) > 0f;
            bool mustLetGo = isOnWall && (canMove == false || isPushedOff);

            if (mustLetGo)
                return LetGo(state, tick);

            if (isOnWall == false)
            {
                // Пловец за стену не хватается: он выбирается на берег подтягиванием с поверхности или выпрыгивает.
                float waterDepth = WaterDepth.Of(world, state.Movement.Position);
                bool isSwimming = SwimStep.IsSwimming(settings.Swim, waterDepth, body.Height);
                ClimbState grabbed;
                bool hasGrabbed = isSwimming
                    ? TryClimbOutOfWater(state, input, body, world, settings.Swim, waterDepth, tick, out grabbed)
                    : TryGrab(state, input, body, world, climbSettings, tick, out grabbed);

                if (hasGrabbed == false)
                    return state;

                // Стена гасит толчок, с которым игрок в неё прилетел: иначе он тут же сорвал бы хват.
                state.Climb = grabbed;
                state.PendingImpulse = float3.zero;
            }

            if (ClimbTransition.IsGoing(state.Climb))
            {
                hasMovedBody = true;

                return Transit(state, input, body, world, climbSettings, dodge, tick);
            }

            return ClimbWall(state, input, body, world, settings, climbSettings, dodge, tick, out hasMovedBody);
        }

        /// <summary>Пока действует запрет нового хвата после отскока, движение в покинутую стену не засчитывается.</summary>
        /// <remarks>Иначе игрок, держащий W, гасил бы отскок собственным бегом обратно в стену.</remarks>
        public static float3 WithoutPushIntoLeftWall(ClimbState climb, float3 direction, uint tick)
        {
            bool isLeavingWall = climb.Mode == ClimbMode.None && climb.Wall != ClimbWallSide.None && tick < climb.GrabBlockedUntilTick;

            if (isLeavingWall == false)
                return direction;

            float3 toWall = WallFinder.DirectionOf(climb.Wall);
            float push = math.dot(direction, toWall);

            return push > 0f ? direction - toWall * push : direction;
        }

        private static bool TryGrab(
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
            bool isBusy = state.Action.ActionId != (ushort)CombatActionId.None;
            bool isGrabBlocked = tick < state.Climb.GrabBlockedUntilTick;
            bool canGrab = movement.IsGrounded == false
                && isRising == false
                && isBusy == false
                && isGrabBlocked == false
                && MovementStep.HasMoveDirection(movement.Direction);

            if (canGrab == false)
                return false;

            bool hasWall = WallFinder.TryFindPushedWall(world, movement.Position, movement.Direction, body.Radius, body.Height, out ClimbWallSide side);

            if (hasWall == false)
                return false;

            if (LedgeMantle.TryStart(world, movement.Position, side, body.Radius, body.Height, settings.MantleMaxHeight, ref grabbed))
                return true;

            bool canHold = WallFinder.IsHolding(world, movement.Position, side, body.Radius, body.Height);
            bool canClimb = canHold && input.IsJumpHeld && state.Stamina > NO_STAMINA;

            if (canClimb == false)
                return false;

            grabbed.Mode = ClimbMode.Climbing;
            grabbed.Wall = side;
            grabbed.FromWall = side;
            grabbed.HasReleasedJump = false;

            return true;
        }

        /// <summary>Всплывший пловец, упёршийся в берег, подтягивается на него, как из прыжка.</summary>
        private static bool TryClimbOutOfWater(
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
            bool isAfloat = SwimStep.IsAtSurface(swim, waterDepth, body.Height);
            bool isBusy = state.Action.ActionId != (ushort)CombatActionId.None;
            bool isGrabBlocked = tick < state.Climb.GrabBlockedUntilTick;
            bool isDiving = (input.HeldButtons & PlayerInputButtons.SwimDown) != PlayerInputButtons.None;
            bool canClimbOut = isAfloat
                && isBusy == false
                && isGrabBlocked == false
                && isDiving == false
                && MovementStep.HasMoveDirection(movement.Direction);

            if (canClimbOut == false)
                return false;

            bool hasBank = WallFinder.TryFindPushedWall(world, movement.Position, movement.Direction, body.Radius, body.Height, out ClimbWallSide side);
            float highestBank = body.StepHeight + waterDepth;

            return hasBank && LedgeMantle.TryStart(world, movement.Position, side, body.Radius, body.Height, highestBank, ref grabbed);
        }

        /// <remarks>
        /// Срыв кончается падением, и новый хват на время запрещён: иначе удержанные пробел и W тут же
        /// ловили бы стену ниже.
        /// </remarks>
        private static PlayerSimulationState Transit(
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

            if (isMoving && state.Stamina <= NO_STAMINA)
                return LetGo(state, tick);

            climb.TransitionProgress = ClimbTransition.AdvancedProgress(climb, input.MoveAxis, settings);

            bool hasMoved = climb.TransitionProgress != previousProgress;
            bool isFinished = climb.TransitionProgress >= 1f;
            bool isBackAtStart = isMantle == false && climb.TransitionProgress <= 0f;
            float3 feet = ClimbTransition.FeetAt(climb, settings);
            MovementState movement = state.Movement;

            movement.Position = feet;
            movement.Velocity = float3.zero;
            movement.IsGrounded = isMantle && isFinished && VoxelBox.IsSupported(world, feet, body.Radius);
            state.Movement = Facing(movement, ClimbTransition.YawAt(climb));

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

        /// <remarks>
        /// Порядок: отскок, нет стамины, верх стены, земля внизу, затем шаг вдоль стены — поворот во внутренний
        /// угол, переход через ребро или карниз, иначе удержание.
        /// </remarks>
        private static PlayerSimulationState ClimbWall(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            ClimbSettings climbSettings,
            DodgeDefinition dodge,
            uint tick,
            out bool hasMovedBody
        )
        {
            hasMovedBody = false;
            ClimbState climb = state.Climb;

            if (input.IsJumpHeld == false)
                climb.HasReleasedJump = true;

            state.Climb = climb;

            bool wantsLeap = climb.HasReleasedJump && input.IsJumpHeld;

            if (wantsLeap)
                return Leap(state, climbSettings, tick);

            float2 axis = math.clamp(input.MoveAxis, -1f, 1f);
            bool isMoving = math.lengthsq(axis) > 0f;

            if (isMoving && state.Stamina <= NO_STAMINA)
                return LetGo(state, tick);

            float3 feet = state.Movement.Position;
            bool isClimbingUp = axis.y > 0f;
            bool hasReachedTheTop = isClimbingUp && LedgeMantle.TryStart(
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
                hasMovedBody = true;

                return StartedTransition(state, input, climb, body, world, climbSettings, dodge, tick);
            }

            bool isClimbingDown = axis.y < 0f;
            bool isOnGround = VoxelBox.IsSupported(world, feet, body.Radius);

            if (isClimbingDown && isOnGround)
                return LetGo(state, tick);

            WallStep step = StepAlongWall(world, settings, climbSettings, body, feet, climb.Wall, axis);
            hasMovedBody = true;
            bool hasTurnedIntoCorner = step.IsSidewaysBlocked
                && ClimbCorners.TryTurnInto(world, step.Feet, step.Sideways, body.Radius, body.Height, ref climb);
            bool hasStartedTransition = hasTurnedIntoCorner == false
                && TryStartWallTransition(world, step, body, climbSettings, ref climb);

            if (hasStartedTransition)
            {
                state.Movement = WithPosition(state.Movement, step.Feet);

                return StartedTransition(state, input, climb, body, world, climbSettings, dodge, tick);
            }

            return HeldOnWall(state, climb, step, feet, body, world, climbSettings, dodge, tick, isMoving);
        }

        private static WallStep StepAlongWall(
            IWorld world,
            MovementSettings settings,
            ClimbSettings climbSettings,
            MovementBody body,
            float3 feet,
            ClimbWallSide wall,
            float2 axis
        )
        {
            float3 toWall = WallFinder.DirectionOf(wall);
            float3 alongWall = math.cross(math.up(), toWall);
            float3 velocity = math.up() * (axis.y * climbSettings.ClimbUpSpeed) + alongWall * (axis.x * climbSettings.ClimbSideSpeed);
            float3 movedFeet = feet;

            MovementStep.MoveThroughVoxels(world, settings, body.Radius, body.Height, ref movedFeet, ref velocity);

            bool isGoingSideways = axis.x != 0f;
            bool isClimbingUp = axis.y > 0f;

            return new WallStep
            {
                Feet = movedFeet,
                Sideways = alongWall * math.sign(axis.x),
                IsSidewaysBlocked = isGoingSideways && math.abs(math.dot(velocity, alongWall)) < STOPPED_SPEED,
                IsUpBlocked = isClimbingUp && math.abs(velocity.y) < STOPPED_SPEED,
                IsClimbingDown = axis.y < 0f,
                IsCenterPastTheEdge = isGoingSideways && ClimbCorners.IsCenterOnWall(world, movedFeet, wall, body.Height) == false
            };
        }

        /// <summary>Начинает первый подходящий переход по порядку: выгнутый угол, карниз вверх, срыв под карнизом, карниз вниз.</summary>
        /// <remarks>Каждая попытка меняет <paramref name="climb"/> только при успехе, поэтому следующая видит прежнюю стену.</remarks>
        private static bool TryStartWallTransition(
            IWorld world,
            WallStep step,
            MovementBody body,
            ClimbSettings settings,
            ref ClimbState climb
        )
        {
            ClimbWallSide wall = climb.Wall;
            bool hasWrappedAround = step.IsCenterPastTheEdge
                && ClimbCorners.TryWrapAround(world, step.Feet, wall, step.Sideways, body.Radius, body.Height, ref climb);

            if (hasWrappedAround)
                return true;

            bool hasPassedOverhang = step.IsUpBlocked
                && ClimbCorners.TryClimbPastOverhang(world, step.Feet, wall, body.Radius, body.Height, settings, ref climb);

            if (hasPassedOverhang)
                return true;

            bool hasStartedSlip = step.IsUpBlocked
                && ClimbCorners.TryStartSlip(world, step.Feet, wall, body.Radius, body.Height, settings, ref climb);

            if (hasStartedSlip)
                return true;

            return step.IsClimbingDown
                && ClimbCorners.TryClimbUnderOverhang(world, step.Feet, wall, body.Radius, body.Height, settings, ref climb);
        }

        /// <remarks>Шаг, после которого перед руками нет стены, отменяется: тело остаётся там, где держалось.</remarks>
        private static PlayerSimulationState HeldOnWall(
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
            bool isStillOnWall = WallFinder.IsHolding(world, step.Feet, climb.Wall, body.Radius, body.Height);
            float3 heldFeet = isStillOnWall ? step.Feet : feet;
            float cornerTurn = ClimbCorners.InnerCornerTurn(world, heldFeet, climb.Wall, body.Radius, body.Height, settings.CornerReach);
            MovementState movement = state.Movement;

            movement.Position = heldFeet;
            movement.Velocity = float3.zero;
            movement.IsGrounded = false;
            state.Movement = Facing(movement, WallFinder.YawFacing(climb.Wall) + cornerTurn);
            state.Climb = climb;

            return WithClimbingStamina(state, settings, dodge, tick, isMoving);
        }

        /// <summary>Переход начался в этом тике: тело сразу делает его первый шаг.</summary>
        private static PlayerSimulationState StartedTransition(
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

        private static PlayerSimulationState WithClimbingStamina(
            PlayerSimulationState state,
            ClimbSettings settings,
            DodgeDefinition dodge,
            uint tick,
            bool isMoving
        )
        {
            float staminaCost = isMoving ? settings.StaminaPerMovingTick : settings.StaminaPerHoldingTick;
            uint regenBlockedUntilTick = tick + (uint)dodge.StaminaRegenBlockTicks;
            state.Stamina = math.max(NO_STAMINA, state.Stamina - staminaCost);
            state.StaminaRegenBlockedUntilTick = math.max(state.StaminaRegenBlockedUntilTick, regenBlockedUntilTick);

            return state;
        }

        /// <remarks>
        /// Горизонталь отскока едет толчком: обычный шаг перезаписывает скорость бега каждый тик,
        /// а толчок в воздухе не гаснет. Вертикаль — скорость, дальше её ведёт гравитация.
        /// </remarks>
        private static PlayerSimulationState Leap(PlayerSimulationState state, ClimbSettings settings, uint tick)
        {
            float3 awayFromWall = -WallFinder.DirectionOf(state.Climb.Wall);
            MovementState movement = state.Movement;
            movement.Velocity = new float3(0f, settings.LeapUpSpeed, 0f);
            state.Movement = movement;
            state.PendingImpulse += awayFromWall * settings.LeapAwaySpeed;
            state.Stamina = math.max(NO_STAMINA, state.Stamina - settings.LeapStaminaCost);

            ClimbState climb = state.Climb;
            climb.Mode = ClimbMode.None;
            climb.GrabBlockedUntilTick = tick + (uint)settings.LeapGrabBlockTicks;
            state.Climb = climb;

            return state;
        }

        private static PlayerSimulationState LetGo(PlayerSimulationState state, uint tick)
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

        private static MovementState WithPosition(MovementState movement, float3 feet)
        {
            movement.Position = feet;

            return movement;
        }

        /// <remarks>Курс тела не свёрнут в один оборот: к нужному поворачивает ближайший к нынешнему, а не скачок на полный круг.</remarks>
        private static MovementState Facing(MovementState movement, float yaw)
        {
            float difference = yaw - movement.Yaw;
            float shortestTurn = difference - FULL_TURN * math.round(difference / FULL_TURN);

            movement.Yaw += shortestTurn;
            movement.Rotation = quaternion.RotateY(movement.Yaw);

            return movement;
        }
    }
}

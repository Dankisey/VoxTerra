using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Лазание и подтягивание игрока внутри общего шага: хват, движение по стене, переходы, отскок и отпускание.</summary>
    /// <remarks>
    /// Хват срабатывает сам: тело в воздухе, уже не поднимается и упирается движением в стену. Уступ
    /// в пределах подтягивания подтягивает без пробела; стена выше — лазание, если пробел держат.
    /// На стене нет гравитации, ударов и рывка; стамина общая с рывком, тратится движением по стене
    /// и на стене не восстанавливается. Углы и карниз в блок проходятся переходами (<see cref="ClimbCorners"/>).
    /// </remarks>
    public static class PlayerClimbing
    {
        private const float NO_STAMINA = 0f;
        private const float FULL_TURN = 2f * math.PI;
        private const float STOPPED_SPEED = 0.0001f;

        public static bool IsOnWall(ClimbState climb)
        {
            return climb.Mode != ClimbMode.None;
        }

        /// <summary>Двигает тело на этот тик, если игрок на стене или только что за неё схватился.</summary>
        /// <param name="result">Состояние после тика; при отказе — с отпущенной стеной, если игрок с неё сошёл.</param>
        /// <returns><c>false</c> — тело двигает обычный шаг, в том числе сразу после отскока.</returns>
        public static bool TryMove(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            DodgeDefinition dodge,
            bool canMove,
            out PlayerSimulationState result
        )
        {
            result = state;
            ClimbSettings climbSettings = settings.Climb;

            if (climbSettings == null)
                return false;

            uint tick = input.ClaimedTick;
            bool isOnWall = IsOnWall(state.Climb);
            bool isPushedOff = isOnWall && math.lengthsq(state.PendingImpulse) > 0f;

            if (isOnWall && (canMove == false || isPushedOff))
            {
                result = LetGo(state, tick);

                return false;
            }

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
                    return false;

                // Стена гасит толчок, с которым игрок в неё прилетел: иначе он тут же сорвал бы хват.
                state.Climb = grabbed;
                state.PendingImpulse = float3.zero;
            }

            if (ClimbTransition.IsGoing(state.Climb))
            {
                result = Transit(state, input, body, world, climbSettings, dodge, tick);

                return true;
            }

            return TryClimb(state, input, body, world, settings, climbSettings, dodge, tick, out result);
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
        /// <remarks>
        /// Берег меряется от поверхности воды, как ступень у движения: вровень с водой и на ступень выше.
        /// Нырок у берега выхода не даёт — тело идёт вниз.
        /// </remarks>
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
        /// Подтягивание идёт само, кончается на уступе и стамину не тратит. Остальные переходы двигает
        /// только ввод: на полной доле — снова лазание у новой стены, на нуле — у прежней, откуда
        /// переход начался. Движение по переходу тратит стамину, как лазание. Срыв кончается падением,
        /// и новый хват на время запрещён: иначе удержанные пробел и W тут же ловили бы стену ниже.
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
        /// Наверх игрок уходит подтягиванием, как только верх стены оказывается у рук. Шаг вбок,
        /// упёршийся в стену, поворачивает к ней; шаг за край — за угол; подъём под карниз — от стены
        /// на его переднюю грань. Шаг, после которого тело не касается стены и перейти некуда, отменяется.
        /// </remarks>
        private static bool TryClimb(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            ClimbSettings climbSettings,
            DodgeDefinition dodge,
            uint tick,
            out PlayerSimulationState result
        )
        {
            ClimbState climb = state.Climb;

            if (input.IsJumpHeld == false)
                climb.HasReleasedJump = true;

            state.Climb = climb;

            bool wantsLeap = climb.HasReleasedJump && input.IsJumpHeld;

            if (wantsLeap)
            {
                result = Leap(state, climbSettings, tick);

                return false;
            }

            MovementState movement = state.Movement;
            float2 axis = math.clamp(input.MoveAxis, -1f, 1f);
            bool isMoving = math.lengthsq(axis) > 0f;

            if (isMoving && state.Stamina <= NO_STAMINA)
            {
                result = LetGo(state, tick);

                return false;
            }

            float3 feet = movement.Position;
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
                return Transited(state, input, climb, body, world, climbSettings, dodge, tick, out result);

            bool isClimbingDown = axis.y < 0f;
            bool isOnGround = VoxelBox.IsSupported(world, feet, body.Radius);

            if (isClimbingDown && isOnGround)
            {
                result = LetGo(state, tick);

                return false;
            }

            float3 toWall = WallFinder.DirectionOf(climb.Wall);
            float3 alongWall = math.cross(math.up(), toWall);
            float3 sideways = alongWall * math.sign(axis.x);
            float3 velocity = math.up() * (axis.y * climbSettings.ClimbUpSpeed) + alongWall * (axis.x * climbSettings.ClimbSideSpeed);
            float3 movedFeet = feet;

            MovementStep.MoveThroughVoxels(world, settings, body.Radius, body.Height, ref movedFeet, ref velocity);

            bool isGoingSideways = axis.x != 0f;
            bool isSidewaysBlocked = isGoingSideways && math.abs(math.dot(velocity, alongWall)) < STOPPED_SPEED;
            bool isUpBlocked = isClimbingUp && math.abs(velocity.y) < STOPPED_SPEED;
            bool isCenterPastTheEdge = isGoingSideways && ClimbCorners.IsCenterOnWall(world, movedFeet, climb.Wall, body.Height) == false;

            bool hasTurnedIntoCorner = isSidewaysBlocked
                && ClimbCorners.TryTurnInto(world, movedFeet, sideways, body.Radius, body.Height, ref climb);
            bool hasStartedTransition = hasTurnedIntoCorner == false
                && (isCenterPastTheEdge && ClimbCorners.TryWrapAround(world, movedFeet, climb.Wall, sideways, body.Radius, body.Height, ref climb)
                    || isUpBlocked && ClimbCorners.TryClimbPastOverhang(world, movedFeet, climb.Wall, body.Radius, body.Height, climbSettings, ref climb)
                    || isUpBlocked && ClimbCorners.TryStartSlip(world, movedFeet, climb.Wall, body.Radius, body.Height, climbSettings, ref climb)
                    || isClimbingDown && ClimbCorners.TryClimbUnderOverhang(world, movedFeet, climb.Wall, body.Radius, body.Height, climbSettings, ref climb));

            if (hasStartedTransition)
            {
                state.Movement = WithPosition(movement, movedFeet);

                return Transited(state, input, climb, body, world, climbSettings, dodge, tick, out result);
            }

            bool isStillOnWall = WallFinder.IsHolding(world, movedFeet, climb.Wall, body.Radius, body.Height);
            float3 heldFeet = isStillOnWall ? movedFeet : feet;
            float cornerTurn = ClimbCorners.InnerCornerTurn(world, heldFeet, climb.Wall, body.Radius, body.Height, climbSettings.CornerReach);

            movement.Position = heldFeet;
            movement.Velocity = float3.zero;
            movement.IsGrounded = false;
            state.Movement = Facing(movement, WallFinder.YawFacing(climb.Wall) + cornerTurn);
            state.Climb = climb;
            state = WithClimbingStamina(state, climbSettings, dodge, tick, isMoving);
            result = state;

            return true;
        }

        /// <summary>Переход начался в этом тике: тело сразу делает его первый шаг.</summary>
        private static bool Transited(
            PlayerSimulationState state,
            InputCommand input,
            ClimbState climb,
            MovementBody body,
            IWorld world,
            ClimbSettings settings,
            DodgeDefinition dodge,
            uint tick,
            out PlayerSimulationState result
        )
        {
            state.Climb = climb;
            result = Transit(state, input, body, world, settings, dodge, tick);

            return true;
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

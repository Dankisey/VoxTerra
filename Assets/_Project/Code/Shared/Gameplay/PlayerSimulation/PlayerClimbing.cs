using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Лазание и подтягивание игрока внутри общего шага: хват, движение по стене, отскок и отпускание.</summary>
    /// <remarks>
    /// Хват срабатывает сам: тело в воздухе, уже не поднимается и упирается движением в стену. Уступ
    /// в пределах подтягивания подтягивает без пробела; стена выше — лазание, если пробел держат.
    /// На стене нет гравитации, ударов и рывка; стамина общая с рывком и на стене не восстанавливается.
    /// </remarks>
    public static class PlayerClimbing
    {
        private const float NO_STAMINA = 0f;
        private const float FULL_TURN = 2f * math.PI;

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
                if (TryGrab(state, input, body, world, climbSettings, tick, out ClimbState grabbed) == false)
                    return false;

                // Стена гасит толчок, с которым игрок в неё прилетел: иначе он тут же сорвал бы хват.
                state.Climb = grabbed;
                state.PendingImpulse = float3.zero;
            }

            if (state.Climb.Mode == ClimbMode.Mantling)
            {
                result = Mantle(state, body, world, climbSettings, tick);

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

            if (LedgeMantle.TryStart(world, movement.Position, side, body.Radius, body.Height, settings, tick, ref grabbed))
                return true;

            bool canClimb = input.IsJumpHeld && state.Stamina > NO_STAMINA;

            if (canClimb == false)
                return false;

            grabbed.Mode = ClimbMode.Climbing;
            grabbed.Wall = side;
            grabbed.HasReleasedJump = false;

            return true;
        }

        private static PlayerSimulationState Mantle(
            PlayerSimulationState state,
            MovementBody body,
            IWorld world,
            ClimbSettings settings,
            uint tick
        )
        {
            ClimbState climb = state.Climb;
            float3 feet = LedgeMantle.FeetAt(climb, tick, settings, out bool isFinished);
            MovementState movement = state.Movement;

            movement.Position = feet;
            movement.Velocity = float3.zero;
            movement.IsGrounded = isFinished && VoxelBox.IsSupported(world, feet, body.Radius);
            state.Movement = Facing(movement, climb.Wall);

            if (isFinished)
            {
                climb.Mode = ClimbMode.None;
                climb.Wall = ClimbWallSide.None;
            }

            state.Climb = climb;

            return state;
        }

        /// <remarks>
        /// Край стены держит тело: шаг, после которого оно больше не касается стены, отменяется. Наверх
        /// игрок уходит подтягиванием, как только верх стены оказывается в его пределах.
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

            if (state.Stamina <= NO_STAMINA)
            {
                result = LetGo(state, tick);

                return false;
            }

            MovementState movement = state.Movement;
            float2 axis = math.clamp(input.MoveAxis, -1f, 1f);
            bool isClimbingUp = axis.y > 0f;

            if (isClimbingUp && LedgeMantle.TryStart(world, movement.Position, climb.Wall, body.Radius, body.Height, climbSettings, tick, ref climb))
            {
                state.Climb = climb;
                result = Mantle(state, body, world, climbSettings, tick);

                return true;
            }

            bool isClimbingDown = axis.y < 0f;
            bool isOnGround = VoxelBox.IsSupported(world, movement.Position, body.Radius);

            if (isClimbingDown && isOnGround)
            {
                result = LetGo(state, tick);

                return false;
            }

            float3 toWall = WallFinder.DirectionOf(climb.Wall);
            float3 alongWall = math.cross(math.up(), toWall);
            float3 velocity = math.up() * (axis.y * climbSettings.ClimbUpSpeed) + alongWall * (axis.x * climbSettings.ClimbSideSpeed);
            float3 feet = movement.Position;

            MovementStep.MoveThroughVoxels(world, settings, body.Radius, body.Height, ref feet, ref velocity);

            bool isStillOnWall = WallFinder.IsTouching(world, feet, climb.Wall, body.Radius, body.Height);
            movement.Position = isStillOnWall ? feet : movement.Position;
            movement.Velocity = float3.zero;
            movement.IsGrounded = false;
            state.Movement = Facing(movement, climb.Wall);

            bool isMoving = math.lengthsq(axis) > 0f;
            float staminaCost = isMoving ? climbSettings.StaminaPerMovingTick : climbSettings.StaminaPerHoldingTick;
            uint regenBlockedUntilTick = tick + (uint)dodge.StaminaRegenBlockTicks;
            state.Stamina = math.max(NO_STAMINA, state.Stamina - staminaCost);
            state.StaminaRegenBlockedUntilTick = math.max(state.StaminaRegenBlockedUntilTick, regenBlockedUntilTick);

            result = state;

            return true;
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
            climb.GrabBlockedUntilTick = tick;
            state.Climb = climb;

            return state;
        }

        /// <remarks>Курс тела не свёрнут в один оборот: к стене поворачивает ближайший к нынешнему, а не скачок на полный круг.</remarks>
        private static MovementState Facing(MovementState movement, ClimbWallSide wall)
        {
            float difference = WallFinder.YawFacing(wall) - movement.Yaw;
            float shortestTurn = difference - FULL_TURN * math.round(difference / FULL_TURN);

            movement.Yaw += shortestTurn;
            movement.Rotation = quaternion.RotateY(movement.Yaw);

            return movement;
        }
    }
}

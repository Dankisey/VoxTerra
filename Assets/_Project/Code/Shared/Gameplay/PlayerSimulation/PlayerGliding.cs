using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    public static class PlayerGliding
    {
        private const float HALF = 0.5f;

        /// <summary>Куда смотрит раскрытый планер: курс тела по горизонтали.</summary>
        public static float3 HeadingOf(float yaw)
        {
            return new float3(math.sin(yaw), 0f, math.cos(yaw));
        }

        /// <summary>Планер сложен, потому что тело ухватилось за стену; новое раскрытие — снова новым нажатием.</summary>
        public static GlideState FoldedOnWall(GlideState glide)
        {
            glide.IsOpen = false;
            glide.HasReleasedJump = false;
            glide.JumpHeldTicks = 0;

            return glide;
        }

        /// <summary>Ведёт планер на этот тик: раскрытие, полёт или складывание.</summary>
        /// <param name="hasMovedBody"><c>true</c> — тело этого тика двигал планер; <c>false</c> — его двигает обычный шаг.</param>
        /// <returns>Состояние после тика; без полёта — с обновлёнными признаками пробела и сложенным планером.</returns>
        public static PlayerSimulationState Advance(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            bool canMove,
            out bool hasMovedBody
        )
        {
            hasMovedBody = false;
            GlideSettings glideSettings = settings.Glide;

            if (glideSettings == null)
                return state;

            GlideState glide = WithJumpTracked(state.Glide, state.Movement, input);
            bool isPushed = math.lengthsq(state.PendingImpulse) > 0f;
            bool isHeldUp = IsHeldUp(state.Movement);
            bool isNewPress = input.IsJumpHeld && glide.HasReleasedJump;

            if (glide.IsOpen)
            {
                bool mustFold = isNewPress || canMove == false || isHeldUp || isPushed;

                if (mustFold)
                {
                    state.Glide = Folded(glide, input.IsJumpHeld);

                    return state;
                }
            }
            else
            {
                glide.JumpHeldTicks = isNewPress ? (byte)math.min(glide.JumpHeldTicks + 1, byte.MaxValue) : (byte)0;
                bool isIdle = state.Action.ActionId == (ushort)CombatActionId.None;
                bool isHeldLongEnough = glide.JumpHeldTicks >= glideSettings.OpenHoldTicks;
                bool canOpen = isNewPress
                    && isHeldLongEnough
                    && canMove
                    && isIdle
                    && isPushed == false
                    && state.Movement.IsSteppingUp == false;

                if (canOpen == false)
                {
                    state.Glide = glide;

                    return state;
                }

                glide = GlideStep.Opened(glide, state.Movement.Velocity, glideSettings);
                glide.HasReleasedJump = false;
                glide.JumpHeldTicks = 0;
            }

            hasMovedBody = true;

            return Fly(state, glide, input, body, world, settings, glideSettings);
        }

        private static PlayerSimulationState Fly(
            PlayerSimulationState state,
            GlideState glide,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            GlideSettings glideSettings
        )
        {
            MovementState movement = state.Movement;
            glide = GlideStep.Fly(glide, input.MoveAxis, glideSettings);
            glide = GlideStep.WithWind(glide, IsInUpdraft(world, movement.Position, body.Height), glideSettings);

            float yaw = movement.Yaw + GlideStep.TurnOf(glide, glideSettings);
            float3 velocity = GlideStep.VelocityOf(glide, yaw, glideSettings);
            float3 velocityBeforeHit = velocity;
            MovementStep.MoveThroughVoxels(world, settings, body.Radius, body.Height, ref movement.Position, ref velocity);

            bool hasHit = math.any(velocity != velocityBeforeHit);

            if (hasHit)
                glide.Speed = GlideStep.SpeedAfterHit(glide, yaw, velocity);

            float speedTakenByWall = math.length(velocityBeforeHit.xz - velocity.xz);
            bool hasTouchedWall = speedTakenByWall > 0f;
            bool hasCrashed = speedTakenByWall >= glideSettings.CrashSpeed;

            if (hasCrashed)
                state.Action = CombatActionStateMachine.Staggered(state.Action, input.ClaimedTick, glideSettings.CrashStaggerTicks);

            movement.IsGrounded = VoxelBox.IsSupported(world, movement.Position, body.Radius);
            movement.IsSwimming = SwimStep.IsSwimming(settings.Swim, WaterDepth.Of(world, movement.Position), body.Height);

            // Касание земли, воды или стены складывает планер. Удержанный пробел не должен тут же подбросить севшее тело.
            if (IsHeldUp(movement) || hasTouchedWall)
                glide = Folded(glide, input.IsJumpHeld);

            movement.Velocity = velocity;
            movement.Yaw = yaw;
            movement.Rotation = quaternion.RotateY(yaw);
            movement.Direction = HeadingOf(yaw);
            movement.StepUpDirection = float3.zero;
            movement.IsJumpRequested = false;
            state.Movement = movement;
            state.Glide = glide;

            return state;
        }

        /// <summary>Складывает планер. Нажатие, которым сложили, потрачено: оно не раскроет снова и не подбросит при посадке.</summary>
        private static GlideState Folded(GlideState glide, bool isJumpHeld)
        {
            glide.IsOpen = false;
            glide.HasReleasedJump = false;
            glide.JumpHeldTicks = 0;
            glide.IsJumpLocked = isJumpHeld;

            return glide;
        }

        /// <remarks>На опоре пробел, которым прыгнули, ещё не «отпущен»: раскрывает только следующее нажатие.</remarks>
        private static GlideState WithJumpTracked(GlideState glide, MovementState movement, InputCommand input)
        {
            if (input.IsJumpHeld == false)
            {
                glide.IsJumpLocked = false;
                glide.JumpHeldTicks = 0;
            }

            if (IsHeldUp(movement))
            {
                glide.HasReleasedJump = false;
                glide.JumpHeldTicks = 0;
            }
            else if (input.IsJumpHeld == false)
            {
                glide.HasReleasedJump = true;
            }

            return glide;
        }

        /// <summary>Поток ловится серединой тела: так планер выходит из столба, когда над ним остаётся только голова.</summary>
        private static bool IsInUpdraft(IWorld world, float3 feet, float bodyHeight)
        {
            float3 middle = feet + new float3(0f, bodyHeight * HALF, 0f);

            return world.GetBlock((int3)math.floor(middle)) == BlockType.Updraft;
        }

        private static bool IsHeldUp(MovementState movement)
        {
            return movement.IsGrounded || movement.IsSwimming;
        }
    }
}

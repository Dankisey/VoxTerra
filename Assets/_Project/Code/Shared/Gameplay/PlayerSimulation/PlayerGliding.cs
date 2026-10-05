using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Планер игрока внутри общего шага: раскрытие, полёт и складывание.</summary>
    /// <remarks>
    /// Раскрывает новое нажатие пробела в воздухе — то, которым прыгнули, не считается; летит, пока пробел держат.
    /// Складывается, когда пробел отпущен, тело коснулось земли или воды, схватилось за стену, его толкнули
    /// или лишили управления. Сев с удержанным пробелом, тело не прыгает, пока пробел не отпустят.
    /// Боя в полёте нет — это решают разрешения (<c>CharacterCapabilityRules</c>).
    /// </remarks>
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

            return glide;
        }

        /// <summary>Двигает тело на этот тик, если планер раскрыт или раскрывается.</summary>
        /// <param name="result">Состояние после тика; при отказе — с обновлёнными признаками пробела и сложенным планером.</param>
        /// <returns><c>false</c> — тело двигает обычный шаг.</returns>
        public static bool TryMove(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            bool canMove,
            out PlayerSimulationState result
        )
        {
            result = state;
            GlideSettings glideSettings = settings.Glide;

            if (glideSettings == null)
                return false;

            GlideState glide = WithJumpTracked(state.Glide, state.Movement, input);
            bool isPushed = math.lengthsq(state.PendingImpulse) > 0f;
            bool isHeldUp = IsHeldUp(state.Movement);

            if (glide.IsOpen)
            {
                bool mustFold = input.IsJumpHeld == false || canMove == false || isHeldUp || isPushed;

                if (mustFold)
                {
                    glide.IsOpen = false;
                    glide.IsJumpLocked = isHeldUp && input.IsJumpHeld;
                    result.Glide = glide;

                    return false;
                }
            }
            else
            {
                bool isIdle = state.Action.ActionId == (ushort)CombatActionId.None;
                bool canOpen = isHeldUp == false
                    && glide.HasReleasedJump
                    && input.IsJumpHeld
                    && canMove
                    && isIdle
                    && isPushed == false
                    && state.Movement.IsSteppingUp == false;

                if (canOpen == false)
                {
                    result.Glide = glide;

                    return false;
                }

                glide = GlideStep.Opened(glide, state.Movement.Velocity, glideSettings);
                glide.HasReleasedJump = false;
            }

            result = Fly(state, glide, input, body, world, settings, glideSettings);

            return true;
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

            movement.IsGrounded = VoxelBox.IsSupported(world, movement.Position, body.Radius);
            movement.IsSwimming = SwimStep.IsSwimming(settings.Swim, WaterDepth.Of(world, movement.Position), body.Height);

            // Касание складывает планер. Удержанный пробел не должен тут же подбросить севшее тело.
            if (IsHeldUp(movement))
            {
                glide.IsOpen = false;
                glide.IsJumpLocked = input.IsJumpHeld;
            }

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

        /// <remarks>На опоре пробел, которым прыгнули, ещё не «отпущен»: раскрывает только следующее нажатие.</remarks>
        private static GlideState WithJumpTracked(GlideState glide, MovementState movement, InputCommand input)
        {
            if (input.IsJumpHeld == false)
                glide.IsJumpLocked = false;

            if (IsHeldUp(movement))
                glide.HasReleasedJump = false;
            else if (input.IsJumpHeld == false)
                glide.HasReleasedJump = true;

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

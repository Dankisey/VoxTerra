using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    public static class PlayerSimulationStep
    {
        public static PlayerSimulationState Execute(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            PlayerCombatContent combatContent
        )
        {
            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(state.Health.IsDead, state.Combat.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            if (capabilities.IsAlive == false)
                return StoppedDead(state);

            MovementState movement = state.Movement;
            movement.Direction = capabilities.CanMove ? MovementStep.WorldDirectionOf(input.MoveAxis, input.Yaw) : float3.zero;
            state.Movement = movement;

            state = StartCombatAction(state, input, combatContent);

            CombatActionDefinition playingAction = PlayerPlayingAction.Of(state.Combat.Action, combatContent.Katana, combatContent.Bow, combatContent.Abilities);
            state = MoveBody(state, input, body, world, settings, combatContent.Dodge, playingAction);
            state = PlayerCombatActions.Advance(state, input, input.ClaimedTick, combatContent);

            return state;
        }

        private static PlayerSimulationState StoppedDead(PlayerSimulationState state)
        {
            MovementState movement = state.Movement;
            movement.Direction = float3.zero;
            movement.Velocity = float3.zero;
            movement.IsJumpRequested = false;
            movement.StepUpDirection = float3.zero;
            state.Movement = movement;
            state.Movement.PendingImpulse = float3.zero;
            state.Climb = default(ClimbState);
            state.Glide = default(GlideState);

            return state;
        }

        private static PlayerSimulationState StartCombatAction(
            PlayerSimulationState state,
            InputCommand input,
            PlayerCombatContent combatContent
        )
        {
            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(state.Health.IsDead, state.Combat.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            if (capabilities.CanBufferCombatInput == false)
                return AbilityRules.Recharge(state, combatContent.Abilities, input.ClaimedTick);

            state = PlayerCombatActions.SwitchWeaponIfPressedAtRest(state, input);
            state = PlayerCombatActions.AcceptInput(state, input, combatContent);
            state = AbilityRules.Recharge(state, combatContent.Abilities, input.ClaimedTick);

            bool hasStartedAction = PlayerCombatActions.TryStartBufferedAction(ref state, input, combatContent);
            bool isDodge = state.Combat.Action.ActionId == (ushort)CombatActionId.Dodge;

            if (hasStartedAction && isDodge == false)
                state = WithExtendedCombatMode(state, input);

            state = AbilityRules.WithSelfImpulse(state, combatContent.Abilities, input);

            if (IsHoldingCombatMode(state))
                state = WithExtendedCombatMode(state, input);

            return state;
        }

        private static PlayerSimulationState MoveBody(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            DodgeDefinition dodge,
            CombatActionDefinition playingAction
        )
        {
            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(state.Health.IsDead, state.Combat.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);
            bool isClimbingMovementHandled = false;

            if (state.Glide.IsOpen == false)
                state = PlayerClimbing.Advance(state, input, body, world, settings, dodge, capabilities.CanMove, out isClimbingMovementHandled);

            if (isClimbingMovementHandled)
            {
                state.Movement.IsSwimming = false;
                state.Glide = PlayerGliding.FoldedOnWall(state.Glide);

                return state;
            }

            state = PlayerGliding.Advance(state, input, body, world, settings, capabilities.CanMove, out bool isGlidingMovementHandled);

            if (isGlidingMovementHandled)
                return state;

            MovementState movement = state.Movement;
            SwimSettings swim = settings.Swim;
            float waterDepth = WaterDepth.Of(world, movement.Position);
            bool isSwimming = SwimStep.IsSwimming(swim, waterDepth, body.Height);
            bool isAfloat = isSwimming && SwimStep.IsAtSurface(swim, waterDepth, body.Height);
            movement.Direction = PlayerClimbing.WithoutPushIntoLeftWall(state.Climb, movement.Direction, input.ClaimedTick);

            if (movement.IsSteppingUp && capabilities.CanMove)
                movement.Direction = movement.StepUpDirection;
            bool isJumpHeld = input.IsJumpHeld && state.Glide.IsJumpLocked == false;
            movement.IsJumpRequested = capabilities.CanJump && (movement.IsJumpRequested || isJumpHeld);

            float movementSpeed = MovementSpeedOf(state, body, playingAction, isSwimming);
            movement.Velocity = MovementStep.WithHorizontalSpeed(movement.Velocity, movement.Direction, movementSpeed);
            movement.Velocity = PlayerCombatActions.HorizontalVelocity(state, movement.Velocity, input.ClaimedTick, dodge);
            movement.Velocity += movement.PendingImpulse;

            bool hasFooting = isSwimming ? isAfloat : movement.IsGrounded;
            bool canJump = movement.IsJumpRequested && hasFooting;
            bool isHeldByWater = isSwimming && canJump == false;

            if (canJump)
            {
                movement.Velocity = MovementStep.WithJumpSpeed(movement.Velocity, body.JumpSpeed);
                movement.IsGrounded = false;
            }

            if (isHeldByWater)
                movement.Velocity.y = SwimmingVerticalSpeedOf(movement.Velocity.y, waterDepth, body, input, capabilities.CanMove, swim);

            bool canStepFromWater = isAfloat
                && canJump == false
                && IsDiving(input, capabilities.CanMove) == false
                && settings.Climb == null;
            movement = WithStepUp(movement, body, world, capabilities.CanMove, canStepFromWater);
            bool isFalling = movement.IsGrounded == false && movement.IsSteppingUp == false && isHeldByWater == false;

            if (isFalling)
                movement.Velocity = MovementStep.Fall(movement.Velocity, settings);

            MovementStep.MoveThroughVoxels(world, settings, body.Radius, body.Height, ref movement.Position, ref movement.Velocity);
            movement.IsGrounded = VoxelBox.IsSupported(world, movement.Position, body.Radius);
            movement.IsSwimming = SwimStep.IsSwimming(swim, WaterDepth.Of(world, movement.Position), body.Height);

            bool isHeldAfterTick = movement.IsGrounded || movement.IsSwimming;
            movement.PendingImpulse = MovementStep.ImpulseKeptAfterTick(movement.PendingImpulse, isHeldAfterTick, settings);
            movement.Yaw = BodyYawOf(state.CombatModeUntilTick, input, movement, settings);
            movement.Rotation = quaternion.RotateY(movement.Yaw);
            movement.IsJumpRequested = false;
            state.Movement = movement;

            return state;
        }

        private static float SwimmingVerticalSpeedOf(
            float verticalSpeed,
            float waterDepth,
            MovementBody body,
            InputCommand input,
            bool canMove,
            SwimSettings swim
        )
        {
            bool wantsRise = canMove && input.IsJumpHeld;
            bool wantsDive = IsDiving(input, canMove);

            return SwimStep.VerticalSpeedOf(verticalSpeed, waterDepth, body.Height, wantsRise, wantsDive, swim);
        }

        private static bool IsDiving(InputCommand input, bool canMove)
        {
            bool isDiveHeld = (input.HeldButtons & PlayerInputButtons.SwimDown) != PlayerInputButtons.None;

            return canMove && isDiveHeld;
        }

        private static MovementState WithStepUp(MovementState movement, MovementBody body, IWorld world, bool canMove, bool isAfloat)
        {
            bool wasSteppingUp = movement.IsSteppingUp;
            float3 velocity = movement.Velocity;
            float horizontalSpeed = math.length(new float3(velocity.x, 0f, velocity.z));
            float3 stepDirection = float3.zero;
            float riseSpeed = 0f;
            bool isRising = canMove && StepUpRules.TryRise(
                world,
                body,
                movement.Position,
                horizontalSpeed,
                movement.Direction,
                movement.IsGrounded,
                isAfloat,
                movement.StepUpDirection,
                out stepDirection,
                out riseSpeed
            );

            movement.StepUpDirection = stepDirection;

            if (isRising)
                movement.Velocity.y = riseSpeed;

            bool hasStoppedRising = wasSteppingUp && isRising == false;

            if (hasStoppedRising)
                movement.Velocity = StepUpRules.WithoutLeftoverRise(movement.Velocity);

            return movement;
        }

        private static PlayerSimulationState WithExtendedCombatMode(PlayerSimulationState state, InputCommand input)
        {
            state.CombatModeUntilTick = CombatModeRules.ExtendedUntil(state.CombatModeUntilTick, input.ClaimedTick, CombatModeRules.ACTION_DURATION_TICKS);

            return state;
        }

        private static bool IsHoldingCombatMode(PlayerSimulationState state)
        {
            bool hasAction = state.Combat.Action.ActionId != (ushort)CombatActionId.None;
            bool isDodge = state.Combat.Action.ActionId == (ushort)CombatActionId.Dodge;

            return hasAction && isDodge == false;
        }

        private static float MovementSpeedOf(PlayerSimulationState state, MovementBody body, CombatActionDefinition playingAction, bool isSwimming)
        {
            float baseSpeed = BaseSpeedOf(state, body);
            float speed = isSwimming ? baseSpeed * state.Stats.SwimSpeedShare : baseSpeed;
            ChargeHoldRuleData charge = ActionInputRules.ChargeOf(playingAction);
            bool isSlowedByCharge = charge != null && ActionCharge.IsCharging(state.Combat.Action);

            return isSlowedByCharge ? speed * charge.MovementMultiplier : speed;
        }

        private static float BaseSpeedOf(PlayerSimulationState state, MovementBody body)
        {
            return state.Stats.MoveSpeed > 0f ? state.Stats.MoveSpeed : body.Speed;
        }

        private static float BodyYawOf(uint combatModeUntilTick, InputCommand input, MovementState movement, MovementSettings settings)
        {
            if (CombatModeRules.IsActive(combatModeUntilTick, input.ClaimedTick))
                return input.Yaw;

            if (MovementStep.HasMoveDirection(movement.Direction) == false)
                return movement.Yaw;

            quaternion rotation = MovementStep.TurnedTowards(movement.Rotation, movement.Direction, settings);

            return MovementStep.YawOf(rotation);
        }
    }
}

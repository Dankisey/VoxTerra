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
    public sealed class PlayerSimulationStep
    {
        private readonly AbilityRules _abilityRules;
        private readonly ActionCharge _actionCharge;
        private readonly ActionInputRules _actionInputRules;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatModeRules _combatModeRules;
        private readonly MovementStep _movementStep;
        private readonly PlayerClimbing _playerClimbing;
        private readonly PlayerCombatActions _playerCombatActions;
        private readonly PlayerGliding _playerGliding;
        private readonly PlayerPlayingAction _playerPlayingAction;
        private readonly StepUpRules _stepUpRules;
        private readonly SwimStep _swimStep;
        private readonly WaterDepth _waterDepth;

        public PlayerSimulationStep(
            AbilityRules abilityRulesDependency,
            ActionCharge actionChargeDependency,
            ActionInputRules actionInputRulesDependency,
            CharacterCapabilityRules characterCapabilityRulesDependency,
            CombatModeRules combatModeRulesDependency,
            MovementStep movementStepDependency,
            PlayerClimbing playerClimbingDependency,
            PlayerCombatActions playerCombatActionsDependency,
            PlayerGliding playerGlidingDependency,
            PlayerPlayingAction playerPlayingActionDependency,
            StepUpRules stepUpRulesDependency,
            SwimStep swimStepDependency,
            WaterDepth waterDepthDependency
        )
        {
            _abilityRules = abilityRulesDependency;
            _actionCharge = actionChargeDependency;
            _actionInputRules = actionInputRulesDependency;
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _combatModeRules = combatModeRulesDependency;
            _movementStep = movementStepDependency;
            _playerClimbing = playerClimbingDependency;
            _playerCombatActions = playerCombatActionsDependency;
            _playerGliding = playerGlidingDependency;
            _playerPlayingAction = playerPlayingActionDependency;
            _stepUpRules = stepUpRulesDependency;
            _swimStep = swimStepDependency;
            _waterDepth = waterDepthDependency;
        }

        public PlayerSimulationState Execute(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            PlayerCombatContent combatContent
        )
        {
            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(state.Health.IsDead, state.Combat.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            if (capabilities.IsAlive == false)
                return StoppedDead(state);

            MovementState movement = state.Movement;
            movement.Direction = capabilities.CanMove ? _movementStep.WorldDirectionOf(input.MoveAxis, input.Yaw) : float3.zero;
            state.Movement = movement;

            state = StartCombatAction(state, input, combatContent);

            CombatActionDefinition playingAction = _playerPlayingAction.Of(state.Combat.Action, combatContent.Katana, combatContent.Bow, combatContent.Abilities);
            state = MoveBody(state, input, body, world, settings, combatContent.Dodge, playingAction);
            state = _playerCombatActions.Advance(state, input, input.ClaimedTick, combatContent);

            return state;
        }

        private PlayerSimulationState StoppedDead(PlayerSimulationState state)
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

        private PlayerSimulationState StartCombatAction(
            PlayerSimulationState state,
            InputCommand input,
            PlayerCombatContent combatContent
        )
        {
            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(state.Health.IsDead, state.Combat.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            if (capabilities.CanBufferCombatInput == false)
                return _abilityRules.Recharge(state, combatContent.Abilities, input.ClaimedTick);

            state = _playerCombatActions.SwitchWeaponIfPressedAtRest(state, input);
            state = _playerCombatActions.AcceptInput(state, input, combatContent);
            state = _abilityRules.Recharge(state, combatContent.Abilities, input.ClaimedTick);

            bool hasStartedAction = _playerCombatActions.TryStartBufferedAction(ref state, input, combatContent);
            bool isDodge = state.Combat.Action.ActionId == (ushort)CombatActionId.Dodge;

            if (hasStartedAction && isDodge == false)
                state = WithExtendedCombatMode(state, input);

            state = _abilityRules.WithSelfImpulse(state, combatContent.Abilities, input);

            if (IsHoldingCombatMode(state))
                state = WithExtendedCombatMode(state, input);

            return state;
        }

        private PlayerSimulationState MoveBody(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            DodgeDefinition dodge,
            CombatActionDefinition playingAction
        )
        {
            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(state.Health.IsDead, state.Combat.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);
            bool isClimbingMovementHandled = false;

            if (state.Glide.IsOpen == false)
                state = _playerClimbing.Advance(state, input, body, world, settings, dodge, capabilities.CanMove, out isClimbingMovementHandled);

            if (isClimbingMovementHandled)
            {
                state.Movement.IsSwimming = false;
                state.Glide = _playerGliding.FoldedOnWall(state.Glide);

                return state;
            }

            state = _playerGliding.Advance(state, input, body, world, settings, capabilities.CanMove, out bool isGlidingMovementHandled);

            if (isGlidingMovementHandled)
                return state;

            MovementState movement = state.Movement;
            SwimSettings swim = settings.Swim;
            float waterDepth = _waterDepth.Of(world, movement.Position);
            bool isSwimming = _swimStep.IsSwimming(swim, waterDepth, body.Height);
            bool isAfloat = isSwimming && _swimStep.IsAtSurface(swim, waterDepth, body.Height);
            movement.Direction = _playerClimbing.WithoutPushIntoLeftWall(state.Climb, movement.Direction, input.ClaimedTick);

            if (movement.IsSteppingUp && capabilities.CanMove)
                movement.Direction = movement.StepUpDirection;
            bool isJumpHeld = input.IsJumpHeld && state.Glide.IsJumpLocked == false;
            movement.IsJumpRequested = capabilities.CanJump && (movement.IsJumpRequested || isJumpHeld);

            float movementSpeed = MovementSpeedOf(state, body, playingAction, isSwimming);
            movement.Velocity = _movementStep.WithHorizontalSpeed(movement.Velocity, movement.Direction, movementSpeed);
            movement.Velocity = _playerCombatActions.HorizontalVelocity(state, movement.Velocity, input.ClaimedTick, dodge);
            movement.Velocity += movement.PendingImpulse;

            bool hasFooting = isSwimming ? isAfloat : movement.IsGrounded;
            bool canJump = movement.IsJumpRequested && hasFooting;
            bool isHeldByWater = isSwimming && canJump == false;

            if (canJump)
            {
                movement.Velocity = _movementStep.WithJumpSpeed(movement.Velocity, body.JumpSpeed);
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
                movement.Velocity = _movementStep.Fall(movement.Velocity, settings);
            _movementStep.MoveThroughVoxels(world, settings, body.Radius, body.Height, ref movement.Position, ref movement.Velocity);
            movement.IsGrounded = default(VoxelBox).IsSupported(world, movement.Position, body.Radius);
            movement.IsSwimming = _swimStep.IsSwimming(swim, _waterDepth.Of(world, movement.Position), body.Height);

            bool isHeldAfterTick = movement.IsGrounded || movement.IsSwimming;
            movement.PendingImpulse = _movementStep.ImpulseKeptAfterTick(movement.PendingImpulse, isHeldAfterTick, settings);
            movement.Yaw = BodyYawOf(state.CombatModeUntilTick, input, movement, settings);
            movement.Rotation = quaternion.RotateY(movement.Yaw);
            movement.IsJumpRequested = false;
            state.Movement = movement;

            return state;
        }

        private float SwimmingVerticalSpeedOf(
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

            return _swimStep.VerticalSpeedOf(verticalSpeed, waterDepth, body.Height, wantsRise, wantsDive, swim);
        }

        private bool IsDiving(InputCommand input, bool canMove)
        {
            bool isDiveHeld = (input.HeldButtons & PlayerInputButtons.SwimDown) != PlayerInputButtons.None;

            return canMove && isDiveHeld;
        }

        private MovementState WithStepUp(MovementState movement, MovementBody body, IWorld world, bool canMove, bool isAfloat)
        {
            bool wasSteppingUp = movement.IsSteppingUp;
            float3 velocity = movement.Velocity;
            float horizontalSpeed = math.length(new float3(velocity.x, 0f, velocity.z));
            float3 stepDirection = float3.zero;
            float riseSpeed = 0f;
            bool isRising = canMove && _stepUpRules.TryRise(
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
                movement.Velocity = _stepUpRules.WithoutLeftoverRise(movement.Velocity);

            return movement;
        }

        private PlayerSimulationState WithExtendedCombatMode(PlayerSimulationState state, InputCommand input)
        {
            state.CombatModeUntilTick = _combatModeRules.ExtendedUntil(state.CombatModeUntilTick, input.ClaimedTick, CombatModeRules.ACTION_DURATION_TICKS);

            return state;
        }

        private bool IsHoldingCombatMode(PlayerSimulationState state)
        {
            bool hasAction = state.Combat.Action.ActionId != (ushort)CombatActionId.None;
            bool isDodge = state.Combat.Action.ActionId == (ushort)CombatActionId.Dodge;

            return hasAction && isDodge == false;
        }

        private float MovementSpeedOf(PlayerSimulationState state, MovementBody body, CombatActionDefinition playingAction, bool isSwimming)
        {
            float baseSpeed = BaseSpeedOf(state, body);
            float speed = isSwimming ? baseSpeed * state.Stats.SwimSpeedShare : baseSpeed;
            ChargeHoldRuleData charge = _actionInputRules.ChargeOf(playingAction);
            bool isSlowedByCharge = charge != null && _actionCharge.IsCharging(state.Combat.Action);

            return isSlowedByCharge ? speed * charge.MovementMultiplier : speed;
        }

        private float BaseSpeedOf(PlayerSimulationState state, MovementBody body)
        {
            return state.Stats.MoveSpeed > 0f ? state.Stats.MoveSpeed : body.Speed;
        }

        private float BodyYawOf(uint combatModeUntilTick, InputCommand input, MovementState movement, MovementSettings settings)
        {
            if (_combatModeRules.IsActive(combatModeUntilTick, input.ClaimedTick))
                return input.Yaw;

            if (_movementStep.HasMoveDirection(movement.Direction) == false)
                return movement.Yaw;

            quaternion rotation = _movementStep.TurnedTowards(movement.Rotation, movement.Direction, settings);

            return _movementStep.YawOf(rotation);
        }
    }
}

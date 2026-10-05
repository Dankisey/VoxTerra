using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Единый чистый шаг предсказываемого игрока — его выполняют и сервер, и replay владельца.</summary>
    /// <remarks>Бой дополняет состояние до гравитации и не может обойти столкновения или переписать скорость после них.</remarks>
    public static class PlayerSimulationStep
    {
        public static PlayerSimulationState Execute(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings
        )
        {
            return Execute(state, input, body, world, settings, DodgeDefinition.Default);
        }

        public static PlayerSimulationState Execute(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            DodgeDefinition dodge
        )
        {
            return Execute(state, input, body, world, settings, dodge, null);
        }

        public static PlayerSimulationState Execute(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            DodgeDefinition dodge,
            MeleeWeaponDefinition katana
        )
        {
            return Execute(state, input, body, world, settings, dodge, katana, null);
        }

        public static PlayerSimulationState Execute(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            DodgeDefinition dodge,
            MeleeWeaponDefinition katana,
            BowWeaponDefinition bow
        )
        {
            return Execute(state, input, body, world, settings, dodge, katana, bow, default(AbilitySlots));
        }

        public static PlayerSimulationState Execute(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            DodgeDefinition dodge,
            MeleeWeaponDefinition katana,
            BowWeaponDefinition bow,
            AbilitySlots abilities,
            int inputBufferTicks = CombatCatalogData.DEFAULT_INPUT_BUFFER_TICKS,
            IAimTargetFilter aimTargets = null
        )
        {
            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(state.IsDead, state.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            if (capabilities.IsAlive == false)
                return StoppedDead(state);

            MovementState movement = state.Movement;
            movement.Direction = capabilities.CanMove ? MovementStep.WorldDirectionOf(input.MoveAxis, input.Yaw) : float3.zero;
            state.Movement = movement;

            state = StartCombatAction(state, input, dodge, katana, bow, abilities, (uint)inputBufferTicks, aimTargets);

            CombatActionDefinition playingAction = PlayerPlayingAction.Of(state.Action, katana, bow, abilities);
            state = MoveBody(state, input, body, world, settings, dodge, playingAction);
            state = PlayerCombatActions.Advance(state, input, input.ClaimedTick, dodge, katana, bow, abilities);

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
            state.PendingImpulse = float3.zero;
            state.Climb = default(ClimbState);
            state.Glide = default(GlideState);

            return state;
        }

        /// <remarks>
        /// Заряды возвращаются до попытки старта: иначе нажатие ровно в тик возврата видит слот пустым.
        /// Бой включает начавшееся действие, а не нажатие — промах мимо механики не должен отбирать камеру.
        /// Собственный толчок способности считает шаг, а не сервер: иначе отскок доехал бы через ping телепортом.
        /// </remarks>
        private static PlayerSimulationState StartCombatAction(
            PlayerSimulationState state,
            InputCommand input,
            DodgeDefinition dodge,
            MeleeWeaponDefinition katana,
            BowWeaponDefinition bow,
            AbilitySlots abilities,
            uint inputBufferTicks,
            IAimTargetFilter aimTargets
        )
        {
            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(state.IsDead, state.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            // Нажатия не копятся, например на стене: ни удара, ни способности, ни рывка, ни смены оружия. Заряды копятся.
            if (capabilities.CanBufferCombatInput == false)
                return AbilityRules.Recharge(state, abilities, input.ClaimedTick);

            state = PlayerCombatActions.TrySwitchWeapon(state, input);
            state = PlayerCombatActions.AcceptInput(state, input, inputBufferTicks, katana, bow, abilities);
            state = AbilityRules.Recharge(state, abilities, input.ClaimedTick);

            uint actionInstanceBeforeStart = state.Action.ActionInstanceId;
            state = PlayerCombatActions.TryStartBufferedAction(state, input, dodge, katana, bow, abilities, aimTargets);

            bool hasStartedAction = state.Action.ActionInstanceId != actionInstanceBeforeStart;
            bool isDodge = state.Action.ActionId == (ushort)CombatActionId.Dodge;

            if (hasStartedAction && isDodge == false)
                state = WithExtendedCombatMode(state, input);

            state = AbilityRules.WithSelfImpulse(state, abilities, input);

            if (IsHoldingCombatMode(state))
                state = WithExtendedCombatMode(state, input);

            return state;
        }

        /// <remarks>
        /// Что осталось от толчка, решается после перемещения — по тому, кончился тик на земле или
        /// в воздухе. Спроси опору раньше, и первый тик скачка потерял бы четверть разгона.
        /// Вода держит тело, как земля: толчок в ней гаснет, а не несёт пловца без конца.
        /// Раскрытый планер тянет тело по своему курсу, и стена на пути ловится лазанием, как при беге в неё.
        /// </remarks>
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
            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(state.IsDead, state.Action, state.Climb, state.Movement.IsSwimming, state.Glide.IsOpen);

            float3 inputDirection = state.Movement.Direction;

            if (state.Glide.IsOpen && capabilities.CanMove)
                state.Movement.Direction = PlayerGliding.HeadingOf(state.Movement.Yaw);

            bool isOnWall = PlayerClimbing.TryMove(state, input, body, world, settings, dodge, capabilities.CanMove, out PlayerSimulationState afterClimb);
            state = afterClimb;

            // На стене и при подтягивании из воды никто не плывёт и не планирует: поза и разрешения — от лазания.
            if (isOnWall)
            {
                state.Movement.IsSwimming = false;
                state.Glide = PlayerGliding.FoldedOnWall(state.Glide);

                return state;
            }

            if (PlayerGliding.TryMove(state, input, body, world, settings, capabilities.CanMove, out PlayerSimulationState afterGlide))
                return afterGlide;

            // Сложенный в этом тике планер больше не тянет по курсу: тело слушается ввода.
            state = afterGlide;
            state.Movement.Direction = inputDirection;

            MovementState movement = state.Movement;
            SwimSettings swim = settings.Swim;
            float waterDepth = WaterDepth.Of(world, movement.Position);
            bool isSwimming = SwimStep.IsSwimming(swim, waterDepth, body.Height);
            bool isAfloat = isSwimming && SwimStep.IsAtSurface(swim, waterDepth, body.Height);
            movement.Direction = PlayerClimbing.WithoutPushIntoLeftWall(state.Climb, movement.Direction, input.ClaimedTick);

            // Начатый подъём на ступень доводится до конца: отпущенный посреди, он ронял бы тело обратно.
            if (movement.IsSteppingUp && capabilities.CanMove)
                movement.Direction = movement.StepUpDirection;
            bool isJumpHeld = input.IsJumpHeld && state.Glide.IsJumpLocked == false;
            movement.IsJumpRequested = capabilities.CanJump && (movement.IsJumpRequested || isJumpHeld);

            float movementSpeed = MovementSpeedOf(state, body, playingAction, isSwimming);
            movement.Velocity = MovementStep.WithHorizontalSpeed(movement.Velocity, movement.Direction, movementSpeed);
            movement.Velocity = PlayerCombatActions.HorizontalVelocity(state, movement.Velocity, input.ClaimedTick, dodge);
            movement.Velocity += state.PendingImpulse;

            // Пловец отталкивается только от поверхности: под водой пробел поднимает, а не прыгает со дна.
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

            // Игрок выбирается на берег подтягиванием (PlayerClimbing); ступенью из воды — только без лазания.
            // Нырок у берега — вниз, а не на берег.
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
            state.PendingImpulse = MovementStep.ImpulseKeptAfterTick(state.PendingImpulse, isHeldAfterTick, settings);
            movement.Yaw = BodyYawOf(state.CombatModeUntilTick, input, movement, settings);
            movement.Rotation = quaternion.RotateY(movement.Yaw);
            movement.IsJumpRequested = false;
            state.Movement = movement;

            return state;
        }

        /// <remarks>Пробел и нырок — добровольное движение: при запрете тело просто всплывает.</remarks>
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

        /// <remarks>
        /// Те же правила, что у мобов (<see cref="StepUpRules"/>). Прыжок к этому месту уже снял тело
        /// с земли, поэтому прыжок у ступени остаётся прыжком и не мешает подтягиванию.
        /// </remarks>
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

        /// <remarks>
        /// Режим продлевает и само идущее действие: при удержании кнопки новых нажатий нет,
        /// и долгая связка иначе выпадала бы из боя посреди себя. Рывок бой не держит.
        /// </remarks>
        private static bool IsHoldingCombatMode(PlayerSimulationState state)
        {
            bool hasAction = state.Action.ActionId != (ushort)CombatActionId.None;
            bool isDodge = state.Action.ActionId == (ushort)CombatActionId.Dodge;

            return hasAction && isDodge == false;
        }

        /// <remarks>
        /// Пока действие копит заряд, от бега остаётся доля из правила заряда: лучник натягивает тетиву на ходу медленнее.
        /// В воде от бега остаётся доля стата плавания.
        /// </remarks>
        private static float MovementSpeedOf(PlayerSimulationState state, MovementBody body, CombatActionDefinition playingAction, bool isSwimming)
        {
            float baseSpeed = BaseSpeedOf(state, body);
            float speed = isSwimming ? baseSpeed * state.SwimSpeedShare : baseSpeed;
            ChargeHoldRuleData charge = ActionInputRules.ChargeOf(playingAction);
            bool isSlowedByCharge = charge != null && ActionCharge.IsCharging(state.Action);

            return isSlowedByCharge ? speed * charge.MovementMultiplier : speed;
        }

        /// <remarks>Скорость принадлежит статам; габариты — запасной вариант до первого пересчёта статов.</remarks>
        private static float BaseSpeedOf(PlayerSimulationState state, MovementBody body)
        {
            return state.MoveSpeed > 0f ? state.MoveSpeed : body.Speed;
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

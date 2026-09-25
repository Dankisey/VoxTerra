using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Единый чистый шаг предсказываемого игрока.</summary>
    /// <remarks>
    /// Порядок здесь намеренно повторяет старый <see cref="MovementStep.Execute"/>. Бой
    /// будет дополнять состояние до гравитации, но не сможет обойти collision или записать
    /// свою скорость после него. Так серверный и клиентский replay всегда проходят один путь.
    /// </remarks>
    public static class PlayerSimulationStep
    {
        /// <summary>Считает шаг с базовыми числами рывка для старых изолированных вызовов.</summary>
        public static PlayerSimulationState Execute(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings)
        {
            return Execute(state, input, body, world, settings, DodgeDefinition.Default);
        }

        /// <summary>Считает одно состояние игрока по одному намерению на тик.</summary>
        public static PlayerSimulationState Execute(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            DodgeDefinition dodge)
        {
            return Execute(state, input, body, world, settings, dodge, null);
        }

        /// <summary>Считает тик с данными катаны, которые одинаково известны серверу и владельцу.</summary>
        public static PlayerSimulationState Execute(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            DodgeDefinition dodge,
            MeleeWeaponDefinition katana)
        {
            return Execute(state, input, body, world, settings, dodge, katana, null);
        }

        /// <summary>Считает тик с данными обоих стартовых оружий.</summary>
        public static PlayerSimulationState Execute(
            PlayerSimulationState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings,
            DodgeDefinition dodge,
            MeleeWeaponDefinition katana,
            BowWeaponDefinition bow)
        {
            return Execute(state, input, body, world, settings, dodge, katana, bow, default(AbilitySlots));
        }

        /// <summary>Считает тик со всем предсказываемым боевым содержимым владельца.</summary>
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
            int inputBufferTicks = CombatCatalogData.DEFAULT_INPUT_BUFFER_TICKS)
        {
            MovementState movement = state.Movement;

            if (state.IsDead)
            {
                movement.Direction = float3.zero;
                movement.Velocity = float3.zero;
                movement.IsJumpRequested = false;
                state.Movement = movement;
                state.PendingImpulse = float3.zero;

                return state;
            }

            movement.Direction = MovementStep.WorldDirectionOf(input.MoveAxis, input.Yaw);
            state.Movement = movement;
            state = CombatActionStateMachine.TrySwitchWeapon(state, input);
            state = CombatActionStateMachine.AcceptInput(state, input, (uint)inputBufferTicks);
            // Заряды возвращаются до попытки старта, а не после: иначе нажатие ровно в тик
            // возврата заряда видит слот ещё пустым и пропадает. Вызов идемпотентен, поэтому
            // повторный внутри Advance ничего не меняет.
            state = AbilityRules.Recharge(state, abilities, input.ClaimedTick);
            uint actionInstanceBeforeStart = state.ActionInstanceId;

            state = CombatActionStateMachine.TryStartBufferedAction(state, input, dodge, katana, bow, abilities);

            // Боевой режим включает начавшееся действие, а не нажатие. Иначе способность
            // на откате, пустой слот и клик в чужое действие отбирают камеру ни за что:
            // игрок промахнулся мимо механики, а игра перевела его в бой на три секунды.
            // Рывок сюда не входит: им нельзя загонять себя в бой.
            if (state.ActionInstanceId != actionInstanceBeforeStart
                && state.ActionId != (ushort)CombatActionId.Dodge)
            {
                state.CombatModeUntilTick = CombatMode.ExtendedUntil(
                    state.CombatModeUntilTick,
                    input.ClaimedTick,
                    CombatMode.ACTION_DURATION_TICKS);
            }

            // Собственный толчок способности считает шаг, а не серверный конвейер эффектов:
            // эффект доехал бы до владельца вместе с reconcile, то есть спустя ping, и отскок
            // выглядел бы телепортом. Здесь он ложится в тот же накопитель, из которого ниже
            // его забирает скорость, и переигрывается при откате сам собой.
            state = AbilityRules.WithSelfImpulse(state, abilities, input);

            // Режим продлевает не только нажатие, но и само идущее действие. Иначе долгая
            // связка на зажатой кнопке выпадает из боевого режима посреди себя: продление
            // висело на PressedButtons, а новых нажатий при удержании нет. Ровно та же болезнь
            // была у натяжения лука, и лечилась она тем же продлением, только для одного случая.
            // Рывок сюда не входит: им нельзя удерживать себя в бою.
            if (IsHoldingCombatMode(state))
            {
                state.CombatModeUntilTick = CombatMode.ExtendedUntil(
                    state.CombatModeUntilTick,
                    input.ClaimedTick,
                    CombatMode.ACTION_DURATION_TICKS);
            }

            movement = state.Movement;

            if (state.ActionId != (ushort)CombatActionId.Dodge)
                movement.IsJumpRequested |= input.IsJumpHeld;

            float baseSpeed = SpeedOf(state, body);
            float movementSpeed = CombatActionStateMachine.IsDrawingBow(state) && bow != null
                ? baseSpeed * bow.MovementMultiplier
                : baseSpeed;
            movement.Velocity = MovementStep.WithHorizontalSpeed(movement.Velocity, movement.Direction, movementSpeed);
            movement.Velocity = CombatActionStateMachine.HorizontalVelocity(state, movement.Velocity, input.ClaimedTick, dodge);
            movement.Velocity += state.PendingImpulse;

            if (movement.IsJumpRequested && movement.IsGrounded)
            {
                movement.Velocity = MovementStep.WithJumpSpeed(movement.Velocity, body.JumpSpeed);
                movement.IsGrounded = false;
            }

            if (movement.IsGrounded == false)
                movement.Velocity = MovementStep.Fall(movement.Velocity, settings);

            MovementStep.MoveThroughVoxels(
                world,
                settings,
                body.Radius,
                body.Height,
                ref movement.Position,
                ref movement.Velocity);

            movement.IsGrounded = VoxelBox.IsSupported(world, movement.Position, body.Radius);

            // Что остаётся от толчка, решается уже здесь, по тому, кончился тик на земле или
            // в воздухе: в воздухе горизонталь не гаснет, а вертикаль отрабатывается один раз.
            // Правило целиком — в MovementStep.ImpulseKeptAfterTick. Порядок важен: спроси
            // опору до перемещения, и первый тик скачка потерял бы четверть разгона, потому
            // что в нём персонаж ещё стоит на земле.
            state.PendingImpulse = MovementStep.ImpulseKeptAfterTick(state.PendingImpulse, movement.IsGrounded, settings);
            movement.Yaw = BodyYawOf(state.CombatModeUntilTick, input, movement, settings);
            movement.Rotation = quaternion.RotateY(movement.Yaw);
            movement.IsJumpRequested = false;

            state.Movement = movement;

            state = CombatActionStateMachine.Advance(state, input, input.ClaimedTick, dodge, katana, bow, abilities);

            return state;
        }

        /// <summary>
        /// Скорость бега этого тика.
        /// </summary>
        /// <remarks>
        /// Значение принадлежит статам: пересчитанный <c>MoveSpeed</c> приезжает владельцу
        /// в снимке и переживает откат. Габариты остаются запасным вариантом ровно до первого
        /// пересчёта статов — иначе персонаж на один тик замер бы на месте.
        /// </remarks>
        /// <summary>Держит ли игрока в боевом режиме само идущее действие.</summary>
        private static bool IsHoldingCombatMode(PlayerSimulationState state)
        {
            if (CombatActionStateMachine.IsDrawingBow(state))
                return true;

            return state.ActionId != (ushort)CombatActionId.None
                && state.ActionId != (ushort)CombatActionId.Dodge;
        }

        private static float SpeedOf(PlayerSimulationState state, MovementBody body)
        {
            return state.MoveSpeed > 0f ? state.MoveSpeed : body.Speed;
        }

        private static float BodyYawOf(uint combatModeUntilTick, InputCommand input, MovementState movement, MovementSettings settings)
        {
            if (CombatMode.IsActive(combatModeUntilTick, input.ClaimedTick))
                return input.Yaw;

            if (MovementStep.HasMoveDirection(movement.Direction) == false)
                return movement.Yaw;

            quaternion rotation = MovementStep.TurnedTowards(movement.Rotation, movement.Direction, settings);

            return MovementStep.YawOf(rotation);
        }
    }
}

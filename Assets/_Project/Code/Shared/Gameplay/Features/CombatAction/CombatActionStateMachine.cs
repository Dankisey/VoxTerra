using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Чистые переходы действий владельца и правила буфера боевого ввода.</summary>
    public static class CombatActionStateMachine
    {
        /// <summary>Буфер по умолчанию для вызовов, которым каталог не передали.</summary>
        public const uint INPUT_BUFFER_TICKS = (uint)CombatCatalogData.DEFAULT_INPUT_BUFFER_TICKS;

        /// <summary>Насколько живёт запрос, положенный в буфер удержанием, а не нажатием.</summary>
        /// <remarks>
        /// Один тик: удержание обязано перестать работать в тот же миг, когда кнопку отпустили.
        /// Обычный буфер тут не годится — он существует ради противоположного, чтобы раннее
        /// нажатие дождалось окна.
        /// </remarks>
        private const uint HOLD_REPEAT_BUFFER_TICKS = 1u;

        /// <summary>Добавляет последнее намерение в буфер, не позволяя слабому приоритету стереть сильный.</summary>
        public static PlayerSimulationState AcceptInput(PlayerSimulationState state, InputCommand input)
        {
            return AcceptInput(state, input, INPUT_BUFFER_TICKS);
        }

        /// <summary>То же, но с длиной буфера из боевого каталога.</summary>
        /// <remarks>
        /// Длина буфера — число ощущений, и живёт она в ассете, а не в коде: окно продолжения
        /// связки открывается в самом конце удара, и весь смысл буфера в том, чтобы нажатие,
        /// сделанное раньше, дождалось этого окна.
        /// </remarks>
        public static PlayerSimulationState AcceptInput(PlayerSimulationState state, InputCommand input, uint bufferTicks)
        {
            if (input.ClaimedTick >= state.BufferedInputUntilTick)
            {
                state.BufferedButtons = PlayerInputButtons.None;
                state.BufferedActionYaw = 0f;
            }

            PlayerInputButtons pressed = HighestPriorityButton(input.PressedButtons);
            bool isHoldRepeat = false;

            // Удержание наполняет только уже пустой буфер и только на текущий тик. Иначе
            // одиночный клик даёт два удара: кнопка физически зажата ещё несколько тиков после
            // нажатия, и удержание успевало положить в буфер полноценные двенадцать тиков —
            // как раз до окна продолжения связки.
            if (pressed == PlayerInputButtons.None
                && state.BufferedButtons == PlayerInputButtons.None
                && IsHoldingTheCombo(state, input))
            {
                pressed = PlayerInputButtons.PrimaryAttack;
                isHoldRepeat = true;
            }

            if (pressed == PlayerInputButtons.None)
                return state;

            if (state.BufferedButtons == PlayerInputButtons.None
                || PriorityOf(pressed) <= PriorityOf(state.BufferedButtons))
            {
                state.BufferedButtons = pressed;
                state.BufferedInputUntilTick = input.ClaimedTick + (isHoldRepeat ? HOLD_REPEAT_BUFFER_TICKS : bufferTicks);
                state.BufferedActionYaw = ActionYaw(
                    pressed,
                    state.Movement.Direction,
                    state.Movement.Yaw,
                    input.Yaw,
                    _Project.Code.Shared.Combat.CombatMode.IsActive(state.CombatModeUntilTick, input.ClaimedTick));
            }

            return state;
        }

        /// <summary>Временно меняет два стартовых оружия только в нейтральном состоянии.</summary>
        public static PlayerSimulationState TrySwitchWeapon(PlayerSimulationState state, InputCommand input)
        {
            if ((input.PressedButtons & PlayerInputButtons.SwitchWeapon) == PlayerInputButtons.None
                || state.ActionId != (ushort)CombatActionId.None)
            {
                return state;
            }

            state.EquippedWeaponId = state.EquippedWeaponId == (ushort)CombatActionId.Katana
                ? (ushort)CombatActionId.Bow
                : (ushort)CombatActionId.Katana;

            return state;
        }

        /// <summary>Запускает единственное разрешённое действие из буфера.</summary>
        public static PlayerSimulationState TryStartBufferedAction(
            PlayerSimulationState state,
            InputCommand input,
            DodgeDefinition dodge)
        {
            return TryStartBufferedAction(state, input, dodge, null);
        }

        /// <summary>Запускает из буфера рывок или следующий удар катаны из авторитетного каталога.</summary>
        public static PlayerSimulationState TryStartBufferedAction(
            PlayerSimulationState state,
            InputCommand input,
            DodgeDefinition dodge,
            WeaponDefinition katana)
        {
            return TryStartBufferedAction(state, input, dodge, katana, null);
        }

        /// <summary>Запускает из буфера рывок, способность либо действие выбранного оружия.</summary>
        public static PlayerSimulationState TryStartBufferedAction(
            PlayerSimulationState state,
            InputCommand input,
            DodgeDefinition dodge,
            WeaponDefinition katana,
            WeaponDefinition bow,
            AbilitySlots abilities = default(AbilitySlots),
            AbilityResourceDefinition resource = null)
        {
            if (input.ClaimedTick >= state.BufferedInputUntilTick || state.BufferedButtons == PlayerInputButtons.None)
            {
                state.BufferedButtons = PlayerInputButtons.None;
                state.BufferedActionYaw = 0f;

                return state;
            }

            if (state.BufferedButtons == PlayerInputButtons.Dodge)
            {
                if (CanStartDodge(state) == false)
                    return state;

                if (state.Stamina < dodge.StaminaCost)
                {
                    state.BufferedButtons = PlayerInputButtons.None;

                    return state;
                }

                state.ActionId = (ushort)CombatActionId.Dodge;
                state.ActionPhaseIndex = (byte)CombatActionPhase.Dodge;
                state.ActionPhaseStartedAtTick = input.ClaimedTick;
                state.ActionPhaseEndsAtTick = input.ClaimedTick + (uint)dodge.DurationTicks;
                state.ActionStartedAtTick = input.ClaimedTick;
                state.ActionInstanceId++;
                state.ComboIndex = 0;
                state.LockedYaw = state.BufferedActionYaw;
                state.ActionClaimedTick = input.ClaimedTick;
                state.ActionRequestId = input.RequestId;
                state.Stamina -= dodge.StaminaCost;
                state.StaminaRegenBlockedUntilTick = math.max(
                    state.StaminaRegenBlockedUntilTick,
                    input.ClaimedTick + (uint)dodge.StaminaRegenBlockTicks);
                state.DodgeIFramesUntilTick = input.ClaimedTick + (uint)dodge.IframeEndTick;
                return ClearBuffer(state);
            }

            int abilitySlot = AbilityRules.SlotOf(state.BufferedButtons);

            if (abilitySlot != AbilityRules.NO_SLOT)
                return TryStartAbility(state, input, abilities, resource, abilitySlot);

            if (state.BufferedButtons != PlayerInputButtons.PrimaryAttack)
                return state;

            if (state.EquippedWeaponId == (ushort)CombatActionId.Bow)
                return TryStartBow(state, input, bow);

            if (CanStartKatana(state, input.ClaimedTick, katana) == false)
                return state;

            int comboIndex = NextKatanaComboIndex(state, katana);
            CombatActionTiming action = katana.Actions[comboIndex];
            state.ActionId = (ushort)CombatActionId.Katana;
            state.ActionPhaseIndex = (byte)CombatActionPhase.Windup;
            state.ActionPhaseStartedAtTick = input.ClaimedTick;
            state.ActionPhaseEndsAtTick = input.ClaimedTick + (uint)action.WindupTicks;
            state.ActionStartedAtTick = input.ClaimedTick;
            state.ActionInstanceId++;
            state.ComboIndex = (byte)comboIndex;
            state.LockedYaw = state.BufferedActionYaw;
            state.ActionClaimedTick = input.ClaimedTick;
            state.ActionRequestId = input.RequestId;
            state.DodgeIFramesUntilTick = 0u;

            return ClearBuffer(state);
        }

        /// <summary>Возвращает скорость, которой текущее действие заменяет обычное движение.</summary>
        public static float3 HorizontalVelocity(PlayerSimulationState state, float3 velocity, uint tick, DodgeDefinition dodge)
        {
            if (IsDodgeActive(state, tick) == false)
                return velocity;

            float3 forward = math.mul(quaternion.RotateY(state.LockedYaw), new float3(0f, 0f, 1f));

            return new float3(forward.x * dodge.Speed, velocity.y, forward.z * dodge.Speed);
        }

        /// <summary>Продвигает фазу после её полного тика и восстанавливает доступную стамину.</summary>
        public static PlayerSimulationState Advance(PlayerSimulationState state, uint tick, DodgeDefinition dodge)
        {
            return Advance(state, tick, dodge, null);
        }

        /// <summary>Продвигает фазу катаны по данным действия, не зашивая её тайминги в код.</summary>
        public static PlayerSimulationState Advance(PlayerSimulationState state, uint tick, DodgeDefinition dodge, WeaponDefinition katana)
        {
            return Advance(state, default(InputCommand), tick, dodge, katana, null);
        }

        /// <summary>Продвигает фазу действия с held-вводом, нужным только натяжению лука.</summary>
        public static PlayerSimulationState Advance(
            PlayerSimulationState state,
            InputCommand input,
            uint tick,
            DodgeDefinition dodge,
            WeaponDefinition katana,
            WeaponDefinition bow,
            AbilitySlots abilities = default(AbilitySlots),
            AbilityResourceDefinition resource = null)
        {
            if (tick >= state.StaminaRegenBlockedUntilTick)
                state.Stamina = math.min(dodge.StaminaMax, state.Stamina + dodge.StaminaRegenPerTick);

            if (resource != null && tick >= state.AbilityResourceRegenBlockedUntilTick)
                state.AbilityResource = math.min(resource.Max, state.AbilityResource + resource.RegenPerTick);

            if (state.ActionPhaseIndex == (byte)CombatActionPhase.Stagger
                && tick + 1u >= state.ActionPhaseEndsAtTick)
            {
                return ClearAction(state);
            }

            if (state.ActionId == (ushort)CombatActionId.Katana)
                return AdvanceKatana(state, tick, katana);

            if (state.ActionId == (ushort)CombatActionId.Bow)
                return AdvanceBow(state, input, tick, bow);

            if (state.ActionId == (ushort)CombatActionId.Ability)
                return AdvanceAbility(state, tick, abilities);

            if (state.ActionId != (ushort)CombatActionId.None && tick + 1u >= state.ActionPhaseEndsAtTick)
                return ClearAction(state);

            return state;
        }

        /// <summary>Разрешён ли рывок как отмена текущего действия.</summary>
        public static bool CanStartDodge(PlayerSimulationState state)
        {
            if (state.ActionPhaseIndex == (byte)CombatActionPhase.Stagger
                || state.ActionPhaseIndex == (byte)CombatActionPhase.Dead)
            {
                return false;
            }

            if (state.ActionId == (ushort)CombatActionId.None)
                return true;

            if (state.ActionId == (ushort)CombatActionId.Katana)
            {
                // Фиксация отменяется рывком наравне с отходом: держать финальную позу
                // приятно ровно до тех пор, пока из неё можно уйти.
                return state.ActionPhaseIndex == (byte)CombatActionPhase.Recovery
                    || state.ActionPhaseIndex == (byte)CombatActionPhase.Finish;
            }

            if (state.ActionId == (ushort)CombatActionId.Ability)
                return state.ActionPhaseIndex == (byte)CombatActionPhase.Recovery;

            return state.ActionId == (ushort)CombatActionId.Bow;
        }

        /// <summary>Действуют ли кадры неуязвимости рывка в начале указанного тика.</summary>
        public static bool HasDodgeIFrames(PlayerSimulationState state, uint tick, DodgeDefinition dodge)
        {
            if (state.ActionId != (ushort)CombatActionId.Dodge)
                return false;

            uint firstIFrameTick = state.ActionPhaseStartedAtTick + (uint)dodge.IframeStartTick;

            return tick >= firstIFrameTick && tick < state.DodgeIFramesUntilTick;
        }

        /// <summary>Пока тетива натянута, обычная скорость заменяется multiplier-ом лука.</summary>
        public static bool IsDrawingBow(PlayerSimulationState state)
        {
            return state.ActionId == (ushort)CombatActionId.Bow
                && (state.ActionPhaseIndex == (byte)CombatActionPhase.Draw
                    || state.ActionPhaseIndex == (byte)CombatActionPhase.Hold);
        }

        /// <summary>Прерывает действие эффектом stagger, но сохраняет уже выданные задержки.</summary>
        public static PlayerSimulationState CancelForStagger(PlayerSimulationState state, uint tick, uint durationTicks)
        {
            state.ActionId = (ushort)CombatActionId.None;
            state.ActionPhaseIndex = (byte)CombatActionPhase.Stagger;
            state.ActionPhaseStartedAtTick = tick;
            state.ActionPhaseEndsAtTick = tick + durationTicks;
            state.DodgeIFramesUntilTick = 0u;

            return state;
        }

        /// <summary>Безусловно отменяет все действия при смерти.</summary>
        public static PlayerSimulationState CancelForDeath(PlayerSimulationState state, uint tick)
        {
            state.ActionId = (ushort)CombatActionId.None;
            state.ActionPhaseIndex = (byte)CombatActionPhase.Dead;
            state.ActionPhaseStartedAtTick = tick;
            state.ActionPhaseEndsAtTick = 0u;
            state.BufferedButtons = PlayerInputButtons.None;
            state.BufferedInputUntilTick = 0u;
            state.BufferedActionYaw = 0f;
            state.DodgeIFramesUntilTick = 0u;

            return state;
        }

        private static PlayerSimulationState ClearAction(PlayerSimulationState state)
        {
            state.ActionId = (ushort)CombatActionId.None;
            state.ActionPhaseIndex = (byte)CombatActionPhase.Neutral;
            state.ActionPhaseStartedAtTick = 0u;
            state.ActionPhaseEndsAtTick = 0u;
            state.ActionStartedAtTick = 0u;
            state.ComboIndex = 0;
            state.LockedYaw = 0f;
            state.ActionClaimedTick = 0u;
            state.ActionRequestId = 0;
            state.DodgeIFramesUntilTick = 0u;

            return state;
        }

        private static PlayerSimulationState AdvanceKatana(PlayerSimulationState state, uint tick, WeaponDefinition katana)
        {
            if (katana == null || state.ComboIndex >= katana.Actions.Count)
                return ClearAction(state);

            if (tick + 1u < state.ActionPhaseEndsAtTick)
                return state;

            CombatActionTiming action = katana.Actions[state.ComboIndex];

            if (state.ActionPhaseIndex == (byte)CombatActionPhase.Windup)
                return StartKatanaPhase(state, CombatActionPhase.Active, tick + 1u, action.ActiveTicks);

            if (state.ActionPhaseIndex == (byte)CombatActionPhase.Active)
                return StartKatanaPhase(state, CombatActionPhase.Recovery, tick + 1u, action.RecoveryTicks);

            // Фиксация — последняя фаза удара, а не пауза после него. Пока она идёт, действие
            // принадлежит катане: отсюда и продолжение связки, и продление боевого режима,
            // и запрет начать связку заново. Прежняя «память связки» жила отдельным полем
            // состояния, которое мост не записывал в сущность, и потому не переживала
            // ни одного тика.
            if (state.ActionPhaseIndex == (byte)CombatActionPhase.Recovery)
                return StartKatanaPhase(state, CombatActionPhase.Finish, tick + 1u, action.FinishTicks);

            return ClearAction(state);
        }

        /// <summary>Удержание натягивает лук до предела, отпускание либо отменяет, либо выпускает стрелу.</summary>
        private static PlayerSimulationState AdvanceBow(
            PlayerSimulationState state,
            InputCommand input,
            uint tick,
            WeaponDefinition weapon)
        {
            BowDefinition bow = weapon?.Bow;

            if (bow == null)
                return ClearAction(state);

            if (state.ActionPhaseIndex == (byte)CombatActionPhase.Draw
                || state.ActionPhaseIndex == (byte)CombatActionPhase.Hold)
            {
                if ((input.HeldButtons & PlayerInputButtons.PrimaryAttack) == PlayerInputButtons.None)
                {
                    if (BowMath.IsReleasedEarly(bow, state.ActionStartedAtTick, tick))
                        return ClearAction(state);

                    state.ActionPhaseIndex = (byte)CombatActionPhase.Release;
                    state.ActionPhaseStartedAtTick = tick;
                    state.ActionPhaseEndsAtTick = tick + (uint)bow.ReleaseTicks;

                    return state;
                }

                if (BowMath.DrawTicks(bow, state.ActionStartedAtTick, tick) >= (uint)bow.MaxDrawTicks)
                    state.ActionPhaseIndex = (byte)CombatActionPhase.Hold;

                return state;
            }

            if (state.ActionPhaseIndex == (byte)CombatActionPhase.Release)
            {
                if (tick + 1u < state.ActionPhaseEndsAtTick)
                    return state;

                state.ActionPhaseIndex = (byte)CombatActionPhase.Recovery;
                state.ActionPhaseStartedAtTick = tick + 1u;
                state.ActionPhaseEndsAtTick = tick + 1u + (uint)bow.RecoveryTicks;

                return state;
            }

            return tick + 1u >= state.ActionPhaseEndsAtTick ? ClearAction(state) : state;
        }

        /// <summary>Запускает способность слота: она стартует только из нейтрального состояния.</summary>
        private static PlayerSimulationState TryStartAbility(
            PlayerSimulationState state,
            InputCommand input,
            AbilitySlots abilities,
            AbilityResourceDefinition resource,
            int slot)
        {
            if (CanStartAbility(state) == false)
                return state;

            if (AbilityRules.CanUse(state, abilities, slot, input.ClaimedTick) == false)
                return ClearBuffer(state);

            AbilityDefinition definition = abilities.At(slot);
            state = AbilityRules.Use(state, definition, slot, input.ClaimedTick);

            if (resource != null)
            {
                state.AbilityResourceRegenBlockedUntilTick = math.max(
                    state.AbilityResourceRegenBlockedUntilTick,
                    input.ClaimedTick + (uint)resource.RegenDelayTicks);
            }

            state.ActionId = (ushort)CombatActionId.Ability;
            state.ActionPhaseIndex = (byte)CombatActionPhase.Windup;
            state.ActionPhaseStartedAtTick = input.ClaimedTick;
            state.ActionPhaseEndsAtTick = input.ClaimedTick + (uint)definition.WindupTicks;
            state.ActionStartedAtTick = input.ClaimedTick;
            state.ActionInstanceId++;
            state.ComboIndex = (byte)slot;
            state.LockedYaw = state.BufferedActionYaw;
            state.ActionClaimedTick = input.ClaimedTick;
            state.ActionRequestId = input.RequestId;
            state.DodgeIFramesUntilTick = 0u;

            return ClearBuffer(state);
        }

        /// <summary>Продвигает фазы способности по её definition: замах, активность, отход.</summary>
        private static PlayerSimulationState AdvanceAbility(PlayerSimulationState state, uint tick, AbilitySlots abilities)
        {
            AbilityDefinition definition = abilities.At(state.ComboIndex);

            if (definition == null)
                return ClearAction(state);

            if (tick + 1u < state.ActionPhaseEndsAtTick)
                return state;

            if (state.ActionPhaseIndex == (byte)CombatActionPhase.Windup)
                return StartKatanaPhase(state, CombatActionPhase.Active, tick + 1u, definition.ActiveTicks);

            if (state.ActionPhaseIndex == (byte)CombatActionPhase.Active)
                return StartKatanaPhase(state, CombatActionPhase.Recovery, tick + 1u, definition.RecoveryTicks);

            return ClearAction(state);
        }

        /// <summary>Способность не отменяет ни атаку, ни рывок: ей нужно чистое состояние.</summary>
        private static bool CanStartAbility(PlayerSimulationState state)
        {
            return state.ActionId == (ushort)CombatActionId.None
                && state.ActionPhaseIndex != (byte)CombatActionPhase.Stagger
                && state.ActionPhaseIndex != (byte)CombatActionPhase.Dead;
        }

        private static PlayerSimulationState TryStartBow(PlayerSimulationState state, InputCommand input, WeaponDefinition weapon)
        {
            BowDefinition bow = weapon?.Bow;

            if (bow == null || state.ActionId != (ushort)CombatActionId.None)
                return state;

            state.ActionId = (ushort)CombatActionId.Bow;
            state.ActionPhaseIndex = (byte)CombatActionPhase.Draw;
            state.ActionPhaseStartedAtTick = input.ClaimedTick;
            state.ActionPhaseEndsAtTick = 0u;
            state.ActionStartedAtTick = input.ClaimedTick;
            state.ActionInstanceId++;
            state.ComboIndex = 0;
            state.LockedYaw = state.BufferedActionYaw;
            state.ActionClaimedTick = input.ClaimedTick;
            state.ActionRequestId = input.RequestId;
            state.DodgeIFramesUntilTick = 0u;

            return ClearBuffer(state);
        }

        private static PlayerSimulationState StartKatanaPhase(
            PlayerSimulationState state,
            CombatActionPhase phase,
            uint startedAtTick,
            int durationTicks)
        {
            state.ActionPhaseIndex = (byte)phase;
            state.ActionPhaseStartedAtTick = startedAtTick;
            state.ActionPhaseEndsAtTick = startedAtTick + (uint)durationTicks;

            return state;
        }

        private static bool CanStartKatana(PlayerSimulationState state, uint tick, WeaponDefinition katana)
        {
            if (katana == null || katana.Actions.Count == 0)
                return false;

            if (state.ActionId == (ushort)CombatActionId.None)
                return true;

            if (state.ActionId != (ushort)CombatActionId.Katana
                || state.ActionPhaseIndex != (byte)CombatActionPhase.Finish)
            {
                return false;
            }

            if (state.ComboIndex >= katana.Actions.Count)
                return false;

            CombatActionTiming action = katana.Actions[state.ComboIndex];
            uint continueStartsAtTick = state.ActionPhaseEndsAtTick - (uint)action.ContinueWindowTicks;

            return tick >= continueStartsAtTick;
        }

        /// <summary>
        /// Продолжает ли игрок связку удержанием кнопки, а не новым нажатием.
        /// </summary>
        /// <remarks>
        /// Логика та же, что у зажатого прыжка: держишь кнопку — удар повторяется сам, как
        /// только предыдущий доигран. Буфер при этом наполняется каждый тик, поэтому окно
        /// продолжения связки в конце фиксации застаёт его уже полным.
        ///
        /// <b>Начать связку удержанием нельзя, и это не мелочь.</b> У лука то же самое
        /// удержание левой кнопки означает натяжение, а не выстрел: пустив сюда любое
        /// удержание, мы заставили бы лук стрелять сам. Поэтому условие требует, чтобы удар
        /// катаны уже шёл — а идёт он в том числе всю фиксацию.
        /// </remarks>
        private static bool IsHoldingTheCombo(PlayerSimulationState state, InputCommand input)
        {
            if ((input.HeldButtons & PlayerInputButtons.PrimaryAttack) == PlayerInputButtons.None)
                return false;

            // Условие «не лук», а не «катана»: старт удара разбирается ровно так же, и оружие
            // по умолчанию приезжает нулевым идентификатором, а не идентификатором катаны.
            if (state.EquippedWeaponId == (ushort)CombatActionId.Bow)
                return false;

            return state.ActionId == (ushort)CombatActionId.Katana;
        }

        /// <summary>Какой удар связки пойдёт следующим: продолжение или новый первый.</summary>
        /// <remarks>
        /// Продолжение возможно только пока удар идёт, а идёт он до конца фиксации. Отдельной
        /// памяти связки после конца действия нет намеренно: фиксация длиннее любого разумного
        /// опоздания нажатия, и одно правило вместо двух не расходится само с собой.
        /// </remarks>
        private static int NextKatanaComboIndex(PlayerSimulationState state, WeaponDefinition katana)
        {
            int next = state.ComboIndex + 1;

            // Окно продолжения открывается только в фиксации, то есть удар уже доигран.
            // Исчерпанная связка поэтому начинается заново, а не съедает нажатие: коммитность
            // держит окно, а не отказ.
            if (state.ActionId == (ushort)CombatActionId.Katana)
                return next < katana.Actions.Count ? next : 0;

            return 0;
        }

        private static PlayerSimulationState ClearBuffer(PlayerSimulationState state)
        {
            state.BufferedButtons = PlayerInputButtons.None;
            state.BufferedInputUntilTick = 0u;
            state.BufferedActionYaw = 0f;

            return state;
        }

        private static PlayerInputButtons HighestPriorityButton(PlayerInputButtons buttons)
        {
            if ((buttons & PlayerInputButtons.Dodge) != PlayerInputButtons.None)
                return PlayerInputButtons.Dodge;

            if ((buttons & PlayerInputButtons.AbilityOne) != PlayerInputButtons.None)
                return PlayerInputButtons.AbilityOne;

            if ((buttons & PlayerInputButtons.AbilityTwo) != PlayerInputButtons.None)
                return PlayerInputButtons.AbilityTwo;

            if ((buttons & PlayerInputButtons.AbilityThree) != PlayerInputButtons.None)
                return PlayerInputButtons.AbilityThree;

            if ((buttons & PlayerInputButtons.PrimaryAttack) != PlayerInputButtons.None)
                return PlayerInputButtons.PrimaryAttack;

            return PlayerInputButtons.None;
        }

        private static int PriorityOf(PlayerInputButtons button)
        {
            if (button == PlayerInputButtons.Dodge)
                return 0;

            if ((button & (PlayerInputButtons.AbilityOne | PlayerInputButtons.AbilityTwo | PlayerInputButtons.AbilityThree)) != PlayerInputButtons.None)
                return 1;

            return 2;
        }

        private static bool IsDodgeActive(PlayerSimulationState state, uint tick)
        {
            return state.ActionId == (ushort)CombatActionId.Dodge && tick < state.ActionPhaseEndsAtTick;
        }

        private static float DodgeYaw(float3 direction, float bodyYaw, float lookYaw, bool isCombatMode)
        {
            float horizontalLengthSquared = direction.x * direction.x + direction.z * direction.z;

            if (horizontalLengthSquared > math.EPSILON)
                return math.atan2(direction.x, direction.z);

            return isCombatMode ? lookYaw + math.PI : bodyYaw;
        }

        private static float ActionYaw(
            PlayerInputButtons button,
            float3 direction,
            float bodyYaw,
            float lookYaw,
            bool isCombatMode)
        {
            if (button == PlayerInputButtons.Dodge)
                return DodgeYaw(direction, bodyYaw, lookYaw, isCombatMode);

            if (isCombatMode)
                return lookYaw;

            float horizontalLengthSquared = direction.x * direction.x + direction.z * direction.z;

            return horizontalLengthSquared > math.EPSILON ? math.atan2(direction.x, direction.z) : bodyYaw;
        }
    }
}

using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Чистые правила запуска способности: слот, заряды и откат.</summary>
    /// <remarks>
    /// Правила лежат отдельно от машины действий, потому что их считают обе стороны:
    /// владелец предсказывает списание заряда и откат, сервер повторяет тот же расчёт.
    /// Все границы — абсолютные тики, поэтому переигранный тик даёт тот же ответ.
    ///
    /// <b>Ресурса способностей в игре нет.</b> Ограничителей ровно два: сколько зарядов
    /// накоплено и когда вернётся следующий. Обычная способность живёт с одним зарядом,
    /// и тогда всё это вырождается в привычное «готова или на откате».
    /// </remarks>
    public static class AbilityRules
    {
        public const int NO_SLOT = -1;

        /// <summary>Номер слота, на который нажали, или <see cref="NO_SLOT"/>.</summary>
        public static int SlotOf(PlayerInputButtons button)
        {
            if (button == PlayerInputButtons.AbilityOne)
                return 0;

            if (button == PlayerInputButtons.AbilityTwo)
                return 1;

            return button == PlayerInputButtons.AbilityThree ? 2 : NO_SLOT;
        }

        public static uint ReadyAtTick(PlayerSimulationState state, int slot)
        {
            if (slot == 0)
                return state.AbilityOneReadyAtTick;

            if (slot == 1)
                return state.AbilityTwoReadyAtTick;

            return slot == 2 ? state.AbilityThreeReadyAtTick : uint.MaxValue;
        }

        public static PlayerSimulationState WithReadyAtTick(PlayerSimulationState state, int slot, uint tick)
        {
            if (slot == 0)
                state.AbilityOneReadyAtTick = tick;
            else if (slot == 1)
                state.AbilityTwoReadyAtTick = tick;
            else if (slot == 2)
                state.AbilityThreeReadyAtTick = tick;

            return state;
        }

        public static byte Charges(PlayerSimulationState state, int slot)
        {
            if (slot == 0)
                return state.AbilityOneCharges;

            if (slot == 1)
                return state.AbilityTwoCharges;

            return slot == 2 ? state.AbilityThreeCharges : (byte)0;
        }

        public static PlayerSimulationState WithCharges(PlayerSimulationState state, int slot, int charges)
        {
            byte value = charges < 0 ? (byte)0 : (byte)charges;

            if (slot == 0)
                state.AbilityOneCharges = value;
            else if (slot == 1)
                state.AbilityTwoCharges = value;
            else if (slot == 2)
                state.AbilityThreeCharges = value;

            return state;
        }

        /// <summary>Полный запас зарядов слота. Пустой слот даёт ноль и не запускается.</summary>
        public static byte FullChargesOf(AbilitySlots slots, int slot)
        {
            AbilityDefinition definition = slots.At(slot);

            return definition == null ? (byte)0 : (byte)definition.MaxCharges;
        }

        /// <summary>Готова ли способность слота: есть definition, жив владелец и остался заряд.</summary>
        public static bool CanUse(PlayerSimulationState state, AbilitySlots slots, int slot)
        {
            AbilityDefinition definition = slots.At(slot);

            if (definition == null || state.IsDead)
                return false;

            return Charges(state, slot) > 0;
        }

        /// <summary>Тратит заряд и, если откат ещё не идёт, заводит его от текущего тика.</summary>
        /// <remarks>
        /// Условие «откат ещё не идёт» и есть вся разница между зарядами и обычным откатом:
        /// пока восстановление запущено, трата следующего заряда его не продлевает. Иначе
        /// способность с запасом восстанавливалась бы тем медленнее, чем чаще ей пользуются,
        /// и запас переставал бы что-либо значить.
        ///
        /// Проверяется именно срок, а не «был ли запас полон». Полный запас всегда держит
        /// срок нулевым (см. <see cref="Recharge"/>), поэтому оба случая ловятся одним
        /// сравнением, а слот, оставшийся с просроченным сроком, не зависает навсегда.
        /// </remarks>
        public static PlayerSimulationState Use(PlayerSimulationState state, AbilityDefinition definition, int slot, uint tick)
        {
            bool isRechargeIdle = tick >= ReadyAtTick(state, slot);

            state = WithCharges(state, slot, Charges(state, slot) - 1);

            if (isRechargeIdle)
                state = WithReadyAtTick(state, slot, tick + (uint)definition.CooldownTicks);

            return state;
        }


        /// <summary>Тик, с которого способность бьёт: конец замаха, но не раньше следующего тика.</summary>
        /// <remarks>
        /// Момент считается из definition, а не ловится по текущей фазе. Фазы двигаются в конце
        /// шага владельца и начинаются со следующего тика, поэтому активная фаза длиной в один
        /// тик заменяется в том же шаге, в котором завелась: состояния «сейчас Active, и началась
        /// она сегодня» не бывает ни на одном тике. Максимум с единицей — не перестраховка:
        /// замах нулевой длины всё равно занимает тик, в который действие началось.
        ///
        /// Число читают двое: система, заводящая запрос применения на сервере, и шаг владельца,
        /// который предсказывает собственный импульс. Оба обязаны получить один и тот же тик.
        /// </remarks>
        public static uint ActiveStartTickOf(uint actionStartedAtTick, AbilityDefinition definition)
        {
            if (definition == null)
                return 0u;

            uint windup = definition.WindupTicks > 1 ? (uint)definition.WindupTicks : 1u;

            return actionStartedAtTick + windup;
        }

        /// <summary>Кладёт собственный импульс способности в накопитель владельца.</summary>
        /// <remarks>
        /// <b>Своё движение способности живёт в шаге владельца, а не в списке эффектов, и это
        /// не отступление от «способность — это данные».</b> Эффекты выпускает серверный
        /// конвейер, и до владельца толчок доезжает вместе с reconcile — то есть спустя ping.
        /// Клиент всё это время стоит на месте, а потом его переносит: снаружи это читается
        /// телепортом, а не прыжком. Импульс, посчитанный шагом, отрабатывается у владельца
        /// в тот же тик, что и на сервере, и переигрывается при откате сам собой.
        ///
        /// Направление берётся из курса и наклона взгляда, а доля вертикали задана числом:
        /// иначе высота прыжка зависела бы от того, куда смотрит игрок.
        /// </remarks>
        public static PlayerSimulationState WithSelfImpulse(
            PlayerSimulationState state,
            AbilitySlots slots,
            InputCommand input)
        {
            if (state.ActionId != (ushort)CombatActionId.Ability)
                return state;

            AbilityDefinition definition = slots.At(state.ComboIndex);

            if (definition == null || definition.SelfImpulse.Speed <= 0f)
                return state;

            if (ActiveStartTickOf(state.ActionStartedAtTick, definition) != input.ClaimedTick)
                return state;

            state.PendingImpulse += definition.SelfImpulse.Of(state.LockedYaw, input.Pitch);

            return state;
        }
        /// <summary>Возвращает в слоты то, что успело восстановиться к этому тику.</summary>
        /// <remarks>
        /// Заряд возвращается по одному: дошли до срока — плюс один, и если запас всё ещё
        /// не полон, следующий срок отсчитывается от предыдущего. Догон циклом, а не одним
        /// прибавлением, потому что тик может прийти сильно позже срока — например после
        /// отката предсказания на десяток тиков назад и переигрывания вперёд.
        ///
        /// <b>Полный запас обнуляет срок.</b> Это и делает <see cref="Use"/> однозначным:
        /// нулевой срок всегда в прошлом, значит трата из полного запаса всегда заводит
        /// откат заново.
        ///
        /// <b>Нулевой откат означает «всегда готова».</b> Такой способности нечем
        /// восстанавливаться, и без этого она сработала бы ровно один раз за жизнь.
        ///
        /// Вызов идемпотентен внутри одного тика: после выдачи заряда срок уходит вперёд
        /// либо обнуляется при полном запасе, и второй вызов на том же тике не даёт ничего.
        /// </remarks>
        public static PlayerSimulationState Recharge(PlayerSimulationState state, AbilitySlots slots, uint tick)
        {
            for (int slot = 0; slot < AbilitySlots.CAPACITY; slot++)
            {
                AbilityDefinition definition = slots.At(slot);

                if (definition == null)
                    continue;

                int charges = Charges(state, slot);

                if (definition.CooldownTicks <= 0)
                {
                    charges = definition.MaxCharges;
                }
                else
                {
                    while (charges < definition.MaxCharges && tick >= ReadyAtTick(state, slot))
                    {
                        charges++;
                        state = WithReadyAtTick(state, slot, ReadyAtTick(state, slot) + (uint)definition.CooldownTicks);
                    }
                }

                if (charges >= definition.MaxCharges)
                    state = WithReadyAtTick(state, slot, 0u);

                state = WithCharges(state, slot, charges);
            }

            return state;
        }
    }
}

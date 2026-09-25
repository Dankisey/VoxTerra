using System.Globalization;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.PlayerSimulation;

namespace _Project.Code.Client.UI.CombatDebug
{
    /// <summary>
    /// Превращает боевое состояние игрока в текст оверлея.
    /// </summary>
    /// <remarks>
    /// Отдельно от оверлея, потому что это единственная его часть, у которой есть верный
    /// и неверный ответ: остальное — поиск своего объекта, клавиша и рисование. Здесь же
    /// проверяется главное правило этого HUD — <b>ни одного абсолютного номера тика</b>.
    /// Абсолютные номера в проекте живут в трёх осях сразу, и человек, вычитающий их
    /// глазами, делает неверный вывод чаще, чем верный; «через 12 тиков» одинаково честно
    /// в любой оси. Исключений два, и оба подписаны: собственный тик — точка отсчёта,
    /// от которой считаются остальные, а заявленный тик атаки печатается номером потому,
    /// что смотрят на него ровно затем, чтобы сверить с логом сервера.
    /// </remarks>
    public static class CombatDebugText
    {
        /// <summary>Сколько строк занимает результат: по нему оверлей задаёт размер панели.</summary>
        public const int LINE_COUNT = 10;

        public const string NO_VALUE = "—";

        private const string VALUE_FORMAT = "0.0";
        private const string SPEED_FORMAT = "0.00";
        private const string MULTIPLIER_FORMAT = "0.00";

        private const ushort KATANA_WEAPON_ID = 1;
        private const ushort BOW_WEAPON_ID = 2;

        /// <summary>Сколько тиков осталось до момента, или прочерк, если он уже прошёл.</summary>
        public static string Remaining(uint untilTick, uint tick)
        {
            return untilTick > tick ? (untilTick - tick) + " t" : NO_VALUE;
        }

        public static string Build(PlayerSimulationState state, CombatDebugContext context)
        {
            return HealthLine(state, context) + "\n"
                   + ActionLine(state, context) + "\n"
                   + BufferLine(state, context) + "\n"
                   + StaminaLine(state, context) + "\n"
                   + AbilityLine(state, context) + "\n"
                   + StatsLine(context) + "\n"
                   + TeamLine(state, context) + "\n"
                   + NetworkLine(state, context) + "\n"
                   + RejectLine(context) + "\n"
                   + "F8 hide";
        }

        private static string Number(float value, string format)
        {
            return value.ToString(format, CultureInfo.InvariantCulture);
        }

        private static string WeaponName(ushort weaponId)
        {
            return weaponId switch
            {
                KATANA_WEAPON_ID => "katana",

                BOW_WEAPON_ID => "bow",

                _ => NO_VALUE
            };
        }

        private static string RejectReason(CombatLagCompensationRejectReason reason)
        {
            return reason == CombatLagCompensationRejectReason.None ? NO_VALUE : reason.ToString();
        }

        private static string HealthLine(PlayerSimulationState state, CombatDebugContext context)
        {
            string health = Number(state.HealthCurrent, VALUE_FORMAT) + "/" + Number(state.HealthMax, VALUE_FORMAT);

            return $"health {health}, dead {(state.IsDead ? "yes" : "no")}, "
                   + $"respawn {Remaining(state.RespawnAtTick, context.Tick)}, "
                   + $"protection {Remaining(state.SpawnProtectionUntilTick, context.Tick)}";
        }

        private static string ActionLine(PlayerSimulationState state, CombatDebugContext context)
        {
            CombatActionId action = (CombatActionId)state.ActionId;
            CombatActionPhase phase = (CombatActionPhase)state.ActionPhaseIndex;

            return $"action {action} / {phase}, ends {Remaining(state.ActionPhaseEndsAtTick, context.Tick)}, "
                   + $"combo {state.ComboIndex}, instance {state.ActionInstanceId}";
        }

        /// <remarks>
        /// Заявленный тик печатается номером намеренно: сервер пишет в лог отказа именно
        /// его, и сверять их приходится числом в число. Остальные границы здесь и всюду
        /// ниже — остаток тиков.
        /// </remarks>
        private static string BufferLine(PlayerSimulationState state, CombatDebugContext context)
        {
            string buffered = state.BufferedInputUntilTick > context.Tick
                ? state.BufferedButtons.ToString()
                : NO_VALUE;

            return $"buffered {buffered} for {Remaining(state.BufferedInputUntilTick, context.Tick)}, "
                   + $"claimed tick {state.ActionClaimedTick}, request {state.ActionRequestId}";
        }

        private static string StaminaLine(PlayerSimulationState state, CombatDebugContext context)
        {
            return $"stamina {Number(state.Stamina, VALUE_FORMAT)}, "
                   + $"regen blocked {Remaining(state.StaminaRegenBlockedUntilTick, context.Tick)}, "
                   + $"i-frames {Remaining(state.DodgeIFramesUntilTick, context.Tick)}, "
                   + $"untouchable {Remaining(context.EffectInvulnerableUntilTick, context.Tick)}, "
                   + $"parry {Remaining(context.ParryUntilTick, context.Tick)}, "
                   + $"unseen {Remaining(context.InvisibleUntilTick, context.Tick)}";
        }

        private static string AbilityLine(PlayerSimulationState state, CombatDebugContext context)
        {
            return $"abilities Q {NameOf(context, 0)} {state.AbilityOneCharges}/{Remaining(state.AbilityOneReadyAtTick, context.Tick)}, "
                   + $"E {NameOf(context, 1)} {state.AbilityTwoCharges}/{Remaining(state.AbilityTwoReadyAtTick, context.Tick)}, "
                   + $"R {NameOf(context, 2)} {state.AbilityThreeCharges}/{Remaining(state.AbilityThreeReadyAtTick, context.Tick)}";
        }

        /// <summary>Имя способности в слоте: им отладочный перебор перестаёт быть слепым.</summary>
        /// <remarks>
        /// Берётся имя ассета, а не номер: номера у способностей, снарядов и статусов живут
        /// в независимых пространствах, и «3» в строке не сказало бы ничего.
        /// </remarks>
        private static string NameOf(CombatDebugContext context, int slot)
        {
            AbilityDefinition definition = context.Abilities.At(slot);

            return definition == null ? NO_VALUE : definition.name;
        }

        /// <summary>Множители урона и число висящих на сущности модификаторов.</summary>
        /// <remarks>
        /// Клич и метка не заводят статуса и не трогают здоровье — они множат урон, а это
        /// стат. Без этой строки обе способности проверялись вслепую: снаружи у них нет
        /// ни искры, ни цифры, а поле статусов у них по определению пустое.
        /// </remarks>
        private static string StatsLine(CombatDebugContext context)
        {
            if (context.HasStats == false)
                return "stats " + NO_VALUE + " (server-side)";

            return $"stats damage dealt x{Number(context.DamageDealtMultiplier, MULTIPLIER_FORMAT)}, "
                   + $"damage taken x{Number(context.DamageTakenMultiplier, MULTIPLIER_FORMAT)}, "
                   + $"modifiers {context.StatModifierCount}";
        }

        private static string TeamLine(PlayerSimulationState state, CombatDebugContext context)
        {
            string team = context.HasTeam
                ? context.TeamId + ", pvp " + (context.IsPvPEnabled ? "on" : "off")
                : NO_VALUE;

            return $"team {team}, statuses {state.PredictedStatusCount}, "
                   + $"move speed {Number(state.MoveSpeed, SPEED_FORMAT)}";
        }

        private static string NetworkLine(PlayerSimulationState state, CombatDebugContext context)
        {
            return $"combat mode {Remaining(state.CombatModeUntilTick, context.Tick)}, "
                   + $"weapon {WeaponName(state.EquippedWeaponId)}, "
                   + $"ping {context.PingMilliseconds} ms, own tick {context.Tick}";
        }

        private static string RejectLine(CombatDebugContext context)
        {
            return $"lag-comp reject {RejectReason(context.RejectReason)} (server-side), "
                   + $"network id {context.NetworkId}";
        }
    }
}

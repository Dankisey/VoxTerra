using System.Globalization;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using Unity.Mathematics;

namespace _Project.Code.Client.UI.CombatDebug
{
    /// <remarks>
    /// Главное правило этого HUD — ни одного абсолютного номера тика: номера живут в разных
    /// осях, и вычитать их глазами значит ошибаться. Печатается остаток, «через 12 t».
    /// Исключений два: собственный тик как точка отсчёта и заявленный тик атаки — его сверяют с логом сервера.
    /// </remarks>
    public static class CombatDebugText
    {
        public const int COMBAT_LINE_COUNT = 17;
        public const int MOVEMENT_LINE_COUNT = 8;
        public const int LINE_COUNT = COMBAT_LINE_COUNT + MOVEMENT_LINE_COUNT;
        public const string NO_VALUE = "—";

        private const string VALUE_FORMAT = "0.0";
        private const string SPEED_FORMAT = "0.00";
        private const string MULTIPLIER_FORMAT = "0.00";
        private const ushort KATANA_WEAPON_ID = 1;
        private const ushort BOW_WEAPON_ID = 2;
        private const int FIRST_SLOT = 0;
        private const int SECOND_SLOT = 1;
        private const int THIRD_SLOT = 2;

        public static string Remaining(uint untilTick, uint tick)
        {
            bool isAhead = untilTick > tick;
            uint ticksLeft = isAhead ? untilTick - tick : 0u;

            return isAhead ? ticksLeft + " t" : NO_VALUE;
        }

        public static string Build(PlayerSimulationState state, CombatDebugContext context)
        {
            return BuildCombat(state, context) + "\n" + BuildMovement(state, context);
        }

        public static string BuildCombat(PlayerSimulationState state, CombatDebugContext context)
        {
            return "Combat · F8\n"
                + HealthLine(state, context) + "\n"
                + ActionLine(state, context) + "\n"
                + BufferLine(state, context) + "\n"
                + StaminaLine(state, context) + "\n"
                + AbilityLine(state, context) + "\n"
                + StatsLine(context) + "\n"
                + TeamLine(state, context) + "\n"
                + NetworkLine(state, context) + "\n"
                + RejectLine(context);
        }

        public static string BuildMovement(PlayerSimulationState state, CombatDebugContext context)
        {
            string position = VectorText(state.Movement.Position);
            string velocity = VectorText(state.Movement.Velocity);
            string moveSpeed = Number(state.MoveSpeed, SPEED_FORMAT);
            string ground = YesNo(state.Movement.IsGrounded);
            string swim = YesNo(state.Movement.IsSwimming);
            string breath = context.BreathTicksLeft < 0 ? NO_VALUE : context.BreathTicksLeft + "/" + context.MaxBreathTicks + " t";

            return "Movement · F8\n"
                + $"position {position}\n"
                + $"velocity {velocity}\n"
                + $"move speed {moveSpeed} · grounded {ground}\n"
                + $"swim {swim} · breath {breath}\n"
                + $"climb {state.Climb.Mode}\n"
                + GlideText(state.Glide);
        }

        private static string HealthLine(PlayerSimulationState state, CombatDebugContext context)
        {
            string health = Number(state.HealthCurrent, VALUE_FORMAT) + "/" + Number(state.HealthMax, VALUE_FORMAT);
            string dead = YesNo(state.IsDead);
            string respawn = Remaining(state.RespawnAtTick, context.Tick);

            return $"health {health} · dead {dead} · respawn {respawn}";
        }

        private static string ActionLine(PlayerSimulationState state, CombatDebugContext context)
        {
            CombatActionId action = (CombatActionId)state.Action.ActionId;
            CombatActionPhase phase = (CombatActionPhase)state.Action.PhaseIndex;
            string phaseEnds = Remaining(state.Action.PhaseEndsAtTick, context.Tick);

            return $"action {action} / {phase} · ends {phaseEnds}\n"
                + $"combo {state.Action.ComboIndex} · instance {state.Action.ActionInstanceId}";
        }

        private static string BufferLine(PlayerSimulationState state, CombatDebugContext context)
        {
            bool hasBufferedInput = state.BufferedInputUntilTick > context.Tick;
            string buffered = hasBufferedInput ? state.BufferedButtons.ToString() : NO_VALUE;
            string bufferLeft = Remaining(state.BufferedInputUntilTick, context.Tick);

            return $"buffered {buffered} for {bufferLeft}\n"
                + $"claimed tick {state.Action.ClaimedTick} · request {state.Action.RequestId}";
        }

        /// <remarks>
        /// Защита появления, кадры рывка и дым — всё статусы, и мост везёт их общий срок одним
        /// числом: «untouchable» покрывает их все.
        /// </remarks>
        private static string StaminaLine(PlayerSimulationState state, CombatDebugContext context)
        {
            string stamina = Number(state.Stamina, VALUE_FORMAT);
            string regenBlocked = Remaining(state.StaminaRegenBlockedUntilTick, context.Tick);
            string untouchable = Remaining(context.InvulnerableUntilTick, context.Tick);
            string parry = Remaining(context.ParryUntilTick, context.Tick);
            string unseen = Remaining(context.InvisibleUntilTick, context.Tick);

            return $"stamina {stamina} · regen blocked {regenBlocked}\n"
                + $"untouchable {untouchable} · parry {parry} · unseen {unseen}";
        }

        /// <remarks>Наклон и крен — в градусах: так их сверяют с настройками планера.</remarks>
        private static string GlideText(GlideState glide)
        {
            if (glide.IsOpen == false)
                return $"glide off\nnose {NO_VALUE} · bank {NO_VALUE} · lift {NO_VALUE}";

            string speed = Number(glide.Speed, VALUE_FORMAT);
            string pitch = Number(math.degrees(glide.Pitch), VALUE_FORMAT);
            string bank = Number(math.degrees(glide.Bank), VALUE_FORMAT);
            string lift = Number(glide.Lift, VALUE_FORMAT);
            string stall = glide.IsStalled ? " stall" : string.Empty;

            return $"glide {speed} m/s · lift {lift}{stall}\nnose {pitch}° · bank {bank}°";
        }

        private static string AbilityLine(PlayerSimulationState state, CombatDebugContext context)
        {
            string first = SlotText(context, FIRST_SLOT, state.AbilityOneCharges, state.AbilityOneReadyAtTick);
            string second = SlotText(context, SECOND_SLOT, state.AbilityTwoCharges, state.AbilityTwoReadyAtTick);
            string third = SlotText(context, THIRD_SLOT, state.AbilityThreeCharges, state.AbilityThreeReadyAtTick);

            return $"Q {first}\nE {second}\nR {third}";
        }

        private static string SlotText(CombatDebugContext context, int slot, int charges, uint readyAtTick)
        {
            string ability = AbilityName(context, slot);
            string cooldown = Remaining(readyAtTick, context.Tick);

            return $"{ability} {charges}/{cooldown}";
        }

        /// <remarks>Имя ассета, а не номер: номера разных видов контента пересекаются.</remarks>
        private static string AbilityName(CombatDebugContext context, int slot)
        {
            AbilityDefinition definition = context.Abilities.At(slot);

            return definition == null ? NO_VALUE : definition.name;
        }

        /// <remarks>
        /// Клич и метка меняют только статы, и снаружи у них нет ни одного признака, кроме этой строки.
        /// Модификаторы выведены из статусов и пересобираются вместе с ними.
        /// </remarks>
        private static string StatsLine(CombatDebugContext context)
        {
            if (context.HasStats == false)
                return $"stats {NO_VALUE} (server-side)\nmodifiers {NO_VALUE} (server-side)";

            string dealt = Number(context.DamageDealtMultiplier, MULTIPLIER_FORMAT);
            string taken = Number(context.DamageTakenMultiplier, MULTIPLIER_FORMAT);
            bool knowsModifiers = context.StatModifierCount.HasValue;
            string modifiers = knowsModifiers ? context.StatModifierCount.Value.ToString() : NO_VALUE + " (server-side)";

            return $"stats damage dealt x{dealt} · damage taken x{taken}\nmodifiers {modifiers}";
        }

        private static string TeamLine(PlayerSimulationState state, CombatDebugContext context)
        {
            string pvp = context.IsPvPEnabled ? "on" : "off";
            string team = context.HasTeam ? $"{context.TeamId}, pvp {pvp}" : NO_VALUE;

            return $"team {team} · statuses {state.PredictedStatusCount}";
        }

        private static string NetworkLine(PlayerSimulationState state, CombatDebugContext context)
        {
            string combatMode = Remaining(state.CombatModeUntilTick, context.Tick);
            string weapon = WeaponName(state.EquippedWeaponId);

            return $"combat mode {combatMode} · weapon {weapon}\n"
                + $"ping {context.PingMilliseconds} ms · own tick {context.Tick} · id {context.NetworkId}";
        }

        private static string RejectLine(CombatDebugContext context)
        {
            bool hasRejection = context.RejectReason != CombatLagCompensationRejectReason.None;
            string reason = hasRejection ? context.RejectReason.ToString() : NO_VALUE;

            return $"lag-comp reject {reason} (server-side)";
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

        private static string YesNo(bool value)
        {
            return value ? "yes" : "no";
        }

        private static string Number(float value, string format)
        {
            return value.ToString(format, CultureInfo.InvariantCulture);
        }

        private static string VectorText(float3 value)
        {
            string x = Number(value.x, VALUE_FORMAT);
            string y = Number(value.y, VALUE_FORMAT);
            string z = Number(value.z, VALUE_FORMAT);

            return $"{x} / {y} / {z}";
        }
    }
}

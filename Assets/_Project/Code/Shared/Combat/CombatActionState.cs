namespace _Project.Code.Shared.Combat
{
    /// <summary>Стабильные идентификаторы действий симуляции.</summary>
    public enum CombatActionId : ushort
    {
        None = 0,
        Katana = 1,
        Bow = 2,
        Dodge = 3,
        Ability = 4
    }

    /// <summary>Фаза, которая сейчас владеет движением и отменами действия.</summary>
    public enum CombatActionPhase : byte
    {
        Neutral = 0,
        Windup = 1,
        Active = 2,
        Recovery = 3,
        Draw = 4,
        Hold = 5,
        Release = 6,
        Dodge = 7,
        Stagger = 8,
        Dead = 9,

        /// <summary>Финальная поза удара, которую персонаж держит после отхода.</summary>
        /// <remarks>
        /// Не косметика: пока она держится, действие ещё идёт, и продолжить связку можно только
        /// в её последних тиках (<c>ContinueWindowTicks</c>). Отсюда обязательная пауза при спаме.
        /// </remarks>
        Finish = 10
    }

    /// <summary>Набор фаз действия одним значением — например, «лук натягивают или держат».</summary>
    /// <remarks>
    /// Живёт рядом с самой фазой: маска обязана перечислять <b>все</b> значения
    /// <see cref="CombatActionPhase"/>, и в разных файлах новую фазу во второй список забудут.
    /// Совпадение стережёт тест.
    /// </remarks>
    [System.Flags]
    public enum CombatActionPhaseMask
    {
        None = 0,
        Neutral = 1 << CombatActionPhase.Neutral,
        Windup = 1 << CombatActionPhase.Windup,
        Active = 1 << CombatActionPhase.Active,
        Recovery = 1 << CombatActionPhase.Recovery,
        Draw = 1 << CombatActionPhase.Draw,
        Hold = 1 << CombatActionPhase.Hold,
        Release = 1 << CombatActionPhase.Release,
        Dodge = 1 << CombatActionPhase.Dodge,
        Stagger = 1 << CombatActionPhase.Stagger,
        Dead = 1 << CombatActionPhase.Dead,
        Finish = 1 << CombatActionPhase.Finish,

        Everything = Neutral | Windup | Active | Recovery | Draw
                     | Hold | Release | Dodge | Stagger | Dead | Finish
    }

    /// <summary>Проверки принадлежности фазы набору.</summary>
    public static class CombatActionPhases
    {
        public static bool Contains(CombatActionPhaseMask mask, CombatActionPhase phase)
        {
            return (mask & MaskOf(phase)) != CombatActionPhaseMask.None;
        }

        public static CombatActionPhaseMask MaskOf(CombatActionPhase phase)
        {
            return (CombatActionPhaseMask)(1 << (int)phase);
        }
    }
}

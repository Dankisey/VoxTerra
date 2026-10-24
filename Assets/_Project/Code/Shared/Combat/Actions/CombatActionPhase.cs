namespace _Project.Code.Shared.Combat.Actions
{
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

        Finish = 10
    }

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

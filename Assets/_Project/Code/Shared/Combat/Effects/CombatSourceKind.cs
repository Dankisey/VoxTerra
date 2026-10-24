namespace _Project.Code.Shared.Combat.Effects
{
    public enum CombatSourceKind : byte
    {
        None = 0,
        Action = 1,
        Projectile = 2,
        Ability = 3,
        Status = 4,
        Zone = 5,
        EffectSet = 6,

        Environment = 7,

        ThrownBody = 8
    }
}

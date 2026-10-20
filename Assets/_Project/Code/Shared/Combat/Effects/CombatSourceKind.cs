namespace _Project.Code.Shared.Combat.Effects
{
    /// <remarks>
    /// Номера этих видов живут в независимых пространствах и пересекаются, а на паре «вид + номер»
    /// стоит ключ, которым клиент подавляет повтор уже показанной косметики.
    /// </remarks>
    public enum CombatSourceKind : byte
    {
        None = 0,
        Action = 1,
        Projectile = 2,
        Ability = 3,
        Status = 4,
        Zone = 5,
        EffectSet = 6,

        /// <summary>Мир, а не боец: утопление; источника у такого урона нет.</summary>
        Environment = 7,

        /// <summary>Тело, которое бросило существо: <c>DefinitionId</c> — набор эффектов попадания. Не парируется.</summary>
        ThrownBody = 8
    }
}

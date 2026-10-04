using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Что именно этот стат означает для симуляции.</summary>
    /// <remarks>
    /// Вид, а не имя: по нему код находит нужный стат, не зная его номера. Стат без вида
    /// законен — это просто число, которое пока никто не читает.
    ///
    /// <b><see cref="DamageDealt"/> и <see cref="DamageTaken"/> — множители, а не запасы.</b>
    /// Первый принадлежит тому, кто бьёт, второй — тому, кого бьют, и перемножаются они оба
    /// в момент списания здоровья. База у обоих единица, и стат, которого у сущности нет,
    /// тоже считается единицей: иначе первый же моб без статов отменил бы весь урон.
    ///
    /// <see cref="SwimSpeedShare"/> — тоже множитель: доля скорости бега в воде. Без стата тело плывёт как бежит.
    /// <see cref="MaxBreath"/> — запас дыхания в тиках; без стата тело под водой не задыхается.
    /// </remarks>
    public enum CombatStatKind : byte
    {
        None,
        Health,
        Stamina,
        MoveSpeed,
        DamageDealt,
        DamageTaken,
        SwimSpeedShare,
        MaxBreath
    }

    /// <summary>Числовая характеристика, которую можно менять модификаторами.</summary>
    /// <remarks>
    /// Стат считается как <c>(база + сумма Add) * произведение Multiply</c> и пересчитывается
    /// только при смене набора модификаторов.
    /// </remarks>
    [CreateAssetMenu(fileName = "Stat", menuName = "CubePG/Combat/Stat")]
    public sealed class StatDefinition : CombatDefinition
    {
        [Tooltip("What this stat means to the simulation. None is a plain number nothing reads yet.")]
        [SerializeField] private CombatStatKind _kind;

        [Tooltip("Value before any modifier is applied.")]
        [SerializeField] private float _baseValue;

        public CombatStatKind Kind => _kind;
        public float BaseValue => _baseValue;

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        public static StatDefinition Create(ushort id, CombatStatKind kind, float baseValue)
        {
            StatDefinition definition = CreateInstance<StatDefinition>();
            definition.SetId(id);
            definition._kind = kind;
            definition._baseValue = baseValue;

            return definition;
        }
    }
}

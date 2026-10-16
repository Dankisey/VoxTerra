using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    /// <summary>Что именно этот стат означает для симуляции.</summary>
    /// <remarks>
    /// Вид, а не имя: по нему код находит нужный стат, не зная его номера. Стат без вида
    /// законен — это просто число, которое пока никто не читает.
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

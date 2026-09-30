using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Лук: боевое действие выстрела.</summary>
    /// <remarks>
    /// Связки ударов у лука нет вовсе, поэтому и списка действий здесь нет: выстрел — одно
    /// непрерывное движение. Всё, что в нём происходит, живёт в боевом действии выстрела:
    /// натяжение и замедление — в правиле заряда, отмена слабого выстрела и выпуск — в правилах
    /// отпускания, скорость и сила стрелы — в инструкции, которая её выпускает.
    /// </remarks>
    [CreateAssetMenu(fileName = "BowWeapon", menuName = "CubePG/Combat/Weapon/Bow")]
    public sealed class BowWeaponDefinition : WeaponDefinition
    {
        [Tooltip("The combat action of a shot: drawing the string, letting it go and the arrow it shoots.")]
        [SerializeField] private CombatActionDefinition _shot;

        public CombatActionDefinition Shot => _shot;

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        public static BowWeaponDefinition Create(ushort id, CombatActionDefinition shot)
        {
            BowWeaponDefinition definition = CreateInstance<BowWeaponDefinition>();
            definition.SetId(id);
            definition._shot = shot;

            return definition;
        }
    }
}

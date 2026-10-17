using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    /// <summary>Оружие существа: модель в его руке. Ударов не задаёт — чем и когда бить, решают таблица атак вида и поведение.</summary>
    /// <remarks>Номер нужен каталогу моделей оружия: по нему руке существа собирается модель, как игроку.</remarks>
    [CreateAssetMenu(fileName = "CreatureWeapon", menuName = "CubePG/Combat/Weapon/Creature")]
    public sealed class CreatureWeaponDefinition : WeaponDefinition
    {
        /// <summary>Собирает определение в памяти. Для тестов.</summary>
        public static CreatureWeaponDefinition Create(ushort id)
        {
            CreatureWeaponDefinition definition = CreateInstance<CreatureWeaponDefinition>();
            definition.SetId(id);

            return definition;
        }
    }
}

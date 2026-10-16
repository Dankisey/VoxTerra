using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    /// <summary>
    /// Вид урона. Пока это только имя, по которому урон отличается от другого урона.
    /// </summary>
    /// <remarks>
    /// Полей нет намеренно: сопротивлений и уязвимостей у существ нет, и добавлять их заранее
    /// значит гадать. Ассет нужен уже сейчас: эффект урона ссылается на вид, а не хранит номер.
    /// </remarks>
    [CreateAssetMenu(fileName = "DamageType", menuName = "CubePG/Combat/Damage Type")]
    public sealed class DamageTypeDefinition : CombatDefinition
    {
        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        public static DamageTypeDefinition Create(ushort id)
        {
            DamageTypeDefinition definition = CreateInstance<DamageTypeDefinition>();
            definition.SetId(id);

            return definition;
        }
    }
}

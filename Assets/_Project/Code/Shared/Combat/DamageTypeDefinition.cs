using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>
    /// Вид урона. Пока это только имя, по которому урон отличается от другого урона.
    /// </summary>
    /// <remarks>
    /// Полей нет намеренно: сопротивления и уязвимости появятся вместе с мобами, и добавлять
    /// их заранее значит гадать. Ассет при этом заведён сразу, потому что эффект урона обязан
    /// ссылаться на вид, а не хранить его номер.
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

using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    /// <summary>
    /// Общий предок боевых определений: всё, у чего есть стабильный номер, — отдельный ассет.
    /// </summary>
    /// <remarks>
    /// Номер выставляется при авторинге и дальше не меняется: по нему клиент находит то же
    /// определение, что и сервер.
    /// </remarks>
    public abstract class CombatDefinition : ScriptableObject
    {
        private const ushort NO_ID = 0;

        [Tooltip("Stable number this definition is known by on the wire. Set once when the asset is created and never changed.")]
        [SaintsField.ReadOnly] [SerializeField] private ushort _id;

        public ushort Id => _id;

        /// <summary>Номер ссылки. Пустая ссылка даёт ноль, и это законное значение.</summary>
        /// <remarks>Ноль означает «ничего не указано» во всех пространствах номеров сразу.</remarks>
        public static ushort IdOf(CombatDefinition definition)
        {
            return definition == null ? NO_ID : definition.Id;
        }

        /// <summary>Задаёт номер. Только для авторинга ассетов и для тестов.</summary>
        protected void SetId(ushort id)
        {
            _id = id;
        }
    }
}

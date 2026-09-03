using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>
    /// Имя движения, на которое отображение подбирает позу, клип, эффект и звук.
    /// </summary>
    /// <remarks>
    /// Здесь только номер, и это сознательно: сама поза живёт в клиентском
    /// <c>CombatAnimationCatalog</c>, а симуляция не имеет права о ней знать — иначе
    /// выделенный сервер потянул бы за собой меши и клипы.
    ///
    /// Ассет существует ради ссылок: удар, способность и снаряд указывают на него полем,
    /// а не числом. Номер внутри нужен сети, где ссылок на ассеты не бывает.
    /// </remarks>
    [CreateAssetMenu(fileName = "Animation", menuName = "CubePG/Combat/Animation")]
    public sealed class CombatAnimationDefinition : CombatDefinition
    {
        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        public static CombatAnimationDefinition Create(ushort id)
        {
            CombatAnimationDefinition definition = CreateInstance<CombatAnimationDefinition>();
            definition.SetId(id);

            return definition;
        }
    }
}

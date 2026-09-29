using System.Collections.Generic;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Именованный набор эффектов, на который ссылаются другие определения.</summary>
    /// <remarks>
    /// Нужен там, где эффекты срабатывают позже и не там, где их задали: состояние на сущности
    /// хранит только номер набора, как номер статуса, и по нему находит эффекты в каталоге.
    /// Первый пользователь — ответ парирования: окно помнит номер ответа, кто бы его ни открыл.
    /// </remarks>
    [CreateAssetMenu(fileName = "EffectSet", menuName = "CubePG/Combat/Effect Set")]
    public sealed class EffectSetDefinition : CombatDefinition
    {
        [Tooltip("Effects applied together whenever something uses this set.")]
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _effects = new List<CombatEffectData>();

        public IReadOnlyList<CombatEffectData> Effects => _effects;

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        public static EffectSetDefinition Create(ushort id, params CombatEffectData[] effects)
        {
            EffectSetDefinition definition = CreateInstance<EffectSetDefinition>();
            definition.SetId(id);
            definition._effects = new List<CombatEffectData>(effects);

            return definition;
        }
    }
}

using System.Collections.Generic;
using _Project.Code.Shared.Combat.Effects;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    [CreateAssetMenu(fileName = "EffectSet", menuName = "VoxTerra/Combat/Effect Set")]
    public sealed class EffectSetDefinition : CombatDefinition
    {
        [Tooltip("Effects applied together whenever something uses this set.")]
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _effects = new List<CombatEffectData>();

        public IReadOnlyList<CombatEffectData> Effects => _effects;

        public sealed class EffectSetDefinitionCreator
        {
            public EffectSetDefinition Create(ushort id, params CombatEffectData[] effects)
        {
            EffectSetDefinition definition = ScriptableObject.CreateInstance<EffectSetDefinition>();
            definition.SetId(id);
            definition._effects = new List<CombatEffectData>(effects);

            return definition;
        }
    }
}
}

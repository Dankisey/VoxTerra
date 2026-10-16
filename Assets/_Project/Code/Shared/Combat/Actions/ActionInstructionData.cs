using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Actions
{
    /// <summary>Одна инструкция боевой дорожки действия: когда сработать, кого взять и что с ними сделать.</summary>
    /// <remarks>
    /// Выбор целей живёт в инструкции, а не в действии: у одного действия бывает несколько
    /// срабатываний с разными целями — удар по площади и толчок самого себя, например.
    /// </remarks>
    [Serializable]
    public sealed class ActionInstructionData
    {
        [Tooltip("When the instruction fires.")]
        [SerializeReference, ReferencePicker] private ActionTriggerData _trigger;

        [Tooltip("How the instruction picks what it affects when it fires.")]
        [SerializeReference, ReferencePicker] private CombatTargetingData _targeting;

        [Tooltip("What the instruction does to everything it picked, in order.")]
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _effects = new List<CombatEffectData>();

        public ActionInstructionData()
        {
        }

        public ActionInstructionData(ActionTriggerData trigger, CombatTargetingData targeting, params CombatEffectData[] effects)
        {
            _trigger = trigger;
            _targeting = targeting;
            _effects = new List<CombatEffectData>(effects ?? Array.Empty<CombatEffectData>());
        }

        public ActionTriggerData Trigger => _trigger;
        public CombatTargetingData Targeting => _targeting;
        public IReadOnlyList<CombatEffectData> Effects => _effects;
    }
}

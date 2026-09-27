using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Пара «слот — кость в иерархии»: чем заполнен слот у этого вида существа.
    /// </summary>
    /// <remarks>
    /// <see cref="CreatureBone"/> — общий словарь на все виды, а имена костей у каждой арматуры
    /// свои. Совпадение имени слота с именем кости у гуманоида — случайность, а не правило.
    /// </remarks>
    [Serializable]
    public sealed class CreatureRigSlot
    {
        [Tooltip("Slot this bone fills.")]
        [SerializeField] private CreatureBone _slot;

        [Tooltip("Name of the bone object inside the rig hierarchy.")]
        [SerializeField] private string _boneName;

        public CreatureRigSlot()
        {
        }

        public CreatureRigSlot(CreatureBone slot, string boneName)
        {
            _slot = slot;
            _boneName = boneName;
        }

        public CreatureBone Slot => _slot;

        /// <summary>Имя объекта кости в иерархии арматуры, как его видно в префабе.</summary>
        public string BoneName => _boneName;
    }
}

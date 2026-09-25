using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Пара «слот — кость в иерархии»: чем именно заполнен слот у этого вида существа.
    /// </summary>
    /// <remarks>
    /// Имя кости здесь — это имя объекта внутри арматуры, ровно как его видно в иерархии
    /// префаба. Вью ищет по нему трансформ один раз при сборке и дальше держит таблицу
    /// по номеру слота, поэтому обхода иерархии в кадре нет.
    ///
    /// Пара нужна затем, что <see cref="CreatureBone"/> — общий словарь на все виды,
    /// а имена костей у каждой арматуры свои. Совпадение имени слота с именем кости
    /// у гуманоида — совпадение, а не правило, и опираться на него нельзя.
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

        /// <summary>Имя объекта кости в иерархии арматуры.</summary>
        public string BoneName => _boneName;
    }
}

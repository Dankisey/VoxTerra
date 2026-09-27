using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Часть тела в каталоге: чем её рисовать, к какой кости вешать и как сдвинуть.
    /// </summary>
    /// <remarks>
    /// Смещение и поворот заданы в осях персонажа, а не кости: «сдвинуть кисть на 6 см наружу»
    /// так читается, а в осях предплечья — нет. В оси кости их переводит сборщик по позе покоя.
    ///
    /// Номер удалённой части не переиспользуется: старый сейв или клиент пришлёт его и получит
    /// не то, что ожидал. Ноль зарезервирован под «части нет».
    /// </remarks>
    [Serializable]
    public sealed class CharacterPart
    {
        [Tooltip("Stable number this part is known by on the wire. Set once and never changed.")]
        [SerializeField] private byte _id;

        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Which slot of the body this part fills.")]
        [SerializeField] private CharacterSlot _slot;

        [Tooltip("Bone the part is attached to.")]
        [SerializeField] private CreatureBone _bone = CreatureBone.Hips;

        [Tooltip("Offset from the bone, in meters.")]
        [SerializeField] private Vector3 _offset;

        [Tooltip("Rotation relative to the bone, in degrees.")]
        [SerializeField] private Vector3 _rotation;

        [Tooltip("Mesh drawn for this part. Its colour comes from the vertex colour.")]
        [SerializeField] private Mesh _mesh;

        public CharacterPart()
        {
        }

        public CharacterPart(
            byte id,
            string name,
            CharacterSlot slot,
            CreatureBone bone,
            Vector3 offset,
            Vector3 rotation,
            Mesh mesh
        )
        {
            _id = id;
            _name = name;
            _slot = slot;
            _bone = bone;
            _offset = offset;
            _rotation = rotation;
            _mesh = mesh;
        }

        public byte Id => _id;

        public string Name => _name;

        public CharacterSlot Slot => _slot;

        /// <remarks>У торса не используется — он тянется по отрезку.</remarks>
        public CreatureBone Bone => _bone;

        /// <summary>Смещение от кости в осях персонажа, метры.</summary>
        public Vector3 Offset => _offset;

        /// <summary>Поворот относительно позы покоя в осях персонажа, градусы.</summary>
        public Vector3 Rotation => _rotation;

        public Mesh Mesh => _mesh;
    }
}

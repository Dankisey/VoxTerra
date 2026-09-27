using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Конечность существа: цепочка костей от основания к концу и её роль в походке.
    /// </summary>
    /// <remarks>
    /// Первая кость — сустав, от которого конечность достаёт и от которого считается предел
    /// вылета: у ноги бедро, у руки плечо. Поэтому ключица в цепочку руки не входит — кисть
    /// качается вокруг плеча. Порядок цепочки держит валидатор, а не имена костей.
    ///
    /// Фазы у конечности нет сознательно: её задаёт походка вида (<c>GaitSet</c>), а у одного
    /// существа походок несколько. Прежнее поле фазы шагатель не читал — убрано 2026-09-26.
    /// </remarks>
    [Serializable]
    public sealed class CreatureLimb
    {
        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Leg walks and looks for ground, arm swings, wing flaps and never touches ground.")]
        [SerializeField] private CreatureLimbKind _kind;

        [Tooltip("Side of the body this limb grows from.")]
        [SerializeField] private CreatureBodySide _side;

        [Tooltip("Bones from the body outwards. The last one is the foot, the hand or the wing tip.")]
        [SerializeField] private CreatureBone[] _bones = Array.Empty<CreatureBone>();

        public CreatureLimb()
        {
        }

        public CreatureLimb(string name, CreatureLimbKind kind, CreatureBodySide side, CreatureBone[] bones)
        {
            _name = name;
            _kind = kind;
            _side = side;
            _bones = bones;
        }

        public string Name => _name;

        public CreatureLimbKind Kind => _kind;

        public CreatureBodySide Side => _side;

        /// <summary>Кости от основания к концу.</summary>
        public CreatureBone[] Bones => _bones;

        /// <summary>Стопа, кисть или кончик крыла.</summary>
        public CreatureBone Tip => HasBones ? _bones[_bones.Length - 1] : CreatureBone.None;

        /// <summary>Кость, которой конечность крепится к корпусу.</summary>
        public CreatureBone Root => HasBones ? _bones[0] : CreatureBone.None;

        private bool HasBones => _bones != null && _bones.Length > 0;
    }
}

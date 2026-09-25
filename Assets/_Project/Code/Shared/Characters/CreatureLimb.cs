using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Одна конечность существа: цепочка костей от основания к концу и её роль в походке.
    /// </summary>
    /// <remarks>
    /// Плоского списка костей шагателю мало. Ему надо знать, <b>сколько у существа ног,
    /// из скольких сегментов каждая и где у неё конец</b> — та кость, которую он ставит
    /// в найденную точку опоры. Всё это и есть конечность.
    ///
    /// Цепочка упорядочена от основания к концу: первая кость растёт из корпуса, последняя —
    /// стопа, кисть или кончик крыла. Порядок держит валидатор, а не соглашение об именах:
    /// у четвероногого имена костей свои, и вывести порядок из них нельзя.
    ///
    /// <b>Первая кость цепочки — это сустав, от которого конечность достаёт.</b> У ноги
    /// им оказывается бедро, у руки — плечевой сустав, и предел вылета конечности считается
    /// именно от него. Поэтому ключица в цепочку руки не входит, хотя анатомически к ней
    /// и относится: маятник кисти качается вокруг плеча, а не вокруг ключицы.
    ///
    /// <b>Фаза — это доля периода, а не секунды.</b> У двуногого левая нога идёт с нулём,
    /// правая с половиной; у четвероногого в шаге — четверти. Доля не зависит ни от скорости,
    /// ни от частоты тика, поэтому одно и то же число описывает походку на любой скорости.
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

        [Tooltip("Where in the gait cycle this limb starts, as a share of the period from 0 to 1.")]
        [Range(0f, 1f)]
        [SerializeField] private float _phase;

        [Tooltip("Bones from the body outwards. The last one is the foot, the hand or the wing tip.")]
        [SerializeField] private CreatureBone[] _bones = Array.Empty<CreatureBone>();

        public CreatureLimb()
        {
        }

        public CreatureLimb(string name, CreatureLimbKind kind, CreatureBodySide side, float phase, CreatureBone[] bones)
        {
            _name = name;
            _kind = kind;
            _side = side;
            _phase = phase;
            _bones = bones;
        }

        /// <summary>Имя для инспектора и сообщений об ошибках. На игру не влияет.</summary>
        public string Name => _name;

        public CreatureLimbKind Kind => _kind;

        public CreatureBodySide Side => _side;

        /// <summary>Сдвиг конечности по циклу походки, доля периода от нуля до единицы.</summary>
        public float Phase => _phase;

        /// <summary>Кости от основания к концу.</summary>
        public CreatureBone[] Bones => _bones;

        /// <summary>Кость на конце конечности: стопа, кисть или кончик крыла.</summary>
        public CreatureBone Tip => _bones == null || _bones.Length == 0 ? CreatureBone.None : _bones[_bones.Length - 1];

        /// <summary>Кость, которой конечность крепится к корпусу.</summary>
        public CreatureBone Root => _bones == null || _bones.Length == 0 ? CreatureBone.None : _bones[0];
    }
}

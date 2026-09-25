using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Арматура вида существа, описанная данными: какие кости в каких слотах и какие
    /// у существа конечности.
    /// </summary>
    /// <remarks>
    /// Раньше раскладку костей держал гуманоидный аватар Unity, и спрашивали её
    /// у <c>Animator</c>. Аватар бывает только у двуногих, поэтому для четвероногого
    /// весь путь отображения не работал вовсе — описание заменило его целиком,
    /// см. «Тела существ» в <c>.claude/decisions.md</c>.
    ///
    /// <b>Форма выбрана ассетом, а не метками на костях в префабе.</b> Метку в префабе
    /// не проверить edit-mode тестом, а соглашение об именах костей некуда положить числа
    /// вроде фазы конечности. Ассет проверяется валидатором до запуска игры.
    ///
    /// Списка костей корпуса отдельным полем нет: корпус — это те слоты, которые не вошли
    /// ни в одну конечность. Второй список означал бы, что одну и ту же кость можно
    /// объявить дважды и разойтись.
    /// </remarks>
    [CreateAssetMenu(fileName = "CreatureRig", menuName = "CubePG/Creature Rig")]
    public sealed class CreatureRigDefinition : ScriptableObject
    {
        [Tooltip("Stable number this rig is known by. Set once and never changed.")]
        [SerializeField] private byte _id;

        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _rigName;

        [Tooltip("Bone every other bone hangs from. Secondary motion moves this one.")]
        [SerializeField] private CreatureBone _rootBone = CreatureBone.Hips;

        [Tooltip("Every bone of this rig and the name it has inside the hierarchy.")]
        [SerializeField] private List<CreatureRigSlot> _slots = new List<CreatureRigSlot>();

        [Tooltip("Legs, arms and wings of this creature.")]
        [SerializeField] private List<CreatureLimb> _limbs = new List<CreatureLimb>();

        /// <summary>Номер арматуры. Ноль зарезервирован под «арматуры нет».</summary>
        public byte Id => _id;

        /// <summary>Имя для инспектора и сообщений об ошибках. На игру не влияет.</summary>
        public string RigName => _rigName;

        /// <summary>Кость, от которой растёт вся иерархия. Её же двигает вторичное движение.</summary>
        public CreatureBone RootBone => _rootBone;

        public IReadOnlyList<CreatureRigSlot> Slots => _slots;

        public IReadOnlyList<CreatureLimb> Limbs => _limbs;

        /// <summary>Имя кости, стоящей в слоте. Ложь означает, что у этого вида слота нет.</summary>
        public bool TryGetBoneName(CreatureBone slot, out string boneName)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Slot != slot)
                    continue;

                boneName = _slots[i].BoneName;

                return true;
            }

            boneName = null;

            return false;
        }

        /// <summary>Есть ли у этого вида такой слот.</summary>
        public bool HasSlot(CreatureBone slot)
        {
            return TryGetBoneName(slot, out string _);
        }
    }
}

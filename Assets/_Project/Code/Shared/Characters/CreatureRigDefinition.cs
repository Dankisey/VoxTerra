using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Арматура вида существа, описанная данными: какие кости в каких слотах и какие
    /// у существа конечности.
    /// </summary>
    /// <remarks>
    /// Своя арматура, а не гуманоидный аватар Unity: тот бывает только у двуногих («Тела существ»
    /// в <c>.claude/decisions.md</c>). Ассет, а не метки на костях префаба, — его проверяет
    /// валидатор edit-mode тестом.
    ///
    /// Отдельного списка костей корпуса нет: корпус — это слоты вне конечностей. Второй список
    /// позволил бы объявить одну кость дважды и разойтись.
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

        /// <summary>Ноль зарезервирован под «арматуры нет».</summary>
        public byte Id => _id;

        public string RigName => _rigName;

        /// <summary>Кость, от которой растёт вся иерархия. Её же двигает вторичное движение.</summary>
        public CreatureBone RootBone => _rootBone;

        public IReadOnlyList<CreatureRigSlot> Slots => _slots;

        public IReadOnlyList<CreatureLimb> Limbs => _limbs;

        /// <returns><c>false</c>, если у этого вида такого слота нет.</returns>
        public bool TryGetBoneName(CreatureBone slot, out string boneName)
        {
            for (int index = 0; index < _slots.Count; index++)
            {
                if (_slots[index].Slot != slot)
                    continue;

                boneName = _slots[index].BoneName;

                return true;
            }

            boneName = null;

            return false;
        }

        public bool HasSlot(CreatureBone slot)
        {
            return TryGetBoneName(slot, out string _);
        }

        /// <summary>Задаёт описание целиком. Только для авторинга: командой меню и тестами.</summary>
        public void ApplyForAuthoring(
            byte id,
            string rigName,
            CreatureBone rootBone,
            IEnumerable<CreatureRigSlot> slots,
            IEnumerable<CreatureLimb> limbs
        )
        {
            _id = id;
            _rigName = rigName;
            _rootBone = rootBone;
            _slots = new List<CreatureRigSlot>(slots);
            _limbs = new List<CreatureLimb>(limbs);
        }
    }
}

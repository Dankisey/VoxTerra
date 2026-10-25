using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    [CreateAssetMenu(fileName = "CreatureRig", menuName = "VoxTerra/Creature Rig")]
    public sealed class CreatureRigDefinition : ScriptableObject
    {
        internal const string ID_FIELD = nameof(_id);
        internal const string RIG_NAME_FIELD = nameof(_rigName);
        internal const string ROOT_BONE_FIELD = nameof(_rootBone);
        internal const string SLOTS_FIELD = nameof(_slots);
        internal const string LIMBS_FIELD = nameof(_limbs);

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

        public byte Id => _id;

        public string RigName => _rigName;

        public CreatureBone RootBone => _rootBone;

        public IReadOnlyList<CreatureRigSlot> Slots => _slots;

        public IReadOnlyList<CreatureLimb> Limbs => _limbs;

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

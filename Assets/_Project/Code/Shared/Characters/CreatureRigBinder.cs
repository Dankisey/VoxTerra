using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    public sealed class CreatureRigBinder
    {
        public readonly int SlotCount;

        public CreatureRigBinder()
        {
            SlotCount = CountSlots();
        }

        public Transform[] Bind(Transform root, CreatureRigDefinition rig)
        {
            Transform[] bones = new Transform[SlotCount];

            if (root == null || rig == null)
                return bones;

            Dictionary<string, Transform> hierarchyByName = CollectByFirstName(root);

            for (int index = 0; index < rig.Slots.Count; index++)
            {
                CreatureRigSlot slot = rig.Slots[index];
                int tableIndex = (int)slot.Slot;
                bool isInTable = tableIndex >= 0 && tableIndex < bones.Length;

                if (isInTable == false)
                    continue;

                if (hierarchyByName.TryGetValue(slot.BoneName, out Transform bone))
                    bones[tableIndex] = bone;
            }

            return bones;
        }

        public Transform BoneOf(Transform[] bones, CreatureBone bone)
        {
            int tableIndex = (int)bone;
            bool isInTable = bones != null && tableIndex >= 0 && tableIndex < bones.Length;

            if (isInTable == false)
                return null;

            return bones[tableIndex];
        }

        private Dictionary<string, Transform> CollectByFirstName(Transform root)
        {
            Transform[] hierarchy = root.GetComponentsInChildren<Transform>(true);
            Dictionary<string, Transform> byName = new Dictionary<string, Transform>(hierarchy.Length);

            for (int index = 0; index < hierarchy.Length; index++)
            {
                Transform node = hierarchy[index];

                if (byName.ContainsKey(node.name) == false)
                    byName.Add(node.name, node);
            }

            return byName;
        }

        private int CountSlots()
        {
            int maxSlot = 0;

            foreach (CreatureBone bone in Enum.GetValues(typeof(CreatureBone)))
                maxSlot = Mathf.Max(maxSlot, (int)bone);

            return maxSlot + 1;
        }
    }
}

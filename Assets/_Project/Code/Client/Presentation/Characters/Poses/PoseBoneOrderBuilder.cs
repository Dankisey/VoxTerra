using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Строит порядок связанных костей по настоящим родителям, сохраняя предпочтения владельца позы.</summary>
    /// <remarks>Расчёт структуры арматуры без собственного состояния; вызывается только при привязке.</remarks>
    internal static class PoseBoneOrderBuilder
    {
        private static readonly CreatureBone[] _humanBodyBones =
        {
            CreatureBone.Hips,
            CreatureBone.Spine,
            CreatureBone.Chest,
            CreatureBone.UpperChest,
            CreatureBone.Neck,
            CreatureBone.Head,
            CreatureBone.LeftShoulder,
            CreatureBone.LeftUpperArm,
            CreatureBone.LeftLowerArm,
            CreatureBone.RightShoulder,
            CreatureBone.RightUpperArm,
            CreatureBone.RightLowerArm
        };

        private static readonly CreatureBone[] _humanLegBones =
        {
            CreatureBone.LeftUpperLeg,
            CreatureBone.LeftLowerLeg,
            CreatureBone.LeftFoot,
            CreatureBone.RightUpperLeg,
            CreatureBone.RightLowerLeg,
            CreatureBone.RightFoot
        };

        public static CreatureBone[] Build(CreatureRigView rig, CreatureBone firstHand)
        {
            bool isMissingRig = rig == null || rig.Definition == null;

            if (isMissingRig)
                return Array.Empty<CreatureBone>();

            List<CreatureBone> priority = new List<CreatureBone>(rig.Definition.Slots.Count);
            bool hasFirstHand = firstHand == CreatureBone.LeftHand || firstHand == CreatureBone.RightHand;

            if (hasFirstHand)
            {
                AddBoundBones(priority, rig, _humanBodyBones);
                AddBoundBone(priority, rig, firstHand);
                AddBoundBone(priority, rig, PoseComposer.OppositeHandOf(firstHand));
                AddBoundBones(priority, rig, _humanLegBones);
            }

            for (int index = 0; index < rig.Definition.Slots.Count; index++)
                AddBoundBone(priority, rig, rig.Definition.Slots[index].Slot);

            CreatureBone[] ordered = new CreatureBone[priority.Count];
            bool[] isPlaced = new bool[priority.Count];

            for (int next = 0; next < ordered.Length; next++)
            {
                int index = FirstReadyBone(priority, isPlaced, rig);

                if (index < 0)
                    throw new InvalidOperationException("Bound bones have no parent-first order.");

                ordered[next] = priority[index];
                isPlaced[index] = true;
            }

            return ordered;
        }

        private static void AddBoundBones(List<CreatureBone> priority, CreatureRigView rig, IReadOnlyList<CreatureBone> bones)
        {
            for (int index = 0; index < bones.Count; index++)
                AddBoundBone(priority, rig, bones[index]);
        }

        private static void AddBoundBone(List<CreatureBone> priority, CreatureRigView rig, CreatureBone bone)
        {
            bool isManaged = bone != CreatureBone.None && bone != CreatureBone.WeaponSocket;
            bool isBound = isManaged && rig.BoneOf(bone) != null;

            if (isBound && priority.Contains(bone) == false)
                priority.Add(bone);
        }

        private static int FirstReadyBone(IReadOnlyList<CreatureBone> priority, bool[] isPlaced, CreatureRigView rig)
        {
            for (int index = 0; index < priority.Count; index++)
            {
                if (isPlaced[index])
                    continue;

                Transform bone = rig.BoneOf(priority[index]);

                if (HasUnplacedParent(bone.parent, priority, isPlaced, rig) == false)
                    return index;
            }

            return -1;
        }

        private static bool HasUnplacedParent(Transform parent, IReadOnlyList<CreatureBone> priority, bool[] isPlaced, CreatureRigView rig)
        {
            while (parent != null)
            {
                for (int index = 0; index < priority.Count; index++)
                {
                    bool isWaiting = isPlaced[index] == false && rig.BoneOf(priority[index]) == parent;

                    if (isWaiting)
                        return true;
                }

                parent = parent.parent;
            }

            return false;
        }
    }
}

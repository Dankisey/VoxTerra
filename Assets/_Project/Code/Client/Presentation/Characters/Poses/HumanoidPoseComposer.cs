using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Собирает позу гуманоида заново каждый кадр: от позы покоя, кость за костью, слои по приоритету.</summary>
    /// <remarks>
    /// Кость ставится сразу, поэтому слой следующей кости читает уже поставленных родителей, и своей кинематики не нужно.
    /// Слои спрашиваются сверху вниз до цели полного веса, а смешиваются снизу вверх — та же цепочка, что даёт наложение
    /// с весом поверх уже стоящего.
    /// </remarks>
    public sealed class HumanoidPoseComposer
    {
        private const int MAX_LAYERS = 16;

        /// <summary>От корня к концам. Кисти — отдельно: первой ставится та, что держит оружие.</summary>
        private static readonly CreatureBone[] _bodyBones =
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

        private static readonly CreatureBone[] _legBones =
        {
            CreatureBone.LeftUpperLeg,
            CreatureBone.LeftLowerLeg,
            CreatureBone.LeftFoot,
            CreatureBone.RightUpperLeg,
            CreatureBone.RightLowerLeg,
            CreatureBone.RightFoot
        };

        private readonly BoneTarget[] _targets = new BoneTarget[MAX_LAYERS];

        /// <param name="layers">Снизу вверх по приоритету.</param>
        /// <param name="firstHand">Кисть с оружием: вторая берёт хват с уже поставленного оружия.</param>
        public void Compose(IReadOnlyList<IHumanoidPoseLayer> layers, in HumanoidPoseFrame frame, CreatureBone firstHand)
        {
            for (int index = 0; index < layers.Count; index++)
            {
                if (layers[index] is not IHumanoidPoseBeneathLayer reader || reader.IsShown == false)
                    continue;

                ComposeLayersBelow(index, layers, frame, firstHand);
                reader.ReadPoseBeneath(frame);
            }

            ComposeLayersBelow(layers.Count, layers, frame, firstHand);
        }

        public static CreatureBone OppositeHandOf(CreatureBone hand)
        {
            return hand == CreatureBone.LeftHand ? CreatureBone.RightHand : CreatureBone.LeftHand;
        }

        private static void Apply(Transform bone, in BoneTarget target)
        {
            if (target.IsAddition)
            {
                bone.rotation = target.IsInBoneAxes ? bone.rotation * target.Rotation : target.Rotation * bone.rotation;

                return;
            }

            if (target.HasPosition && target.HasRotation)
            {
                BoneBlender.MoveTowards(bone, target.Position, target.Rotation, target.Weight);

                return;
            }

            if (target.HasRotation)
            {
                BoneBlender.TurnTowards(bone, target.Rotation, target.Weight);

                return;
            }

            bone.position = target.Weight >= BoneTarget.FULL_WEIGHT
                ? target.Position
                : Vector3.Lerp(bone.position, target.Position, target.Weight);
        }

        /// <param name="layerCount">Сколько нижних слоёв участвует.</param>
        private void ComposeLayersBelow(int layerCount, IReadOnlyList<IHumanoidPoseLayer> layers, in HumanoidPoseFrame frame, CreatureBone firstHand)
        {
            foreach (CreatureBone bone in _bodyBones)
                ComposeBone(bone, layerCount, layers, frame);

            ComposeBone(firstHand, layerCount, layers, frame);
            ComposeBone(OppositeHandOf(firstHand), layerCount, layers, frame);

            foreach (CreatureBone bone in _legBones)
                ComposeBone(bone, layerCount, layers, frame);
        }

        private void ComposeBone(CreatureBone bone, int layerCount, IReadOnlyList<IHumanoidPoseLayer> layers, in HumanoidPoseFrame frame)
        {
            Transform boneTransform = frame.Rig.BoneOf(bone);

            if (boneTransform == null)
                return;

            int count = CollectTargets(bone, layerCount, layers, frame);
            frame.Rig.PlaceAtLocalRest(bone);

            for (int index = count - 1; index >= 0; index--)
                Apply(boneTransform, _targets[index]);
        }

        /// <returns>Сколько целей собрано; первая — от верхнего слоя.</returns>
        private int CollectTargets(CreatureBone bone, int layerCount, IReadOnlyList<IHumanoidPoseLayer> layers, in HumanoidPoseFrame frame)
        {
            int count = 0;
            bool needsPosition = true;
            bool needsRotation = true;

            for (int index = layerCount - 1; index >= 0; index--)
            {
                bool isCovered = needsPosition == false && needsRotation == false;

                if (isCovered)
                    break;

                if (layers[index].TryGetTarget(bone, frame, out BoneTarget target) == false)
                    continue;

                _targets[count++] = target;
                needsPosition &= target.CoversPosition == false;
                needsRotation &= target.CoversRotation == false;
            }

            return count;
        }
    }
}

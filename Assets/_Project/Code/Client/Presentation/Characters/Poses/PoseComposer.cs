using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class PoseComposer
    {
        private const int MAX_LAYERS = 16;

        private readonly BoneTarget[] _targets;
        private readonly BoneBlender _boneBlender;

        public PoseComposer(BoneBlender boneBlenderDependency)
        {
            _boneBlender = boneBlenderDependency;
            _targets = new BoneTarget[MAX_LAYERS];
        }

        public void Compose(IReadOnlyList<IPoseLayer> layers, in PoseFrame frame, CreatureBone firstHand)
        {
            Compose(layers, frame, frame.Rig.PoseBoneOrderFor(firstHand));
        }

        public void Compose(IReadOnlyList<IPoseLayer> layers, in PoseFrame frame, IReadOnlyList<CreatureBone> boneOrder = null)
        {
            if (layers.Count > MAX_LAYERS)
                throw new ArgumentException("Pose layer count is outside the composer buffer.", nameof(layers));

            IReadOnlyList<CreatureBone> order = boneOrder ?? frame.Rig.PoseBoneOrder;

            for (int index = 0; index < layers.Count; index++)
            {
                if (layers[index] is not IPoseBeneathLayer reader || reader.IsShown == false)
                    continue;

                ComposeLayersBelow(index, layers, frame, order);
                reader.ReadPoseBeneath(frame);
            }

            ComposeLayersBelow(layers.Count, layers, frame, order);
        }

        public void ComposeSingleBone(CreatureBone bone, IReadOnlyList<IPoseLayer> layers, in PoseFrame frame)
        {
            if (layers.Count > MAX_LAYERS)
                throw new ArgumentException("Pose layer count is outside the composer buffer.", nameof(layers));

            ComposeBone(bone, layers.Count, layers, frame);
        }

        private void Apply(Transform bone, in BoneTarget target)
        {
            if (target.IsInParentAxes)
            {
                ApplyInParent(bone, target);

                return;
            }

            if (target.IsAddition)
            {
                bone.rotation = target.IsInBoneAxes ? bone.rotation * target.Rotation : target.Rotation * bone.rotation;

                return;
            }

            if (target.HasPosition && target.HasRotation)
            {
                _boneBlender.MoveTowards(bone, target.Position, target.Rotation, target.Weight);

                return;
            }

            if (target.HasRotation)
            {
                _boneBlender.TurnTowards(bone, target.Rotation, target.Weight);

                return;
            }

            bone.position = target.Weight >= BoneTarget.FULL_WEIGHT
                ? target.Position
                : Vector3.Lerp(bone.position, target.Position, target.Weight);
        }

        private void ComposeLayersBelow(int layerCount, IReadOnlyList<IPoseLayer> layers, in PoseFrame frame, IReadOnlyList<CreatureBone> boneOrder)
        {
            for (int index = 0; index < boneOrder.Count; index++)
                ComposeBone(boneOrder[index], layerCount, layers, frame);
        }

        private void ApplyInParent(Transform bone, in BoneTarget target)
        {
            if (target.IsAddition)
            {
                if (target.HasPosition)
                    bone.localPosition += target.Position;

                if (target.HasRotation)
                    bone.localRotation *= target.Rotation;

                return;
            }

            if (target.HasPosition)
            {
                bone.localPosition = target.Weight >= BoneTarget.FULL_WEIGHT
                    ? target.Position
                    : Vector3.Lerp(bone.localPosition, target.Position, target.Weight);
            }

            if (target.HasRotation)
            {
                bone.localRotation = target.Weight >= BoneTarget.FULL_WEIGHT
                    ? target.Rotation
                    : Quaternion.Slerp(bone.localRotation, target.Rotation, target.Weight);
            }
        }

        private void ComposeBone(CreatureBone bone, int layerCount, IReadOnlyList<IPoseLayer> layers, in PoseFrame frame)
        {
            Transform boneTransform = frame.Rig.BoneOf(bone);

            if (boneTransform == null)
                return;

            int count = CollectTargets(bone, layerCount, layers, frame);
            frame.Rig.PlaceAtLocalRest(bone);

            for (int index = count - 1; index >= 0; index--)
                Apply(boneTransform, _targets[index]);
        }

        private int CollectTargets(CreatureBone bone, int layerCount, IReadOnlyList<IPoseLayer> layers, in PoseFrame frame)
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

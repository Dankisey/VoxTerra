using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class OverlayPoseLayer : IPoseBeneathLayer
    {
        private readonly IOverlayPose _pose;
        private readonly IReadOnlyList<CreatureBone> _bones;
        private readonly Vector3[] _positions;
        private readonly Quaternion[] _rotations;
        private readonly bool[] _hasBones;
        private bool _usesParentAxes;

        public OverlayPoseLayer(PoseLayerKind kind, IOverlayPose pose)
        {
            Kind = kind;
            _pose = pose;
            _bones = pose.PlacedBones;
            _positions = new Vector3[_bones.Count];
            _rotations = new Quaternion[_bones.Count];
            _hasBones = new bool[_bones.Count];
        }

        public PoseLayerKind Kind { get; }

        public bool IsShown => _pose.IsShown;

        public OverlayPoseLayer WithParentAxes()
        {
            _usesParentAxes = true;

            return this;
        }

        public void ReadPoseBeneath(in PoseFrame frame)
        {
            CreatureRigView rig = frame.Rig;
            _pose.PlaceOver(frame);

            for (int index = 0; index < _bones.Count; index++)
            {
                Transform bone = rig.BoneOf(_bones[index]);
                bool isPosed = _pose is not IPartialOverlayPose partial || partial.IsPosed(_bones[index]);
                _hasBones[index] = bone != null && isPosed;

                if (_hasBones[index] == false)
                    continue;

                _positions[index] = _usesParentAxes ? bone.localPosition : bone.position;
                _rotations[index] = _usesParentAxes ? bone.localRotation : bone.rotation;
            }
        }

        // Captured targets already include the overlay weight; do not blend it twice.
        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (IsShown == false)
                return false;

            for (int index = 0; index < _bones.Count; index++)
            {
                bool isPlaced = _bones[index] == bone && _hasBones[index];

                if (isPlaced == false)
                    continue;

                target = _usesParentAxes
                    ? new BoneTarget(_positions[index], true, _rotations[index], true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true)
                    : new BoneTarget(_positions[index], true, _rotations[index], true, BoneTarget.FULL_WEIGHT, false);

                return true;
            }

            return false;
        }
    }
}

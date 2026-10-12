using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Слой сборщика для позы поверх собранной: ставит её на позу под слоем и отдаёт итог своих костей.</summary>
    public sealed class OverlayPoseLayer : IHumanoidPoseBeneathLayer
    {
        private readonly IOverlayPose _pose;
        private readonly IReadOnlyList<CreatureBone> _bones;
        private readonly Vector3[] _positions;
        private readonly Quaternion[] _rotations;
        private readonly bool[] _hasBones;

        public OverlayPoseLayer(HumanoidPoseLayerKind kind, IOverlayPose pose)
        {
            Kind = kind;
            _pose = pose;
            _bones = pose.PlacedBones;
            _positions = new Vector3[_bones.Count];
            _rotations = new Quaternion[_bones.Count];
            _hasBones = new bool[_bones.Count];
        }

        public HumanoidPoseLayerKind Kind { get; }

        public bool IsShown => _pose.IsShown;

        public void ReadPoseBeneath(in HumanoidPoseFrame frame)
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

                _positions[index] = bone.position;
                _rotations[index] = bone.rotation;
            }
        }

        /// <remarks>Вес позы уже вошёл в посчитанные точки: они смешаны с позой под слоем.</remarks>
        public bool TryGetTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (IsShown == false)
                return false;

            for (int index = 0; index < _bones.Count; index++)
            {
                bool isPlaced = _bones[index] == bone && _hasBones[index];

                if (isPlaced == false)
                    continue;

                target = BoneTarget.Place(_positions[index], _rotations[index], BoneTarget.FULL_WEIGHT);

                return true;
            }

            return false;
        }
    }
}

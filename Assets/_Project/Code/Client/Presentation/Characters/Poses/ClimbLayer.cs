using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Поза на стене, при подтягивании и на карнизе — поверх позы под ней, с весом лазания.</summary>
    public sealed class ClimbLayer : IHumanoidPoseBeneathLayer
    {
        private readonly CharacterClimbPose _climb;
        private readonly CharacterAnimationSettings _settings;
        private readonly Vector3[] _positions = new Vector3[CharacterClimbPose.PlacedBones.Count];
        private readonly Quaternion[] _rotations = new Quaternion[CharacterClimbPose.PlacedBones.Count];
        private readonly bool[] _hasBones = new bool[CharacterClimbPose.PlacedBones.Count];

        public ClimbLayer(CharacterClimbPose climb, CharacterAnimationSettings settings)
        {
            _climb = climb;
            _settings = settings;
        }

        public HumanoidPoseLayerKind Kind => HumanoidPoseLayerKind.Climb;

        public bool IsShown => _climb.IsShown;

        public void ReadPoseBeneath(in HumanoidPoseFrame frame)
        {
            CreatureRigView rig = frame.Rig;
            _climb.PlaceOnWall(rig, frame.Body, frame.Input.Shape, _settings.Body.ClimbPose, frame.World);

            for (int index = 0; index < CharacterClimbPose.PlacedBones.Count; index++)
            {
                Transform bone = rig.BoneOf(CharacterClimbPose.PlacedBones[index]);
                _hasBones[index] = bone != null;

                if (bone == null)
                    continue;

                _positions[index] = bone.position;
                _rotations[index] = bone.rotation;
            }
        }

        /// <remarks>Вес лазания уже вошёл в посчитанные точки: они смешаны с позой под слоем.</remarks>
        public bool TryGetTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (IsShown == false)
                return false;

            for (int index = 0; index < CharacterClimbPose.PlacedBones.Count; index++)
            {
                bool isPlaced = CharacterClimbPose.PlacedBones[index] == bone && _hasBones[index];

                if (isPlaced == false)
                    continue;

                target = BoneTarget.Place(_positions[index], _rotations[index], BoneTarget.FULL_WEIGHT);

                return true;
            }

            return false;
        }
    }
}

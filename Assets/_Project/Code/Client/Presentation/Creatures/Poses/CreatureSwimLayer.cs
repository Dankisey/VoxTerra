using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    public sealed class CreatureSwimLayer : IPoseLayer, IPoseBeneathLayer
    {
        private readonly CreatureBody _body;
        private readonly Vector3[] _feetBeneath;
        private readonly BonePlacement _bonePlacement;

        public CreatureSwimLayer(CreatureBody body, BonePlacement bonePlacementDependency)
        {
            _bonePlacement = bonePlacementDependency;
            _body = body;
            _feetBeneath = new Vector3[body.FootBones.Length];
        }

        public PoseLayerKind Kind => PoseLayerKind.Swim;
        public bool IsShown => _body.Swim.Weight > 0f;

        public void ReadPoseBeneath(in PoseFrame frame)
        {
            for (int leg = 0; leg < _body.FootBones.Length; leg++)
            {
                Transform foot = frame.Rig.BoneOf(_body.FootBones[leg]);
                _feetBeneath[leg] = foot != null ? foot.position : Vector3.zero;
            }
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (IsShown == false)
                return false;

            CreatureSwimSettings settings = _body.Species.Swim;

            if (bone == frame.Rig.Definition.RootBone)
            {
                if (_body.Swim.TryGetHipTarget(_body, settings, out Vector3 point, out Quaternion rotation) == false)
                    return false;

                target = new BoneTarget(point, true, rotation, true, _body.Swim.Weight, false);

                return true;
            }

            int leg = _body.Feet.LegOf(bone);

            if (leg < 0)
                return false;

            Vector3 paddle = _body.Swim.FootTargetOf(leg, _body, settings);
            Vector3 blended = Vector3.Lerp(_feetBeneath[leg], paddle, _body.Swim.Weight);
            float pitch = _body.Swim.FootPitchOf(leg, _body, settings);
            Quaternion turn = _bonePlacement.TargetRotationOf(frame.Rig, bone, _body.Feet.FootYawOf(leg), pitch);
            target = new BoneTarget(blended, true, turn, true, BoneTarget.FULL_WEIGHT, false);

            return true;
        }
    }
}

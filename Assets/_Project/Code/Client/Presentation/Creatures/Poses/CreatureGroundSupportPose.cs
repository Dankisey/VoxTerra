using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    /// <summary>Опора крыльями и листовыми стопами на окончательном положении корпуса.</summary>
    public sealed class CreatureGroundSupportPose : IPartialOverlayPose
    {
        private readonly CreatureBody _body;
        private readonly List<CreatureBone> _bones = new List<CreatureBone>();

        public CreatureGroundSupportPose(CreatureBody body)
        {
            _body = body;

            foreach (CreatureLimb limb in body.Rig.Definition.Limbs)
            {
                if (limb.Kind == CreatureLimbKind.Wing)
                    _bones.AddRange(limb.Bones);
            }

            _bones.AddRange(body.FootBones);
        }

        public bool IsShown => _body.HasWings && _body.FlyingStagger.GroundWeight > 0f;
        public IReadOnlyList<CreatureBone> PlacedBones => _bones;

        public void PlaceOver(in PoseFrame frame)
        {
            _body.GroundWings.PlaceOver(_body, _body.Pose.IsGrounded);
        }

        public bool IsPosed(CreatureBone bone)
        {
            foreach (CreatureBone foot in _body.FootBones)
            {
                if (bone == foot)
                    return _body.Pose.IsGrounded;
            }

            return true;
        }
    }
}

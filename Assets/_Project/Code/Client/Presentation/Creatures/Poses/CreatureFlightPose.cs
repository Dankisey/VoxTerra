using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    /// <summary>Черновик полёта удерживает горизонт головы на уже собранной основе.</summary>
    public sealed class CreatureFlightPose : IOverlayPose
    {
        private readonly CreatureBody _body;
        private readonly List<CreatureBone> _bones = new List<CreatureBone>();

        public CreatureFlightPose(CreatureBody body)
        {
            _body = body;
            _bones.Add(body.Rig.Definition.RootBone);
            _bones.Add(CreatureBone.Head);

            foreach (CreatureLimb limb in body.Rig.Definition.Limbs)
            {
                if (limb.Kind == CreatureLimbKind.Leg)
                    _bones.Add(limb.Root);
            }
        }

        public bool IsShown => _body.HasWings && (_body.Pose.IsGrounded == false || _body.IsFlightRequested || _body.FlyingStagger.Weight > 0f);
        public IReadOnlyList<CreatureBone> PlacedBones => _bones;

        public void PlaceOver(in PoseFrame frame)
        {
            _body.Flight.PlaceOver(frame.Rig, _body.Wings.Phase);
        }
    }
}

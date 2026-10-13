using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    /// <summary>Смешивает корпус летуна с падением и низкой посадкой на нижней позе.</summary>
    public sealed class CreatureFlyingStaggerPose : IOverlayPose
    {
        private readonly CreatureBody _body;
        private readonly CreatureBone[] _bones;

        public CreatureFlyingStaggerPose(CreatureBody body)
        {
            _body = body;
            _bones = new CreatureBone[] { body.Rig.Definition.RootBone };
        }

        public bool IsShown => _body.HasWings && _body.FlyingStagger.Weight > 0f;
        public IReadOnlyList<CreatureBone> PlacedBones => _bones;

        public void PlaceOver(in PoseFrame frame)
        {
            _body.FlyingStagger.PlaceOver(_body);
        }
    }
}

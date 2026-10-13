using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    /// <summary>Поднимает черновик над опорой; финальная проверка сохраняет весь движущийся с тазом кадр.</summary>
    public sealed class CreatureGroundClearancePose : IOverlayPose
    {
        private readonly CreatureBody _body;
        private readonly bool _isTransition;
        private readonly IReadOnlyList<CreatureBone> _bones;

        public CreatureGroundClearancePose(CreatureBody body, bool isTransition)
        {
            _body = body;
            _isTransition = isTransition;
            _bones = isTransition
                ? body.Rig.PoseBoneOrder
                : new CreatureBone[] { body.Rig.Definition.RootBone };
        }

        public bool IsShown => _body.HasWings && HasSupport() && _body.Rig.BoneOf(_body.Rig.Definition.RootBone) != null;
        public IReadOnlyList<CreatureBone> PlacedBones => _bones;

        public void PlaceOver(in PoseFrame frame)
        {
            if (_isTransition)
                _body.FlyingStagger.KeepTransitionAboveGround(_body);
            else
                _body.FlyingStagger.KeepAboveGround(_body);
        }

        private bool HasSupport()
        {
            return _isTransition ? _body.FlyingStagger.NeedsTransitionSupport : _body.FlyingStagger.NeedsGroundSupport;
        }
    }
}

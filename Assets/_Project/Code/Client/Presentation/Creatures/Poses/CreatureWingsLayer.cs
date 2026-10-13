using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    /// <summary>Взмах и складывание крыльев от покоя без изменения часов при запросе.</summary>
    public sealed class CreatureWingsLayer : IPoseLayer
    {
        private readonly CreatureBody _body;

        public CreatureWingsLayer(CreatureBody body)
        {
            _body = body;
        }

        public PoseLayerKind Kind => PoseLayerKind.Wings;

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (_body.HasWings == false || _body.Wings.TryGetTurn(bone, out Quaternion turn) == false)
                return false;

            Quaternion rest = frame.Rig.RestRotationOf(bone);
            Quaternion turnInBone = Quaternion.Inverse(rest) * turn * rest;
            Quaternion rotation = frame.Rig.RestLocalRotationOf(bone) * turnInBone;
            target = BoneTarget.TurnInParent(rotation, BoneTarget.FULL_WEIGHT);

            return true;
        }
    }
}

using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    /// <summary>Хвост от локального покоя; его часы продвигает владелец кадра.</summary>
    public sealed class CreatureTailLayer : IPoseLayer
    {
        private readonly CreatureBody _body;

        public CreatureTailLayer(CreatureBody body)
        {
            _body = body;
        }

        public PoseLayerKind Kind => PoseLayerKind.Tail;

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool isTail = bone == CreatureBone.Tail && _body.HasTail;

            if (isTail == false)
                return false;

            Quaternion rest = frame.Rig.RestRotationOf(bone);
            Quaternion localTurn = Quaternion.Inverse(rest) * _body.Tail.TurnInCreatureAxes * rest;
            Quaternion rotation = frame.Rig.RestLocalRotationOf(bone) * localTurn;
            target = BoneTarget.TurnInParent(rotation, BoneTarget.FULL_WEIGHT);

            return true;
        }
    }
}

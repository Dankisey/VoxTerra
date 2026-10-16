using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    /// <summary>Качание головы в прерывании поверх локальных действий и дыхания.</summary>
    public sealed class CreatureStaggerHeadLayer : IPoseLayer
    {
        private readonly StaggerHeadMotion _motion;

        public CreatureStaggerHeadLayer(StaggerHeadMotion motion)
        {
            _motion = motion;
        }

        public PoseLayerKind Kind => PoseLayerKind.StaggerHead;

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool isHead = bone == CreatureBone.Head;

            if (isHead == false || _motion.TryGetTurn(frame.Rig, out Quaternion turn) == false)
                return false;

            target = BoneTarget.AddInLocalPose(Vector3.zero, turn);

            return true;
        }
    }
}

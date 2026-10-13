using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    /// <summary>Подготовленные дыхание и перенос веса как локальные добавки общего сборщика.</summary>
    public sealed class CreatureIdleLayer : IPoseLayer
    {
        private readonly CreatureIdleMotion _motion;

        public CreatureIdleLayer(CreatureIdleMotion motion)
        {
            _motion = motion;
        }

        public PoseLayerKind Kind => PoseLayerKind.Idle;

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (_motion.TryGetLocalPose(bone, frame.Rig, out Vector3 offset, out Quaternion turn) == false)
                return false;

            target = BoneTarget.AddInLocalPose(offset, turn);

            return true;
        }
    }
}

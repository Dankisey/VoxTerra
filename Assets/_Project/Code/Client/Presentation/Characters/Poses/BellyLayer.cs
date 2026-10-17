using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Подпрыгивающее пузо — сдвиг кости пуза вверх-вниз поверх любой позы.</summary>
    /// <remarks>Сдвиг вертикальный в мире: наклонённый корпус несёт пузо с собой, а качается оно всё равно вверх-вниз.</remarks>
    public sealed class BellyLayer : IPoseLayer
    {
        private readonly BellyMotion _motion;

        public BellyLayer(BellyMotion motion)
        {
            _motion = motion;
        }

        public PoseLayerKind Kind => PoseLayerKind.Belly;

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            Transform belly = bone == CreatureBone.Belly ? frame.Rig.BoneOf(bone) : null;
            Transform parent = belly != null ? belly.parent : null;

            if (parent == null)
                return false;

            Vector3 offsetInParent = parent.InverseTransformVector(Vector3.up * _motion.Offset);
            target = BoneTarget.AddInLocalPose(offsetInParent, Quaternion.identity);

            return true;
        }
    }
}

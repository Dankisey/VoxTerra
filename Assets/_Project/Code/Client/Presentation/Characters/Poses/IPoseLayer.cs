using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public interface IPoseLayer
    {
        PoseLayerKind Kind { get; }

        bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target);
    }
}

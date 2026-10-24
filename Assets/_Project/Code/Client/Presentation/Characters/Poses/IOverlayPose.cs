using System.Collections.Generic;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public interface IOverlayPose
    {
        bool IsShown { get; }

        IReadOnlyList<CreatureBone> PlacedBones { get; }

        void PlaceOver(in PoseFrame frame);
    }

    public interface IPartialOverlayPose : IOverlayPose
    {
        bool IsPosed(CreatureBone bone);
    }
}

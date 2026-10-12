using System.Collections.Generic;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Поза, которая ставится поверх уже собранной под ней с собственным весом: лазание, плавание, планер, посадка.</summary>
    /// <remarks>Ставит прямо на кости, читая по ходу настоящие суставы; сборщик запоминает итог и собирает кадр заново.</remarks>
    public interface IOverlayPose
    {
        /// <summary>Есть ли что ставить в этом кадре.</summary>
        bool IsShown { get; }

        IReadOnlyList<CreatureBone> PlacedBones { get; }

        void PlaceOver(in HumanoidPoseFrame frame);
    }

    /// <summary>Дорожка может не вести часть тела: тогда сборщик оставляет её нижним слоям.</summary>
    public interface IPartialOverlayPose : IOverlayPose
    {
        bool IsPosed(CreatureBone bone);
    }
}

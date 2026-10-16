using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Rig;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Данные человеческой позы внутри общего кадра; существам без неё не требуются.</summary>
    public readonly struct HumanoidPoseFrameData
    {
        public HumanoidPoseFrameData(
            in HumanoidPoseInput input,
            in CharacterProportions body,
            float stanceYaw,
            float headPitchOffset,
            float headBaseYaw,
            CharacterAnimationSettings settings,
            float dodgePoseShare
        )
        {
            Input = input;
            Body = body;
            StanceYaw = stanceYaw;
            HeadPitchOffset = headPitchOffset;
            HeadBaseYaw = headBaseYaw;
            Settings = settings;
            DodgePoseShare = dodgePoseShare;
        }

        public HumanoidPoseInput Input { get; }
        public CharacterProportions Body { get; }
        public CharacterAnimationSettings Settings { get; }
        public float StanceYaw { get; }
        public float HeadPitchOffset { get; }
        public float HeadBaseYaw { get; }

        /// <summary>Доля позы рывка после продвижения вторичного движения тела.</summary>
        public float DodgePoseShare { get; }
    }
}

using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Rig;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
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

        public float DodgePoseShare { get; }
    }
}

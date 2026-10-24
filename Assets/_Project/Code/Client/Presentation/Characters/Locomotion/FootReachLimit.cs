using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class FootReachLimit
    {
        public float StretchedReachOf(in CharacterProportions body, CharacterAnimationSettings settings)
        {
            return math.max(body.LegReach, settings.Legs.StepUpLegReach * body.Scale);
        }
    }
}

using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Combat.Actions;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    public sealed class StrikeAnimationFactory
    {
        public StrikeAnimation Create(PoseTrack track)
        {
            StrikeAnimation instance = ScriptableObject.CreateInstance<StrikeAnimation>();
            instance.Configure(track);
            return instance;
        }
    }
}

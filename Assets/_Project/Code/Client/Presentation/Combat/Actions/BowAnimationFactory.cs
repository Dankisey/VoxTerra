using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    public sealed class BowAnimationFactory
    {
        public BowAnimation Create(PoseTrack track)
        {
            BowAnimation instance = ScriptableObject.CreateInstance<BowAnimation>();
            instance.Configure(track);
            return instance;
        }
    }
}

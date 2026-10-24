using _Project.Code.Client.Presentation.Combat.Actions;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    public sealed class CreatureBiteAnimationFactory
    {
        public CreatureBiteAnimation Create(CreatureBitePhase windup, CreatureBitePhase active, CreatureBitePhase recovery)
        {
            CreatureBiteAnimation instance = ScriptableObject.CreateInstance<CreatureBiteAnimation>();
            instance.Configure(windup, active, recovery);
            return instance;
        }
    }
}

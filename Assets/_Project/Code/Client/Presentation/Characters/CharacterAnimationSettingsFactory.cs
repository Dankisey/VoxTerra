using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    public sealed class CharacterAnimationSettingsFactory
    {
        public CharacterAnimationSettings CreateDefault()
        {
            CharacterAnimationSettings settings = ScriptableObject.CreateInstance<CharacterAnimationSettings>();
            settings.Configure(
                ScriptableObject.CreateInstance<LegAnimationSettings>(),
                ScriptableObject.CreateInstance<ArmAnimationSettings>(),
                ScriptableObject.CreateInstance<BodyAnimationSettings>(),
                ScriptableObject.CreateInstance<CombatPoseSettings>()
            );
            return settings;
        }
    }
}

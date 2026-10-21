using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;

namespace _Project.Code.Shared.Gameplay.Features.CharacterCapabilities
{
    public sealed class CharacterCapabilitiesFeature : Feature
    {
        public CharacterCapabilitiesFeature(SystemsFactory systems) : base(nameof(CharacterCapabilitiesFeature))
        {
            Add(systems.Get<ResolveCharacterCapabilitiesSystem>());
        }
    }
}

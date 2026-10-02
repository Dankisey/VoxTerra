using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;

namespace _Project.Code.Shared.Gameplay.Features.CharacterCapabilities
{
    /// <summary>Выводит разрешения персонажей из состояния жизни и действия.</summary>
    /// <remarks>
    /// Один экземпляр проходит до и после фаз мобов, затем после здоровья: движение и поздние решения видят
    /// окончание прерывания, смерть и возрождение этого тика. Владелец считает те же правила в своём шаге.
    /// </remarks>
    public sealed class CharacterCapabilitiesFeature : Feature
    {
        public CharacterCapabilitiesFeature(SystemsFactory systems) : base(nameof(CharacterCapabilitiesFeature))
        {
            Add(systems.Get<ResolveCharacterCapabilitiesSystem>());
        }
    }
}

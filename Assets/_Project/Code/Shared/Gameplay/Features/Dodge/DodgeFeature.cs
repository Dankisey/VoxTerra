using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Dodge.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Dodge
{
    public sealed class DodgeFeature : Feature
    {
        public DodgeFeature(SystemsFactory systems) : base(nameof(DodgeFeature))
        {
            Add(systems.Get<ApplyDodgeIframesSystem>());
        }
    }
}

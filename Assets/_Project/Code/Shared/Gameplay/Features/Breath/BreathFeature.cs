using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Breath.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Breath
{
    public sealed class BreathFeature : Feature
    {
        public BreathFeature(SystemsFactory systems) : base(nameof(BreathFeature))
        {
            Add(systems.Get<UpdateBreathSystem>());
        }
    }
}

using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.BodyThrow.Systems;

namespace _Project.Code.Shared.Gameplay.Features.BodyThrow
{
    public sealed class BodyThrowFeature : Feature
    {
        public BodyThrowFeature(SystemsFactory systems) : base(nameof(BodyThrowFeature))
        {
            Add(systems.Get<HoldAndThrowBodiesSystem>());
            Add(systems.Get<FlyThrownBodiesSystem>());
        }
    }
}

using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.BodyThrow.Systems;

namespace _Project.Code.Shared.Gameplay.Features.BodyThrow
{
    /// <remarks>
    /// После выпуска инструкций действий (их эффекты оставляют запросы захвата и броска) и до толчков и здоровья:
    /// толчок броска и эффекты попадания исполняются ниже в этом же тике. Полёт судится после движения тика,
    /// поэтому брошенное в этом тике тело полетит со следующего. Тело в руке переносит движение.
    /// </remarks>
    public sealed class BodyThrowFeature : Feature
    {
        public BodyThrowFeature(SystemsFactory systems) : base(nameof(BodyThrowFeature))
        {
            Add(systems.Get<HoldAndThrowBodiesSystem>());
            Add(systems.Get<FlyThrownBodiesSystem>());
        }
    }
}

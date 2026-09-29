using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Dodge.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Dodge
{
    /// <summary>Серверная половина рывка: сам рывок считает шаг владельца, здесь — его кадры неуязвимости.</summary>
    /// <remarks>
    /// Стоит до всех источников эффектов и до записи истории лаг-компенсации: удар этого же тика
    /// и снимок истории обязаны уже видеть статус кадров рывка.
    /// </remarks>
    public sealed class DodgeFeature : Feature
    {
        public DodgeFeature(SystemsFactory systems) : base(nameof(DodgeFeature))
        {
            Add(systems.Get<ApplyDodgeIframesSystem>());
        }
    }
}

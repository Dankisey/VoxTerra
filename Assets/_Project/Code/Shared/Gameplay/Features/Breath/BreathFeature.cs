using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Breath.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Breath
{
    /// <summary>Дыхание под водой и утопление — авторитетно, на сервере.</summary>
    /// <remarks>
    /// После движения: глаза уже там, где тело кончило тик. До здоровья: утопление — обычный запрос урона
    /// этого же тика, его проверяют и списывают общие системы здоровья.
    /// </remarks>
    public sealed class BreathFeature : Feature
    {
        public BreathFeature(SystemsFactory systems) : base(nameof(BreathFeature))
        {
            Add(systems.Get<UpdateBreathSystem>());
        }
    }
}

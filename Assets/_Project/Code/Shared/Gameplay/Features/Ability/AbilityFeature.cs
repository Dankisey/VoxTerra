using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Отложенный ответ парирования — первый источник эффектов после движения.</summary>
    /// <remarks>
    /// Эффекты самих способностей выпускает общая система боевых действий (<c>CombatActionFeature</c>):
    /// способность — такое же боевое действие, как удар. Здесь остался ответ парирования: он пойман
    /// тиком раньше и выпускается до всех действий этого тика, как было всегда.
    /// </remarks>
    public sealed class AbilityFeature : Feature
    {
        public AbilityFeature(SystemsFactory systems) : base(nameof(AbilityFeature))
        {
            Add(systems.Get<EmitParryRepliesSystem>());
        }
    }
}

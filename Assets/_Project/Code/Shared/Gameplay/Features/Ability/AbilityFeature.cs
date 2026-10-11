using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Отложенные ответы парирования и попадания по планеру: пойманы тиком раньше и выпускаются до всех действий этого тика.</summary>
    /// <remarks>Эффекты самих способностей выпускает <c>CombatActionFeature</c>: способность — такое же боевое действие, как удар.</remarks>
    public sealed class AbilityFeature : Feature
    {
        public AbilityFeature(SystemsFactory systems) : base(nameof(AbilityFeature))
        {
            Add(systems.Get<EmitParryRepliesSystem>());
            Add(systems.Get<EmitGliderHitRepliesSystem>());
        }
    }
}

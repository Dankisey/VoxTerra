using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour
{
    /// <summary>Поведение существ: смотрят, решают, начинают атаку.</summary>
    /// <remarks>
    /// Стоит после здоровья и итогового вывода разрешений: мёртвое и прерванное этого тика уже отмечено
    /// и не начнёт атаку. Начатая атака двинется по фазам со следующего тика (<c>MobFeature</c>).
    /// Поиск путей идёт следом: путь, попрошенный ради нового решения, найдётся в этом же тике.
    /// Зрение — до решения, иначе решение смотрело бы на прошлый взгляд.
    /// </remarks>
    public sealed class MobBehaviourFeature : Feature
    {
        public MobBehaviourFeature(SystemsFactory systems) : base(nameof(MobBehaviourFeature))
        {
            Add(systems.Get<SenseMobTargetsSystem>());
            Add(systems.Get<DecideMobBehaviourSystem>());
            Add(systems.Get<StartRequestedMobAttacksSystem>());
        }
    }
}

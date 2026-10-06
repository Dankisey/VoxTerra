using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour
{
    /// <summary>Поведение существ: решают по восприятию и разрешениям стаи, начинают атаку.</summary>
    /// <remarks>
    /// Стоит после здоровья и итогового вывода разрешений: мёртвое и прерванное этого тика уже отмечено
    /// и не начнёт атаку. Начатая атака двинется по фазам со следующего тика (<c>MobFeature</c>).
    /// Поиск путей идёт следом: путь, попрошенный ради нового решения, найдётся в этом же тике.
    /// Восприятие и очередь стаи стоят перед этой фичей, чтобы решение видело состояние этого тика.
    /// </remarks>
    public sealed class MobBehaviourFeature : Feature
    {
        public MobBehaviourFeature(SystemsFactory systems) : base(nameof(MobBehaviourFeature))
        {
            Add(systems.Get<DecideMobBehaviourSystem>());
            Add(systems.Get<StartRequestedMobAttacksSystem>());
        }
    }
}

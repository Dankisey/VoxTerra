using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Существо мира: им правит сервер, а не ввод игрока.</summary>
    /// <remarks>
    /// Здоровье, команда, габариты и состояние действия у моба — те же компоненты, что у игрока:
    /// бой отвечает на свои вопросы одной функцией для всех, а не отдельной веткой для мобов.
    /// </remarks>
    [Game, Replicated]
    public sealed class MobComponent : IComponent
    {
    }

    /// <summary>Номер вида существа (<c>MobSpeciesDefinition</c>); по нему клиент выбирает тело.</summary>
    [Game, Replicated]
    public sealed class MobSpeciesIdComponent : IComponent
    {
        public ushort Value;
    }

    /// <summary>Место, к которому существо привязано: вокруг него оно живёт и сюда возвращается.</summary>
    [Game]
    public sealed class MobHomeComponent : IComponent
    {
        public float3 Value;
    }

    /// <summary>Номер стаи; ноль — существо само по себе.</summary>
    /// <remarks>Числом, а не ссылкой на сущность стаи: состояние обязано сниматься снапшотом.</remarks>
    [Game]
    public sealed class MobPackIdComponent : IComponent
    {
        public uint Value;
    }
}

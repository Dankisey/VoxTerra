using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net;
using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.EntitasCore.Common
{
    /// <summary>Стабильный идентификатор сетевой сущности; выдаёт только сервер.</summary>
    /// <remarks>
    /// По нему сортируют системы, зависящие от порядка обхода. <c>creationIndex</c> не годится:
    /// он локален для контекста и у сервера с клиентом разный.
    /// </remarks>
    [Game]
    public sealed class NetworkIdComponent : IComponent
    {
        [PrimaryEntityIndex] public uint Value;
    }

    /// <remarks>В состоянии, а не в поле сервиса: счётчик сохраняется вместе с сущностями мира.</remarks>
    [Game, Unique]
    public sealed class NextNetworkIdComponent : IComponent
    {
        public uint Value;
    }

    /// <summary><c>ClientId</c> FishNet соединения-владельца; по нему сервер находит сущность игрока.</summary>
    [Game]
    public sealed class OwnerConnectionIdComponent : IComponent
    {
        [PrimaryEntityIndex] public int Value;
    }

    [Game]
    public sealed class PositionComponent : IComponent
    {
        public float3 Value;
    }

    [Game]
    public sealed class RotationComponent : IComponent
    {
        public quaternion Value;
    }

    /// <summary>Курс корпуса в радианах без свёртки в один оборот.</summary>
    /// <remarks>
    /// Кватернион не отличает «влево на 200°» от «вправо на 160°», а корпус, довернувшийся
    /// не в ту сторону, выглядит сломанным. Поэтому курс хранится числом, а кватернион выводится из него.
    /// </remarks>
    [Game]
    public sealed class BodyYawComponent : IComponent
    {
        public float Value;
    }

    /// <summary>Метры в секунду.</summary>
    [Game, Replicated]
    public sealed class VelocityComponent : IComponent
    {
        public float3 Value;
    }

    /// <summary>Желаемое направление движения в плоскости XZ, длина не больше единицы.</summary>
    [Game]
    public sealed class DirectionComponent : IComponent
    {
        public float3 Value;
    }

    /// <summary>Стартовая вертикальная скорость прыжка.</summary>
    [Game]
    public sealed class JumpSpeedComponent : IComponent
    {
        public float Value;
    }

    /// <remarks>Клавиатура, пакет владельца или переигрываемая история — симуляция не знает, откуда ввод.</remarks>
    [Game]
    public sealed class InputComponent : IComponent
    {
        public InputCommand Value;
    }

    [Game, Replicated]
    public sealed class GroundedComponent : IComponent
    {
    }

    /// <summary>Запрос прыжка на самом исполнителе; снимается после попытки исполнения.</summary>
    [Game]
    public sealed class JumpSelfRequestComponent : IComponent
    {
    }

    [Game, Replicated]
    public sealed class PlayerComponent : IComponent
    {
    }

    /// <remarks>
    /// В общих компонентах, потому что систем у внешности нет. Отображение читает её из поля
    /// моста: у зрителя чужой сущности в контексте нет.
    /// </remarks>
    [Game]
    public sealed class AppearanceComponent : IComponent
    {
        public AppearanceSet Value;
    }

    /// <summary>Игрок этого клиента. На сервере такой сущности нет.</summary>
    [Game]
    public sealed class LocalPlayerComponent : IComponent
    {
    }

    /// <summary>Движение ведёт предсказание моста, а не системы движения.</summary>
    /// <remarks>
    /// Системы движения такую сущность пропускают, иначе движение применится дважды.
    /// Исключение — расталкивание капсул: оно многосущностное и работает по всем.
    /// </remarks>
    [Game]
    public sealed class PredictedMovementComponent : IComponent
    {
    }

    /// <summary>Клиентское зеркало серверной сущности: состояние только читается.</summary>
    [Game]
    public sealed class ClientMirrorComponent : IComponent
    {
    }
}

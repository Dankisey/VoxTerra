using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net;
using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.EntitasCore.Common
{
    // Компоненты — только данные: ни методов, ни свойств с логикой, ни ссылок на Unity-объекты.
    // Состояние симуляции обязано целиком сниматься снапшотом и восстанавливаться обратно,
    // иначе не будет ни отката предсказания, ни сохранения мира.
    //
    // Векторы — Unity.Mathematics (float3, а не Vector3): то же представление в памяти,
    // но векторизуется Burst'ом, который понадобится воксельному слою.
    //
    // Все компоненты проекта объявляются только в сборке _Project.Shared: Jenny сканирует
    // именно её, и компонент, объявленный в Client или Server, в кодогенерацию не попадёт.

    /// <summary>
    /// Стабильный идентификатор сетевой сущности. Выдаётся авторитетной стороной.
    /// </summary>
    /// <remarks>
    /// В локальном срезе выглядит лишним, но нужен уже сейчас по двум причинам.
    /// Первая: по нему сортируются сущности в системах, результат которых зависит от порядка
    /// обхода, — Entitas отдаёт группу в порядке создания, а он на сервере и на клиенте разный.
    /// Вторая: <c>creationIndex</c> из Entitas локален для контекста и на роль общего
    /// идентификатора не годится.
    /// </remarks>
    [Game]
    public sealed class NetworkIdComponent : IComponent
    {
        [PrimaryEntityIndex] public uint Value;
    }

    /// <summary>
    /// Счётчик следующего свободного <see cref="NetworkIdComponent"/>.
    /// Живёт в состоянии, а не в поле сервиса: сервисы игрового состояния не хранят,
    /// а при сохранении мира счётчик обязан сохраниться вместе с сущностями.
    /// </summary>
    [Game, Unique]
    public sealed class NextNetworkIdComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>
    /// Идентификатор соединения, которому принадлежит сущность (<c>ClientId</c> из FishNet).
    /// </summary>
    /// <remarks>
    /// Живёт в компоненте, а не в сетевом объекте, по двум причинам. Первая: по нему сервер
    /// находит сущность игрока, когда от того приходит ввод. Вторая: это стабильный
    /// идентификатор владельца, по которому сортируются сущности в системах, где результат
    /// зависит от порядка обхода (инвариант 9 в <c>CLAUDE.md</c>).
    ///
    /// Сущностям без владельца (мобы, снаряды) компонент не добавляется.
    /// </remarks>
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

    /// <summary>Курс корпуса в радианах, <b>без свёртки</b> в диапазон одного оборота.</summary>
    /// <remarks>
    /// Отдельно от <see cref="RotationComponent"/>, хотя выглядит его дубликатом, и вот почему.
    /// Кватернион хранит поворот с точностью до полного оборота: развернувшись на 200° влево,
    /// из него не отличить «влево на 200» от «вправо на 160». Игрок это различие видит —
    /// корпус, довернувшийся не в ту сторону, выглядит сломанным, — поэтому курс живёт
    /// несвёрнутым числом, а кватернион считается из него.
    ///
    /// Компонент нужен именно как состояние: без памяти между тиками направление рывка мыши
    /// восстановить нечем.
    /// </remarks>
    [Game]
    public sealed class BodyYawComponent : IComponent
    {
        public float Value;
    }

    /// <summary>Скорость в единицах мира за секунду.</summary>
    [Game]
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

    [Game]
    public sealed class SpeedComponent : IComponent
    {
        public float Value;
    }

    /// <summary>Стартовая вертикальная скорость прыжка.</summary>
    [Game]
    public sealed class JumpSpeedComponent : IComponent
    {
        public float Value;
    }

    /// <summary>Команда ввода, по которой сущность действует в текущем тике.</summary>
    /// <remarks>
    /// На клиенте её заполняет чтение клавиатуры, на сервере — пакет от владельца,
    /// при переигрывании предсказания — запись из <see cref="InputHistory"/>.
    /// Симуляция во всех трёх случаях читает одно и то же поле и потому не знает,
    /// откуда ввод пришёл.
    /// </remarks>
    [Game]
    public sealed class InputComponent : IComponent
    {
        public InputCommand Value;
    }

    [Game]
    public sealed class GroundedComponent : IComponent
    {
    }

    /// <summary>Однотиковый флаг: в этом тике запрошен прыжок. Снимается системой очистки.</summary>
    [Game]
    public sealed class JumpRequestComponent : IComponent
    {
    }

    [Game]
    public sealed class PlayerComponent : IComponent
    {
    }

    /// <summary>Внешность персонажа: части, их цвета и навесные.</summary>
    /// <remarks>
    /// Живёт в общих компонентах, а не в папке фичи, потому что фичи у внешности нет:
    /// систем, которые её меняли бы каждый тик, не существует и не появится. Набор выдаёт
    /// сервер при спавне, меняет — по запросу игрока, а в вехе M10 он ляжет в сейв прямо
    /// отсюда. Отображение читает его не из компонента, а из синхронизируемого поля моста:
    /// у зрителя чужой сущности в контексте нет.
    /// </remarks>
    [Game]
    public sealed class AppearanceComponent : IComponent
    {
        public AppearanceSet Value;
    }

    /// <summary>Игрок, которым управляет этот клиент. На сервере такой сущности нет.</summary>
    [Game]
    public sealed class LocalPlayerComponent : IComponent
    {
    }

    /// <summary>
    /// Сущность, движение которой ведёт предсказание, а не системы движения.
    /// </summary>
    /// <remarks>
    /// Такую сущность двигает реплицируемый метод моста — и на клиенте-владельце, и на
    /// сервере. Системы движения обязаны её пропускать: иначе движение применится дважды
    /// за тик и персонаж поедет с двойной скоростью. Расталкивание капсул — единственное
    /// исключение: оно многосущностное, в предсказание не входит и работает по всем.
    ///
    /// Тег ставит фабрика игрока на сервере и зеркало сущностей на клиенте. Мобам он
    /// не достанется: их никто не предсказывает, их двигают системы.
    /// </remarks>
    [Game]
    public sealed class PredictedMovementComponent : IComponent
    {
    }

    /// <summary>
    /// Зеркало серверной сущности на клиенте: состояние приезжает от сервера, клиент его
    /// только читает.
    /// </summary>
    /// <remarks>
    /// Симуляцию по таким сущностям клиент не гоняет. Сегодня это выполняется само собой:
    /// раннер систем шагает только на сервере, а на хосте зеркала не заводятся вовсе —
    /// там серверные сущности уже есть, и вторая копия того же игрока сломала бы первичный
    /// индекс по <c>NetworkId</c>. Единственное будущее исключение — собственный персонаж
    /// клиента: его тики переигрывает предсказание, и делает это не система, а мост.
    /// </remarks>
    [Game]
    public sealed class ClientMirrorComponent : IComponent
    {
    }
}

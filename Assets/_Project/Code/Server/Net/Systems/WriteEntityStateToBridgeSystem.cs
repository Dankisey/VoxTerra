using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>
    /// Кладёт скорость, флаг земли и угол взгляда сущности в синхронизируемые поля её
    /// сетевого объекта.
    /// </summary>
    /// <remarks>
    /// Позицию и поворот возит <c>NetworkTransform</c>, а эти три значения — нет, хотя клиенту
    /// они нужны: по скорости он решит, идёт персонаж или бежит, по флагу земли — прыгает
    /// он или падает, а по углу взгляда повернёт персонажу голову. Пороги и клипы при этом
    /// остаются данными клиента: сервер шлёт компоненты симуляции, а не готовое «состояние
    /// анимации» (инвариант 5).
    ///
    /// Система живёт в слое синхронизации и идёт после всех фич, которые меняют состояние.
    /// </remarks>
    public sealed class WriteEntityStateToBridgeSystem : IteratingSystem
    {
        private readonly NetworkObjectRegistry _objects;

        public WriteEntityStateToBridgeSystem(Contexts contexts, NetworkObjectRegistry objects)
            : base(contexts.game, GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Velocity))
        {
            _objects = objects;
        }

        protected override void Execute(GameEntity entity)
        {
            if (_objects.TryGetBridge(entity.networkId.Value, out PlayerNetworkBridge bridge) == false)
                return;

            bridge.WriteSimulationState(entity.velocity.Value, entity.isGrounded, LookYawOf(entity));
        }

        /// <summary>
        /// Куда смотрит сущность. У кого взгляда нет — смотрит туда, куда развёрнут корпус.
        /// </summary>
        /// <remarks>
        /// Взгляд есть только у игрока: он приезжает в команде ввода. У моба его нет и
        /// не будет — монстр разворачивается в сторону движения, — и подстановка курса
        /// корпуса означает ровно «голова смотрит прямо».
        /// </remarks>
        private static float LookYawOf(GameEntity entity)
        {
            if (entity.hasInput)
                return entity.input.Value.Yaw;

            if (entity.hasBodyYaw)
                return entity.bodyYaw.Value;

            return 0f;
        }
    }
}

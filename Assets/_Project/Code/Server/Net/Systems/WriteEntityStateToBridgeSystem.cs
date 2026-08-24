using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>
    /// Кладёт скорость и флаг земли сущности в синхронизируемые поля её сетевого объекта.
    /// </summary>
    /// <remarks>
    /// Позицию и поворот возит <c>NetworkTransform</c>, а эти два значения — нет, хотя клиенту
    /// они нужны: по скорости он решит, идёт персонаж или бежит, а по флагу земли — прыгает
    /// он или падает. Пороги и клипы при этом остаются данными клиента: сервер шлёт
    /// компоненты симуляции, а не готовое «состояние анимации» (инвариант 5).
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

            bridge.WriteSimulationState(entity.velocity.Value, entity.isGrounded);
        }
    }
}

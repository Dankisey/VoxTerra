using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Stats;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>
    /// Кладёт скорость, флаг земли и углы взгляда сущности в синхронизируемые поля её
    /// сетевого объекта.
    /// </summary>
    /// <remarks>
    /// Позицию и поворот возит <c>NetworkTransform</c>, а эти три значения — нет, хотя клиенту
    /// они нужны: по скорости он решит, идёт персонаж или бежит, по флагу земли — прыгает
    /// он или падает, а по углам взгляда повернёт персонажу голову. Пороги и клипы при этом
    /// остаются данными клиента: сервер шлёт компоненты симуляции, а не готовое «состояние
    /// анимации» (инвариант 5).
    ///
    /// Система живёт в слое синхронизации и идёт после всех фич, которые меняют состояние.
    /// </remarks>
    public sealed class WriteEntityStateToBridgeSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly NetworkObjectRegistry _objects;
        private readonly DodgeDefinition _dodge;

        public WriteEntityStateToBridgeSystem(Contexts contexts, NetworkObjectRegistry objects, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Velocity))
        {
            _game = contexts.game;
            _objects = objects;
            _dodge = catalog.Definitions.Dodge;
        }

        protected override void Execute(GameEntity entity)
        {
            if (_objects.TryGetBridge(entity.networkId.Value, out PlayerNetworkBridge bridge) == false)
                return;

            uint tick = (uint)_game.simulationTick.Value;

            bridge.WriteSimulationState(
                entity.velocity.Value,
                entity.isGrounded,
                LookOf(entity),
                entity.isDead,
                CombatInvulnerability.UntilTick(entity, _dodge, tick),
                entity.hasParryWindow ? entity.parryWindow.UntilTick : 0u,
                entity.hasInvisibleUntilTick ? entity.invisibleUntilTick.Value : 0u,
                CombatMark.UntilTick(entity));
        }

        /// <summary>
        /// Куда смотрит сущность: курс и наклон. У кого взгляда нет — смотрит прямо туда,
        /// куда развёрнут корпус.
        /// </summary>
        /// <remarks>
        /// Взгляд есть только у игрока: он приезжает в команде ввода. У моба его нет и
        /// не будет — монстр разворачивается в сторону движения, — и подстановка курса
        /// корпуса с нулевым наклоном означает ровно «голова смотрит прямо».
        /// </remarks>
        private static float2 LookOf(GameEntity entity)
        {
            if (entity.hasInput)
                return new float2(entity.input.Value.Yaw, entity.input.Value.Pitch);

            if (entity.hasBodyYaw)
                return new float2(entity.bodyYaw.Value, 0f);

            return float2.zero;
        }
    }
}

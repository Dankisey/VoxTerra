using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Stats;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>
    /// Кладёт в поля моста то, чего не возит <c>NetworkTransform</c>: скорость, землю, взгляд, боевые окна
    /// и множители урона.
    /// </summary>
    /// <remarks>Сервер шлёт данные симуляции, а не готовое «состояние анимации» — пороги остаются у клиента.</remarks>
    public sealed class WriteEntityStateToBridgeSystem : IteratingSystem
    {
        private const uint NO_WINDOW = 0u;

        private readonly GameContext _game;
        private readonly NetworkObjectRegistry _objects;
        private readonly DodgeDefinition _dodge;

        public WriteEntityStateToBridgeSystem(Contexts contexts, NetworkObjectRegistry objects, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Velocity))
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
            uint invulnerableUntilTick = CombatInvulnerability.UntilTick(entity, _dodge, tick);
            uint parryUntilTick = entity.hasParryWindow ? entity.parryWindow.UntilTick : NO_WINDOW;
            uint invisibleUntilTick = entity.hasInvisibleUntilTick ? entity.invisibleUntilTick.Value : NO_WINDOW;
            uint markedUntilTick = CombatMark.UntilTick(entity);
            float damageDealtMultiplier = CombatDamage.DealtMultiplierOf(entity);
            float damageTakenMultiplier = CombatDamage.TakenMultiplierOf(entity);

            bridge.WriteSimulationState(
                entity.velocity.Value,
                entity.isGrounded,
                LookOf(entity),
                entity.isDead,
                invulnerableUntilTick,
                parryUntilTick,
                invisibleUntilTick,
                markedUntilTick,
                damageDealtMultiplier,
                damageTakenMultiplier
            );
        }

        /// <remarks>Взгляд есть только у игрока; остальные смотрят туда, куда развёрнут корпус.</remarks>
        private static float2 LookOf(GameEntity entity)
        {
            if (entity.hasInput)
                return new float2(entity.input.Value.Yaw, entity.input.Value.Pitch);

            return entity.hasBodyYaw ? new float2(entity.bodyYaw.Value, 0f) : float2.zero;
        }
    }
}

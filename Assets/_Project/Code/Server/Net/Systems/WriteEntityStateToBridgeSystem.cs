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
        private readonly NetworkObjectRegistry _objects;
        private readonly CombatCatalogData _definitions;

        public WriteEntityStateToBridgeSystem(Contexts contexts, NetworkObjectRegistry objects, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Velocity))
        {
            _objects = objects;
            _definitions = catalog.Definitions;
        }

        protected override void Execute(GameEntity entity)
        {
            if (_objects.TryGetBridge(entity.networkId.Value, out PlayerNetworkBridge bridge) == false)
                return;

            uint invulnerableUntilTick = CombatInvulnerability.UntilTick(entity, _definitions);
            uint parryUntilTick = ParryWindowRules.UntilTick(entity, _definitions);
            uint parryCaughtAtTick = ParryWindowRules.CaughtAtTick(entity);
            uint invisibleUntilTick = CombatInvisibility.UntilTick(entity, _definitions);
            uint markedUntilTick = CombatMark.UntilTick(entity, _definitions);
            float damageDealtMultiplier = CombatDamage.DealtMultiplierOf(entity);
            float damageTakenMultiplier = CombatDamage.TakenMultiplierOf(entity);

            bridge.WriteSimulationState(
                entity.velocity.Value,
                entity.isGrounded,
                LookOf(entity),
                entity.isDead,
                invulnerableUntilTick,
                parryUntilTick,
                parryCaughtAtTick,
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

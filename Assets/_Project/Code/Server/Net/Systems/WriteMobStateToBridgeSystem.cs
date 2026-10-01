using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Net;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>Кладёт в поля моста существа то, чего не возит <c>NetworkTransform</c>: здоровье, действие, смерть и защиты.</summary>
    /// <remarks>
    /// Поля пишутся каждый тик, но уезжают только изменившиеся: синхронизируемое поле не шлёт
    /// значение, равное прежнему. Защиты считают те же функции, что режут урон на сервере.
    /// </remarks>
    public sealed class WriteMobStateToBridgeSystem : IteratingSystem
    {
        private readonly NetworkObjectRegistry _objects;
        private readonly CombatCatalogData _definitions;

        public WriteMobStateToBridgeSystem(Contexts contexts, NetworkObjectRegistry objects, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(
                    GameMatcher.Mob,
                    GameMatcher.NetworkId,
                    GameMatcher.Health,
                    GameMatcher.LastDamagedTick,
                    GameMatcher.CombatActionState
                )
            )
        {
            _objects = objects;
            _definitions = catalog.Definitions;
        }

        protected override void Execute(GameEntity entity)
        {
            if (_objects.TryGetBridge(entity.networkId.Value, out MobNetworkBridge bridge) == false)
                return;

            uint invulnerableUntilTick = CombatInvulnerability.UntilTick(entity, _definitions);
            float damageDealtMultiplier = CombatDamage.DealtMultiplierOf(entity);
            float damageTakenMultiplier = CombatDamage.TakenMultiplierOf(entity);

            bridge.WriteHealth(entity.health.Current, entity.health.Max, entity.isDead, entity.lastDamagedTick.Value);
            bridge.WriteAction(entity.combatActionState.Value);
            bridge.WriteDefences(invulnerableUntilTick, damageDealtMultiplier, damageTakenMultiplier);
        }
    }
}

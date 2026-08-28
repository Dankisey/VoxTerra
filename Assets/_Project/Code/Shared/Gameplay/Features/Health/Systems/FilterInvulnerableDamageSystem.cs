using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Блокирует урон в защите после появления и в кадрах неуязвимости рывка.</summary>
    public sealed class FilterInvulnerableDamageSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly DodgeDefinition _dodge;

        public FilterInvulnerableDamageSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamagePvPAccepted))
        {
            _game = contexts.game;
            _dodge = catalog.Definitions.Dodge;
        }

        protected override void Execute(GameEntity entity)
        {
            if (entity.isDamageHistoricalStateValidated)
            {
                entity.isDamageAllowed = true;

                return;
            }

            GameEntity target = _game.GetEntityWithNetworkId(entity.damageRequest.TargetNetworkId);

            if (target == null || target.isEnabled == false)
                return;

            uint tick = (uint)_game.simulationTick.Value;

            if (target.hasSpawnProtectionUntilTick && tick < target.spawnProtectionUntilTick.Value)
                return;

            if (HasDodgeIFrames(target, tick))
                return;

            entity.isDamageAllowed = true;
        }

        private bool HasDodgeIFrames(GameEntity target, uint tick)
        {
            if (target.hasCombatActionState == false || target.hasDodgeIFramesUntilTick == false)
                return false;

            CombatActionStateComponent action = target.combatActionState;

            if (action.ActionId != (ushort)CombatActionId.Dodge || action.PhaseIndex != (byte)CombatActionPhase.Dodge)
                return false;

            uint firstIFrameTick = action.PhaseStartedAtTick + (uint)_dodge.IframeStartTick;

            return tick >= firstIFrameTick && tick < target.dodgeIFramesUntilTick.Value;
        }
    }
}
